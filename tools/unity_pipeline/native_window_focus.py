"""Focus only the Unity review window on a dev.py-owned private Xvfb.

No action is attempted on a user's DISPLAY, existing desktop, or non-X11
platform. This solves headless review focus without changing game input.
"""
import ctypes as C
import ctypes.util
import os
from pathlib import Path
import time

MARKER="BRAWL_OWNED_XVFB"
TITLE="Brawl Arcano — Unity Foundation"
Window=Atom=C.c_ulong
Display=C.c_void_p

class WindowAttributes(C.Structure):
    # XWindowAttributes from Xlib.h (Linux 32/64-bit machine ABI).
    _fields_=[("x",C.c_int),("y",C.c_int),("width",C.c_int),("height",C.c_int),
        ("border_width",C.c_int),("depth",C.c_int),("visual",C.c_void_p),("root",Window),
        ("class_",C.c_int),("bit_gravity",C.c_int),("win_gravity",C.c_int),("backing_store",C.c_int),
        ("backing_planes",C.c_ulong),("backing_pixel",C.c_ulong),("save_under",C.c_int),
        ("colormap",C.c_ulong),("map_installed",C.c_int),("map_state",C.c_int),
        ("all_event_masks",C.c_long),("your_event_mask",C.c_long),("do_not_propagate_mask",C.c_long),
        ("override_redirect",C.c_int),("screen",C.c_void_p)]

def owned_display(env):
    marker=env.get(MARKER)
    if not marker:return None
    name,sep,pid=marker.rpartition("|")
    if not sep or name!=env.get("DISPLAY") or not name.startswith(":") or not pid.isdecimal():
        raise RuntimeError("Invalid private Xvfb ownership marker")
    # Never manipulate an existing user session merely because DISPLAY was set.
    # The recorded process must still be the exact Xvfb launched by dev.display.
    proc=Path("/proc")/pid
    try:
        argv=(proc/"cmdline").read_bytes().split(b"\0")
        owned=proc.stat().st_uid==os.getuid() and argv and Path(os.fsdecode(argv[0])).name=="Xvfb" and os.fsencode(name) in argv[1:]
    except OSError as exc:
        raise RuntimeError("Private Xvfb no longer exists") from exc
    if not owned:raise RuntimeError("Private Xvfb ownership check failed")
    return name

def bind(x,name,restype,*args):
    f=getattr(x,name);f.restype=restype;f.argtypes=args
    return f

def focus_owned_xvfb(child,display_name,size,timeout=15):
    """Focus the viewable matching title/PID, stop polling after resize/focus
    stays stable for three checks. All later profile samples run untouched."""
    library=ctypes.util.find_library("X11")
    if not library:raise RuntimeError("libX11 required for private Xvfb input review")
    x=C.CDLL(library)
    open_display=bind(x,"XOpenDisplay",Display,C.c_char_p)
    close=bind(x,"XCloseDisplay",C.c_int,Display)
    root_window=bind(x,"XDefaultRootWindow",Window,Display)
    query_tree=bind(x,"XQueryTree",C.c_int,Display,Window,C.POINTER(Window),C.POINTER(Window),C.POINTER(C.POINTER(Window)),C.POINTER(C.c_uint))
    attributes=bind(x,"XGetWindowAttributes",C.c_int,Display,Window,C.POINTER(WindowAttributes))
    intern=bind(x,"XInternAtom",Atom,Display,C.c_char_p,C.c_int)
    get_property=bind(x,"XGetWindowProperty",C.c_int,Display,Window,Atom,C.c_long,C.c_long,C.c_int,Atom,
                      C.POINTER(Atom),C.POINTER(C.c_int),C.POINTER(C.c_ulong),C.POINTER(C.c_ulong),C.POINTER(C.c_void_p))
    fetch_name=bind(x,"XFetchName",C.c_int,Display,Window,C.POINTER(C.c_void_p))
    free=bind(x,"XFree",C.c_int,C.c_void_p)
    get_focus=bind(x,"XGetInputFocus",C.c_int,Display,C.POINTER(Window),C.POINTER(C.c_int))
    set_focus=bind(x,"XSetInputFocus",C.c_int,Display,Window,C.c_int,C.c_ulong)
    raise_window=bind(x,"XRaiseWindow",C.c_int,Display,Window)
    sync=bind(x,"XSync",C.c_int,Display,C.c_int)
    error_handler=bind(x,"XSetErrorHandler",C.c_void_p,C.c_void_p)
    # Windows may disappear during startup/resize; ignore only Xlib races in
    # this private, single-threaded helper, restore the previous handler.
    callback=C.CFUNCTYPE(C.c_int,Display,C.c_void_p)(lambda *_:0)
    previous=error_handler(C.cast(callback,C.c_void_p))
    d=open_display(os.fsencode(display_name))
    if not d:
        error_handler(previous);raise RuntimeError("Cannot open private Xvfb")

    def children(w):
        root=Window();parent=Window();arr=C.POINTER(Window)();n=C.c_uint()
        try:
            if not query_tree(d,w,C.byref(root),C.byref(parent),C.byref(arr),C.byref(n)):return []
            return [arr[i] for i in range(min(n.value,256))]
        finally:
            if arr:free(C.cast(arr,C.c_void_p))

    def property_value(w,name):
        a=intern(d,name,1)
        if not a:return None
        actual=Atom();fmt=C.c_int();count=C.c_ulong();left=C.c_ulong();data=C.c_void_p()
        try:
            if get_property(d,w,a,0,512,0,0,C.byref(actual),C.byref(fmt),C.byref(count),C.byref(left),C.byref(data)) or not data.value:
                return None
            if fmt.value==8:return C.string_at(data,count.value)
            if fmt.value==32 and count.value:return C.cast(data,C.POINTER(C.c_ulong))[0]
            return None
        finally:
            if data.value:free(data)

    def window_title(w):
        title=property_value(w,b"_NET_WM_NAME")
        if isinstance(title,bytes):return title.decode("utf-8","replace")
        data=C.c_void_p()
        try:
            if fetch_name(d,w,C.byref(data)) and data.value:return C.string_at(data).decode("utf-8","replace")
            return ""
        finally:
            if data.value:free(data)

    def candidate():
        stack=[(w,0) for w in children(root_window(d))]
        matches=[];seen=set()
        while stack and len(seen)<1024:
            w,depth=stack.pop()
            if w in seen:continue
            seen.add(w)
            a=WindowAttributes()
            if not attributes(d,w,C.byref(a)):continue
            if depth<4:stack.extend((c,depth+1) for c in children(w))
            if a.map_state!=2 or a.width<320 or a.height<200 or window_title(w)!=TITLE:continue
            pid=property_value(w,b"_NET_WM_PID")
            if pid is not None and pid!=child.pid:continue
            matches.append((pid==child.pid,w,(a.width,a.height)))
        if not matches:return None
        exact=[m for m in matches if m[0]]
        available=exact or matches
        # Title-only fallback is permitted only in a freshly owned Xvfb,
        # and must be unambiguous.
        if len(available)!=1:return None
        return available[0][1:]

    deadline=time.monotonic()+timeout;stable=0;previous_match=None
    try:
        while time.monotonic()<deadline:
            if child.poll() is not None:raise RuntimeError("Unity exited before private window could be focused")
            match=candidate()
            if match:
                w,actual_size=match
                focused=Window();revert=C.c_int();get_focus(d,C.byref(focused),C.byref(revert))
                if focused.value!=w:
                    raise_window(d,w);set_focus(d,w,2,0);sync(d,0);stable=0
                elif match==previous_match and actual_size==size:
                    stable+=1
                    if stable>=3:
                        print(f"PRIVATE Xvfb focus verified: title={TITLE!r} PID={child.pid} window=0x{w:x} size={actual_size}",flush=True)
                        return
                else:stable=0
                previous_match=match
            else:stable=0;previous_match=None
            time.sleep(.12)
        raise RuntimeError("No stable focused Unity review window with expected title/PID/size on private Xvfb")
    finally:
        close(d);error_handler(previous)
