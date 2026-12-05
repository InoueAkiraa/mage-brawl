#!/usr/bin/env python3
"""Native normal-lobby presentation in all six arenas, plus contrasting low profiles."""
import argparse,hashlib,json,subprocess,sys
from pathlib import Path
from PIL import Image,ImageStat
from dev import display
from review_chaos import ROOT,MAPS,NAMES,fingerprint,gallery,read,tests
CASES=[(arena,"high") for arena in MAPS]+[("glacier","potato"),("volcano","potato")]
def sha(path):
    h=hashlib.sha256()
    with path.open("rb") as f:
        for b in iter(lambda:f.read(1<<20),b""):h.update(b)
    return h.hexdigest()
def verify(a,arena,tier):
    d=a.work/tier;stem=arena+"-lobby"
    r=read(d/(stem+".json"));p=r["performance"]
    if (r["arena"],r["mode"],r["width"],r["height"],r["frames"],p["quality"])!=(arena,"lobby",a.width,a.height,a.frames,tier):
        raise ValueError("Incorrect normal-lobby native evidence")
    if r["renderer"]=="Null" or not r["device"]:raise ValueError("No real graphics device")
    names={c["name"] for c in p["counters"] if c["samples"]>0}
    if not {"Draw Calls Count","Triangles Count","Total Used Memory","Render Textures Bytes"}<=names:raise ValueError("Missing native counters")
    img=d/(stem+".png")
    with Image.open(img) as im:
        if im.size!=(a.width,a.height) or ImageStat.Stat(im.convert("L")).stddev[0]<8:raise ValueError("Blank or wrong size")
    return r,{p.name:sha(p) for p in (img,d/(stem+".json"))}
def capture(a):
    fp=fingerprint(a.player);ok=[];fail=[]
    with display() as env:
        for arena,tier in CASES:
            d=a.work/tier;d.mkdir(parents=True,exist_ok=True);proof=d/(arena+"-lobby.proof.json")
            try:
                if not a.force and proof.is_file():
                    try:
                        _,hashes=verify(a,arena,tier)
                        if read(proof)=={"nativeFingerprint":fp,"files":hashes}:
                            ok.append((arena,tier));print("REUSE VERIFIED",arena,tier,flush=True);continue
                    except (ValueError,KeyError,OSError):pass
                proof.unlink(missing_ok=True)
                subprocess.run([sys.executable,str(ROOT/"tools/unity_pipeline/review_arenas.py"),"--player",str(a.player),
                    "--arena",arena,"--mode","lobby","--quality",tier,"--width",str(a.width),"--height",str(a.height),
                    "--frames",str(a.frames),"--profile","--glcore","--out",str(d)],env=env,check=True)
                _,hashes=verify(a,arena,tier)
                proof.write_text(json.dumps({"nativeFingerprint":fp,"files":hashes},indent=2)+"\n")
                ok.append((arena,tier));print("LOBBY MAP PASS",arena,tier,flush=True)
            except Exception as e:fail.append((arena,tier,str(e)));print("FAILED",arena,tier,str(e),flush=True)
    (a.work/"matrix.json").write_text(json.dumps({"nativeFingerprint":fp,"passed":ok,"failed":fail},indent=2)+"\n")
    if fail:raise SystemExit(1)
def report(a):
    fp=fingerprint(a.player);rows=[];high=[];low=[]
    for arena,tier in CASES:
        r,hashes=verify(a,arena,tier);d=a.work/tier
        if read(d/(arena+"-lobby.proof.json"))!={"nativeFingerprint":fp,"files":hashes}:raise ValueError("Stale native proof")
        r["screenshot"]=Path(r["screenshot"]).name;rows.append(r)
        item=(NAMES[arena]+(" · Alto" if tier=="high" else " · Batata"),d/(arena+"-lobby.png"))
        (high if tier=="high" else low).append(item)
    media=a.out/"media";media.mkdir(parents=True,exist_ok=True)
    gallery(media/"grimoire-six-arenas.webp",[high[:3],high[3:],low],w=640,h=360)
    data={"native":True,"nativeFingerprint":fp,"buildBytes":read(a.metadata/"build.json")["bytes"],
          "tests":{m:tests(a.metadata/(m+".xml")) for m in ("editmode","playmode")},"reviews":rows}
    (a.out/"grimoire-arenas-report.json").write_text(json.dumps(data,ensure_ascii=False,indent=2)+"\n")
    print("GRIMOIRE ARENA REPORT PASS",len(rows))
def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument("action",choices=("capture","report"))
    p.add_argument("--work",type=Path,default=ROOT/"art-review/art-next/grimoire-3d/lobby-arenas")
    p.add_argument("--metadata",type=Path,default=ROOT/"art-review/art-next/grimoire-3d")
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity");p.add_argument("--player",type=Path,default=ROOT/"unity/Builds/BrawlArcano.x86_64")
    p.add_argument("--width",type=int,default=1280);p.add_argument("--height",type=int,default=720);p.add_argument("--frames",type=int,default=20)
    p.add_argument("--force",action="store_true");a=p.parse_args();a.work=a.work.resolve();capture(a) if a.action=="capture" else report(a)
if __name__=="__main__":main()
