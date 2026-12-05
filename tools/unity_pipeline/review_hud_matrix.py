#!/usr/bin/env python3
"""Capture real compact first-person HUD with state/geometry and native profiling.
One player per arena/tier; no rendered frame, state proof or sample is synthesized.
"""
import argparse, hashlib, json, math, subprocess
from pathlib import Path
from PIL import Image, ImageStat
from dev import display
from review_chaos import ROOT, MAPS, TIERS, NAMES, PHYSICAL, fingerprint, read, gallery, tests

MODE="first-person-hud"
GATES=("stateMatches","paintingsMatch","safeText","centeredReticle","scoreMatches")
CRITICAL=("Draw Calls Count","Total Used Memory","Triangles Count")
TIER_LABELS={"high":"Alto","medium":"Médio","potato":"Batata"}
def stem(arena):return f"{arena}-{MODE}"
def directory(a,tier):return a.work/tier
def digest(p):
    h=hashlib.sha256()
    with p.open("rb") as f:
        for chunk in iter(lambda:f.read(1<<20),b""):h.update(chunk)
    return h.hexdigest()
def validate(a,arena,tier):
    d=directory(a,tier);base=stem(arena);r=read(d/(base+".json"))
    if (r["arena"],r["quality"],r["width"],r["height"])!=(arena,tier,a.width,a.height):raise ValueError("Wrong case identity")
    if r["renderer"]=="Null" or not r["device"] or not all(r[k] for k in ("isolatedCamera","allGestures","allScreens")):
        raise ValueError("No real first-person render")
    f={x["name"]:x for x in r["frames"]};proofs={x["phase"]:x for x in r["hudProofs"]}
    if set(f)!= {"idle","status"} or set(proofs)!=set(f):raise ValueError("Missing rendered actual phases")
    if not f["status"]["confirmed"] or f["idle"]["hp"]<=f["status"]["hp"] or f["idle"]["mana"]<=f["status"]["mana"]:
        raise ValueError("Actual damage/cast not visible")
    files={base+".json"}
    for k,p in proofs.items():
        if not all(p[g] for g in GATES) or p["slots"]!=8 or p["minCriticalTextPx"]<9 or p["visibleTexts"]<14:
            raise ValueError("HUD gate failed "+str(p))
        if p["health"]!=str(math.ceil(f[k]["hp"])) or p["mana"]!=str(math.floor(f[k]["mana"])):
            raise ValueError("Actual rendered readout mismatch")
        if k=="status" and (p["selectedCooldown"]<=0 or "QUEIMANDO" not in p["status"]):
            raise ValueError("Cooldown/status missing")
        if not all(math.isfinite(p[t]) and p[t]>0 for t in ("medianMs","p90Ms","p99Ms")):raise ValueError("Invalid timing sample")
        pm=p["performance"]
        if pm["quality"]!=tier:raise ValueError("Wrong actual graphics preset")
        counters={c["name"]:c for c in pm["counters"]}
        if not all(k in counters and counters[k]["samples"]>0 and counters[k]["median"]>0 for k in CRITICAL):
            raise ValueError("Missing actual required native counters")
        shot=d/Path(f[k]["file"]).name
        with Image.open(shot) as im:
            if im.size!=(a.width,a.height) or ImageStat.Stat(im.convert("L")).stddev[0]<8:
                raise ValueError("Invalid or blank native frame")
        files.add(shot.name)
    return r,{name:digest(d/name) for name in sorted(files)}
def cases(a):return [(arena,tier) for tier in a.quality or TIERS for arena in a.arena or MAPS]
def capture(a):
    a.work.mkdir(parents=True,exist_ok=True);fp=fingerprint(a.player);passed=[];failed=[]
    with display() as env:
        for arena,tier in cases(a):
            d=directory(a,tier);d.mkdir(parents=True,exist_ok=True);base=stem(arena);manifest=d/(base+".proof.json")
            try:
                if not a.force and manifest.is_file():
                    old=read(manifest)
                    try:
                        _,hashes=validate(a,arena,tier)
                        if old=={"nativeFingerprint":fp,"files":hashes}:
                            passed.append((arena,tier));print("REUSE VERIFIED",arena,tier,flush=True);continue
                    except (ValueError,OSError,KeyError):pass
                dest=d/(base+".png");log=d/(base+".log")
                for file in (d/(base+".json"),d/(base+"-idle.png"),d/(base+"-status.png"),manifest):file.unlink(missing_ok=True)
                cmd=[str(a.player.resolve()),f"--arena={arena}",f"--review={MODE}",f"--capture={dest}",
                     "--graphics="+tier,"-screen-width",str(a.width),"-screen-height",str(a.height),"-screen-fullscreen","0",
                     "-force-glcore","-logFile",str(log)]
                subprocess.run(cmd,env=env,check=True,timeout=240,stdout=subprocess.DEVNULL)
                _,hashes=validate(a,arena,tier)
                manifest.write_text(json.dumps({"nativeFingerprint":fp,"files":hashes},indent=2)+"\n")
                passed.append((arena,tier));print("VALIDATED",arena,tier,flush=True)
            except Exception as e:failed.append((arena,tier,str(e)));print("FAILED",arena,tier,str(e),flush=True)
    (a.work/"hud-matrix.json").write_text(json.dumps({"nativeFingerprint":fp,"passed":passed,"failed":failed},indent=2)+"\n")
    print(f"HUD MATRIX {len(passed)} validated, {len(failed)} failed")
    if failed:raise SystemExit(1)
def report(a):
    fp=fingerprint(a.player);rows=[];out=a.out;media=out/"media";media.mkdir(parents=True,exist_ok=True)
    metadata=a.metadata
    b=read(a.baseline_inspection);c=read(metadata/"inspection.json")
    if sorted(x["id"] for x in b["byArena"])!=sorted(MAPS) or sorted(x["id"] for x in c["byArena"])!=sorted(MAPS):
        raise ValueError("Missing physical map inspection")
    for row in b["byArena"]:
        other=next(x for x in c["byArena"] if x["id"]==row["id"])
        if any(row[k]!=other[k] for k in PHYSICAL):raise ValueError("Physical geometry changed: "+row["id"])
    for arena in a.arena or MAPS:
        sheets=[]
        for tier in a.quality or TIERS:
            d=directory(a,tier);r,hashes=validate(a,arena,tier)
            if read(d/(stem(arena)+".proof.json"))!={"nativeFingerprint":fp,"files":hashes}:
                raise ValueError("Stale native proof")
            for frame in r["frames"]:frame["file"]=Path(frame["file"]).name
            rows.append(r)
            sheets.append([(TIER_LABELS[tier]+" · repouso",d/Path(r["frames"][0]["file"]).name),
                           (TIER_LABELS[tier]+" · dano e magia",d/Path(r["frames"][1]["file"]).name)])
        gallery(media/f"battle-hud-{arena}.webp",sheets,w=640,h=360)
    data={"native":True,"nativeFingerprint":fp,"samePhysicalGeometry":True,"buildBytes":read(metadata/"build.json")["bytes"],
          "tests":{m:tests(metadata/(m+".xml")) for m in ("editmode","playmode")},"reviews":rows}
    (out/"battle-hud-report.json").write_text(json.dumps(data,ensure_ascii=False,indent=2)+"\n")
    print(f"HUD REPORT PASS: {len(rows)} actual first-person scenes")
def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument("action",choices=("capture","report"))
    p.add_argument("--work",type=Path,default=ROOT/"art-review/art-next/grimoire-3d/battle")
    p.add_argument("--metadata",type=Path,default=ROOT/"art-review/art-next/grimoire-3d")
    p.add_argument("--baseline-inspection",type=Path,default=ROOT/"art-review/art-next/chaos-expansion/inspection.json")
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity")
    p.add_argument("--player",type=Path,default=ROOT/"unity/Builds/BrawlArcano.x86_64")
    p.add_argument("--arena",choices=MAPS,action="append");p.add_argument("--quality",choices=TIERS,action="append")
    p.add_argument("--width",type=int,default=1280);p.add_argument("--height",type=int,default=720);p.add_argument("--force",action="store_true")
    a=p.parse_args();a.work=a.work.resolve();capture(a) if a.action=="capture" else report(a)
if __name__=="__main__":main()
