#!/usr/bin/env python3
"""Resumable, one-player-at-a-time native review matrix (events and rituals).

Separate per-combination JSON + phases, one real display, no simulated images.
No overlapping rendering, so profiling is not contaminated by other captures.
"""
import argparse,json,subprocess,sys,shutil,hashlib
from pathlib import Path
from types import SimpleNamespace
from review_live_events import EVENTS,TIERS,validate as event_validate
from review_rituals import RITUALS,validate as ritual_validate
from review_citadel_districts import ROOT
from dev import display

def cases(a):
    for tier in a.quality or TIERS:
        for arena in a.arena or ("island","glacier","volcano","forest","traps"):
            if a.events:
                for mode,id,_ in EVENTS[arena]:
                    if arena=="island" and not a.citadel_all and id!="citadel_festival":continue
                    yield tier,arena,mode,id,"event"
                if tier=="high" and arena=="island" and a.classic:
                    yield tier,arena,"citadel-event-festival-classic","citadel_festival","event"
            if a.rituals and arena in a.ritual_arena:
                for id,_ in RITUALS:yield tier,arena,"ritual-review-"+id,id,"ritual"

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--work",type=Path,default=ROOT/"art-review/art-next/phenomena-v3")
    p.add_argument("--player",type=Path,default=ROOT/"unity/Builds/BrawlArcano.x86_64")
    p.add_argument("--quality",action="append",choices=TIERS);p.add_argument("--arena",action="append",choices=tuple(EVENTS))
    p.add_argument("--events",action="store_true");p.add_argument("--rituals",action="store_true")
    p.add_argument("--ritual-arena",action="append",choices=tuple(EVENTS),default=["island"])
    p.add_argument("--citadel-all",action="store_true");p.add_argument("--classic",action="store_true")
    p.add_argument("--frames",type=int,default=12);p.add_argument("--width",type=int,default=1024);p.add_argument("--height",type=int,default=576)
    p.add_argument("--force",action="store_true");p.add_argument("--stop-on-failure",action="store_true")
    p.add_argument("--matrix-name",help="Distinct result-log suffix for additional cases on the same player")
    a=p.parse_args();a.work=a.work.resolve();todo=list(cases(a));fail=[];passed=[]
    if a.matrix_name and (not a.matrix_name.replace("-","").replace("_","").isalnum() or len(a.matrix_name)>80):p.error("Invalid matrix name")
    if not todo:p.error("Choose --events and/or --rituals")
    # Bind resumability to actual native content, not a stale PNG or
    # the file's mere existence. Hash runtime and data once for this matrix.
    data=a.player.parent/(a.player.name.split(".x86_64")[0]+"_Data")
    sha=hashlib.sha256()
    for file in (a.player,data/"data.unity3d",data/"Managed/BrawlArcano.Runtime.dll",data/"Managed/BrawlArcano.Core.dll"):
        with file.open("rb") as f:
            for chunk in iter(lambda:f.read(1<<20),b""):sha.update(chunk)
    fingerprint=sha.hexdigest()
    (a.work/"native-fingerprint.txt").write_text(fingerprint+"\n")
    with display() as env:
        for tier,arena,mode,id,kind in todo:
            folder=a.work/(("ritual-" if kind=="ritual" else "live-")+arena)
            opts=SimpleNamespace(arena=arena,work=folder,width=a.width,height=a.height,frames=a.frames)
            def check():
                if kind=="event":return event_validate(opts,mode,id,tier)
                return ritual_validate(opts,id,tier)
            proof=folder/tier/(arena+"-"+mode+".build.sha256")
            if not a.force and proof.is_file() and proof.read_text().strip()==fingerprint:
                try:check();print("REUSE VERIFIED",arena,mode,tier,flush=True);passed.append((arena,mode,tier));continue
                except (ValueError,KeyError,FileNotFoundError,OSError):pass
            cmd=[sys.executable,str(ROOT/"tools/unity_pipeline/review_arenas.py"),"--player",str(a.player),
                "--arena",arena,"--mode",mode,"--quality",tier,"--width",str(a.width),"--height",str(a.height),
                "--frames",str(a.frames),"--out",str(folder/tier),"--glcore"]
            try:
                subprocess.run(cmd,env=env,check=True);check();proof.write_text(fingerprint+"\n");passed.append((arena,mode,tier))
                print("VALIDATED",arena,mode,tier,flush=True)
            except Exception as e:
                print("FAILED",arena,mode,tier,str(e),flush=True);fail.append((arena,mode,tier,str(e)))
                if a.stop_on_failure:break
    for folder in a.work.glob("live-*"):
        for file in ("build.json","inspection.json","editmode.xml","playmode.xml"):
            if (a.work/file).is_file():shutil.copy2(a.work/file,folder/file)
    out=a.work/("matrix-"+(a.matrix_name or "-".join(a.quality or TIERS))+".json")
    out.write_text(json.dumps({"nativeFingerprint":fingerprint,"passed":passed,"failed":fail},indent=2)+"\n")
    print(f"MATRIX: {len(passed)}/{len(todo)} validated; {len(fail)} failed",flush=True)
    if fail:raise SystemExit(1)
if __name__=="__main__":main()
