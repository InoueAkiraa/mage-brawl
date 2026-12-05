#!/usr/bin/env python3
"""Paired native review for the alpine/sanctuary context refinements.

The caller captures BEFORE with the published phenomena player, then AFTER
with the refined build, anomaly setting off. Keep physical signatures identical and all
unrelated arena inspection rows unchanged. Real reference, overview and
context cameras are used; not Blender render proxies.
"""
import argparse,json,subprocess,sys,shutil
from pathlib import Path
from PIL import Image
from review_citadel_districts import ROOT,gallery,read,PHYSICAL
from review_live_events import tests,TIERS
from review_chaos import fingerprint

MAPS={"glacier":("Geleira","glacier-alpine"),"traps":("Santuário","traps-edge")}

def capture(a):
    from dev import display
    folder=a.work/a.phase
    folder.mkdir(parents=True,exist_ok=True)
    with display() as env:
        for arena,(_,detail) in MAPS.items():
            for q in TIERS:
                modes=["reference"] if q!="high" else ["reference","overview",detail,"light-study"]
                cmd=[sys.executable,str(ROOT/"tools/unity_pipeline/review_arenas.py"),
                     "--player",str(a.player),"--arena",arena,"--quality",q,"--out",str(folder/q),
                     "--width",str(a.width),"--height",str(a.height),"--frames",str(a.frames),"--glcore","--profile"]
                for m in modes:cmd.extend(("--mode",m))
                subprocess.run(cmd,env=env,check=True)
    (folder/"native-fingerprint.txt").write_text(fingerprint(a.player)+"\n")
    for name in ("inspection.json","build.json","editmode.xml","playmode.xml"):
        if (a.metadata/name).is_file():shutil.copy2(a.metadata/name,folder/name)

def load(a,phase,arena,mode,q):
    folder=a.work/phase/q;p=folder/f"{arena}-{mode}.png"
    r=read(p.with_suffix(".json"))
    if r["arena"]!=arena or r["mode"]!=mode or r["renderer"]=="Null" or r["performance"]["quality"]!=q:
        raise ValueError("Wrong native review "+str(p))
    if (r["width"],r["height"],r["frames"])!=(a.width,a.height,a.frames):
        raise ValueError("Mismatched native samples")
    with Image.open(p) as im:
        if im.size!=(a.width,a.height):raise ValueError("Wrong image "+str(p))
        im.verify()
    r["screenshot"]=f"{phase}/{q}/{p.name}"
    return r,p

def med(row,name):
    return next(x["median"] for x in row["performance"]["counters"] if x["name"]==name and x["samples"]>0)

def report(a):
    base=read(a.work/"before/inspection.json");new=read(a.work/"after/inspection.json")
    old={v["id"]:v for v in base["byArena"]};fresh={v["id"]:v for v in new["byArena"]}
    if old.keys()!=fresh.keys():raise ValueError("Arena list changed")
    for id in old:
        for k in PHYSICAL:
            if old[id][k]!=fresh[id][k]:raise ValueError(f"Physical change {id}/{k}")
        if id not in MAPS and old[id]!=fresh[id]:raise ValueError("Unrelated arena changed "+id)
    out=a.out;media=out/"media";media.mkdir(parents=True,exist_ok=True)
    reviews=[];metrics=[];by_map={}
    for arena,(label,detail) in MAPS.items():
        shots={}
        for q in TIERS:
            for mode in (["reference"] if q!="high" else ["reference","overview",detail,"light-study"]):
                for phase in ("before","after"):
                    r,p=load(a,phase,arena,mode,q);reviews.append(r);shots[phase,q,mode]=p
                    if mode=="light-study":
                        other=read(a.work/"before/high"/f"{arena}-light-study.json")
                        if r["keySource"]!=other["keySource"] or r["panoramaRotation"]!=other["panoramaRotation"] or abs(r["keyAlignment"]-other["keyAlignment"])>.001:
                            raise ValueError("Source moved at context refinement "+arena)
                if mode=="reference":
                    b,_=load(a,"before",arena,mode,q);f,_=load(a,"after",arena,mode,q)
                    metrics.append({"arena":arena,"quality":q,"beforeMs":b["medianMs"],"afterMs":f["medianMs"],
                                    "beforeDraws":med(b,"Draw Calls Count"),"afterDraws":med(f,"Draw Calls Count"),
                                    "beforeUsedBytes":med(b,"Total Used Memory"),"afterUsedBytes":med(f,"Total Used Memory")})
        gallery(media/f"context-{arena}-comparison.webp",[
            [(label+" · Antes",shots["before","high","reference"]),("Depois",shots["after","high","reference"])],
            [("Horizonte · Antes",shots["before","high",detail]),("Depois",shots["after","high",detail])],
            [("Arena · Antes",shots["before","high","overview"]),("Depois",shots["after","high","overview"])]],w=640,h=360)
        gallery(media/f"context-{arena}-profiles.webp",[
            [(q+" · Antes",shots["before",q,"reference"]) for q in TIERS],
            [(q+" · Depois",shots["after",q,"reference"]) for q in TIERS]],w=555,h=312)
        by_map[arena]={"before":old[arena],"after":fresh[arena]}
    b=read(a.work/"before/build.json");f=read(a.work/"after/build.json")
    legacy=a.work/"before/native-fingerprint.txt"
    if not legacy.exists():
        # Prior baseline was captured against the published phenomena player,
        # before this additional hash field was added to the script.
        original=ROOT/"art-review/art-next/phenomena-v3"
        if b!=read(original/"build.json"):
            raise ValueError("Baseline build metadata mismatch")
        before_fp=(original/"native-fingerprint.txt").read_text().strip()
    else:before_fp=legacy.read_text().strip()
    after_fp=(a.work/"after/native-fingerprint.txt").read_text().strip()
    if after_fp!=fingerprint(a.player):raise ValueError("Stale context capture")
    final={"native":True,"samePhysicalGeometry":True,"geometry":by_map,"buildBeforeBytes":b["bytes"],"buildAfterBytes":f["bytes"],
           "beforeFingerprint":before_fp,"afterFingerprint":after_fp,
           "tests":{m:tests(a.work/"after"/(m+".xml")) for m in ("editmode","playmode")},"referenceMetrics":metrics,"reviews":reviews}
    (out/"context-refinement-report.json").write_text(json.dumps(final,ensure_ascii=False,indent=2)+"\n",encoding="utf8")
    print("CONTEXT PASS: two visual contexts, six unchanged physical fingerprints, all tiers paired")

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("action",choices=("capture","report"));p.add_argument("--phase",choices=("before","after"),default="before")
    p.add_argument("--work",type=Path,default=ROOT/"art-review/art-next/context-refinement")
    p.add_argument("--metadata",type=Path,default=ROOT/"art-review/art-next/phenomena-v3")
    p.add_argument("--player",type=Path,default=ROOT/"unity/Builds/BrawlArcano.x86_64")
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity");p.add_argument("--width",type=int,default=1280);p.add_argument("--height",type=int,default=720)
    p.add_argument("--frames",type=int,default=20)
    a=p.parse_args()
    if a.action=="capture":capture(a)
    else:report(a)
if __name__=="__main__":main()
