#!/usr/bin/env python3
"""Resumable native, paired lobby/combat profiling — run from the same machine.

This does not build, edit or launch until explicit "capture" invocation.
Copy the before metadata and profile before replacing the compiled player.
Missing, incompatible and stale proof never compares as zero.
"""
import argparse
import hashlib
import json
import math
import os
from pathlib import Path
import shutil
import statistics
import subprocess
import sys

CASES = (("island","high"),("island","medium"),("island","potato"),("sky","high"),("traps","high"))
MODES = ("lobby","combat")
REQUIRED = ("Main Thread","Draw Calls Count","SetPass Calls Count","Triangles Count",
            "Total Used Memory","Total Reserved Memory","Render Textures Bytes")
PROFILE_KEYS = ("quality","renderScale","msaa","shadowResolution","shadowCascades",
                "additionalLights","mipLimit","shadowDistance","spatialQueries",
                "shadowBatchesEnabled","releaseVisualCpu")
PHYSICAL = ("structures","terrainSectors","stagedStructures","visualSlabs","stageVertices","terrainFingerprint","triangles")
MIB = 1024*1024


def read(path):
    return json.loads(path.read_text())


def write(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    tmp=path.with_suffix(path.suffix+".tmp")
    tmp.write_text(json.dumps(value,ensure_ascii=False,indent=2)+"\n")
    tmp.replace(path)


def hash_file(path):
    h=hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda:f.read(1<<20),b""):
            h.update(chunk)
    return h.hexdigest()


def setup(a):
    a.root=a.root.resolve()
    sys.path.insert(0,str(a.root/"tools/unity_pipeline"))
    if a.work is None:a.work=a.root/"art-review/art-next/grimoire-3d/performance"
    if a.player is None:a.player=a.root/"unity/Builds/BrawlArcano.x86_64"
    if a.build is None:a.build=a.root/"art-review/native-build-report.json"
    if a.inspection is None:a.inspection=a.root/"art-review/unity-inspection.json"
    a.root=a.root.resolve();a.work=a.work.resolve();a.player=a.player.resolve()
    if not 20<=a.frames<=300:raise ValueError("ReviewCapture lobby/combat clamps --review-frames to 20..300; do not label 8 frames as sampled.")


def path_for(a,phase,rep,arena,tier,mode):
    return a.work/phase/f"repeat-{rep}"/tier/f"{arena}-{mode}.json"


def profile(path,a,arena,tier,mode):
    from PIL import Image
    r=read(path)
    wanted=(arena,mode,a.width,a.height,a.frames)
    actual=tuple(r.get(k) for k in ("arena","mode","width","height","frames"))
    if actual!=wanted:raise ValueError(f"Wrong native case: {actual} vs {wanted}")
    if not r.get("renderer") or r["renderer"]=="Null" or not r.get("device"):raise ValueError("No real graphics output")
    p=r.get("performance")
    if not p or p.get("quality")!=tier:raise ValueError("Missing or wrong measured quality")
    if not all(k in p for k in PROFILE_KEYS):raise ValueError("Missing URP profile metadata")
    cm={x["name"]:x for x in p.get("counters",[])}
    for name in REQUIRED:
        c=cm.get(name)
        if not c or c["samples"]<=0 or not all(math.isfinite(c[k]) for k in ("median","p90","peak")):
            raise ValueError(f"Required counter unavailable: {name}")
    if not all(math.isfinite(r[k]) and r[k]>0 for k in ("medianMs","p90Ms","p99Ms")):raise ValueError("Invalid native timings")
    img=path.with_suffix(".png")
    with Image.open(img) as im:
        if im.size!=(a.width,a.height):raise ValueError("Wrong real image size")
        im.verify()
    if not path.with_suffix(".log").is_file():raise ValueError("Missing native player log")
    return r


def proof(path,a,arena,tier,mode,fp):
    p=read(path.with_suffix(".proof.json"))
    if p["fingerprint"]!=fp or p["reportSha256"]!=hash_file(path) or p["screenshotSha256"]!=hash_file(path.with_suffix(".png")):
        raise ValueError("Stale or modified native capture")
    return profile(path,a,arena,tier,mode)


def validate_build(a):
    data=read(a.build)
    files=data.get("files",[])
    if not files or data.get("bytes")!=sum(x["size"] for x in files):raise ValueError("Invalid build report")
    names={Path(x["path"]).resolve() for x in files}
    # Reports use native absolute paths: refuse unrelated or stale release reports.
    if a.player not in names:raise ValueError("Report is not for the player being captured")
    if any(not Path(x["path"]).is_file() or Path(x["path"]).stat().st_size!=x["size"] for x in files):
        raise ValueError("Reported native build files differ from current player")
    return data


def config(a):
    return {"width":a.width,"height":a.height,"frames":a.frames,"repeat":a.repeat,
            "cases":[list(x) for x in CASES],"modes":list(MODES),
            "command":"review_arenas.py --profile --glcore", "benchmark":"real native profile, one fresh process per case"}


def capture(a):
    from dev import display
    from review_chaos import fingerprint
    if a.phase is None:raise ValueError("capture requires --phase before/after")
    fp=fingerprint(a.player)
    build=validate_build(a)
    inspection=read(a.inspection)
    if len(inspection.get("byArena",[]))!=6:raise ValueError("Need all six actual physical inspections")
    d=a.work/a.phase;d.mkdir(parents=True,exist_ok=True)
    manifest=d/"metadata.json"
    cfg={"fingerprint":fp,"configuration":config(a),
         "gitHead":subprocess.check_output(["git","rev-parse","HEAD"],cwd=a.root,text=True).strip(),
         "buildReportSha256":hash_file(a.build),"inspectionSha256":hash_file(a.inspection),
         "compression":build["compression"],"development":build["development"]}
    if manifest.exists():
        old=read(manifest)
        # A documentation-only commit does not invalidate an identical native
        # binary/report; other configuration changes require a fresh batch.
        for k in ("fingerprint","configuration","buildReportSha256","inspectionSha256","compression","development"):
            if old[k]!=cfg[k]:raise ValueError(f"Different {k} in {manifest}: choose a new --work, do not reuse proof")
        if hash_file(d/"build.json")!=cfg["buildReportSha256"] or hash_file(d/"inspection.json")!=cfg["inspectionSha256"]:
            raise ValueError("Archived metadata does not match manifest")
    else:
        shutil.copyfile(a.build,d/"build.json")
        shutil.copyfile(a.inspection,d/"inspection.json")
        write(manifest,cfg)
    with display() as env:
        for rep in range(1,a.repeat+1):
            for arena,tier in CASES:
                for mode in MODES:
                    path=path_for(a,a.phase,rep,arena,tier,mode)
                    try:
                        proof(path,a,arena,tier,mode,fp)
                        print("REUSE VERIFIED",a.phase,rep,arena,tier,mode,flush=True)
                        continue
                    except (OSError,KeyError,ValueError):
                        pass
                    path.with_suffix(".proof.json").unlink(missing_ok=True)
                    cmd=[sys.executable,str(a.root/"tools/unity_pipeline/review_arenas.py"),
                         "--player",str(a.player),"--arena",arena,"--mode",mode,
                         "--quality",tier,"--width",str(a.width),"--height",str(a.height),
                         "--frames",str(a.frames),"--profile","--glcore","--out",str(path.parent)]
                    subprocess.run(cmd,cwd=a.root,env=env,check=True)
                    r=profile(path,a,arena,tier,mode)
                    write(path.with_suffix(".proof.json"),{"fingerprint":fp,"reportSha256":hash_file(path),
                             "screenshotSha256":hash_file(path.with_suffix(".png"))})
                    print("PASS",a.phase,rep,arena,tier,mode,r["medianMs"],"ms",flush=True)
    if fingerprint(a.player)!=fp:raise ValueError("Native player changed during capture; discard this batch")
    print("FINISHED",a.phase,fp,flush=True)


def compare(a):
    ma,mb=(read(a.work/p/"metadata.json") for p in ("before","after"))
    for m,phase in ((ma,"before"),(mb,"after")):
        if m["configuration"]!=config(a):raise ValueError("Wrong comparison settings")
        d=a.work/phase
        if hash_file(d/"build.json")!=m["buildReportSha256"] or hash_file(d/"inspection.json")!=m["inspectionSha256"]:
            raise ValueError("Archived metadata changed")
    if ma["fingerprint"]==mb["fingerprint"]:
        raise ValueError("Expected distinct actual before/after builds")
    if (ma["compression"],ma["development"])!=(mb["compression"],mb["development"]):
        raise ValueError("Different build compression/development flags")
    before,after=(read(a.work/p/"inspection.json") for p in ("before","after"))
    physical={}
    for r,c in ((before,after),(after,before)):
        if {x["id"] for x in r["byArena"]}!={x["id"] for x in c["byArena"]} or len(r["byArena"])!=6:
            raise ValueError("Different physical arena sets")
    for b in before["byArena"]:
        c=next(x for x in after["byArena"] if x["id"]==b["id"])
        if any(b[k]!=c[k] for k in PHYSICAL):raise ValueError(f"Arena {b['id']} fingerprint/count changed")
        physical[b["id"]]={k:b[k] for k in PHYSICAL}
    beforebytes,afterbytes=(read(a.work/p/"build.json")["bytes"] for p in ("before","after"))
    result={"method":"Actual same-mode matched player captures; software GL is NOT hardware GPU FPS. Missing counters explicitly unavailable.",
            "beforeFingerprint":ma["fingerprint"],"afterFingerprint":mb["fingerprint"],
            "configuration":config(a),"physicalSame":True,"physical":physical,
            "build":{"beforeBytes":beforebytes,"afterBytes":afterbytes,"deltaBytes":afterbytes-beforebytes,"deltaPercent":100*(afterbytes/beforebytes-1)},
            "cases":[]}
    device=None
    for arena,tier in CASES:
        for mode in MODES:
            pairs=[]
            for rep in range(1,a.repeat+1):
                x=proof(path_for(a,"before",rep,arena,tier,mode),a,arena,tier,mode,ma["fingerprint"])
                y=proof(path_for(a,"after",rep,arena,tier,mode),a,arena,tier,mode,mb["fingerprint"])
                if any(x[k]!=y[k] for k in ("arena","mode","renderer","device","width","height","frames")):
                    raise ValueError("Mismatched native comparison")
                pairdevice=(x["renderer"],x["device"])
                if device is not None and pairdevice!=device:raise ValueError("Different native device in comparison batch")
                device=pairdevice
                if any(x["performance"][k]!=y["performance"][k] for k in PROFILE_KEYS):
                    raise ValueError("Mismatched URP settings")
                pairs.append((x,y))
            row={"arena":arena,"quality":tier,"mode":mode,"device":device,
                 "samplesPerRun":a.frames,"runs":a.repeat,"metrics":{},
                 "counterSamplesByRun":[],"unavailable":[],"diagnosticBudget":[]}
            def record(name,unit,bs,as_):
                bm=statistics.median(bs);am=statistics.median(as_)
                row["metrics"][name]={"unit":unit,"beforeMedian":bm,"afterMedian":am,
                    "delta":am-bm,"deltaPercent":100*(am/bm-1) if bm else None,
                    "beforePerRun":bs,"afterPerRun":as_}
            for field in ("medianMs","p90Ms","p99Ms"):
                record(field,"Milliseconds",[x[field] for x,y in pairs],[y[field] for x,y in pairs])
            xs=[{p["name"]:p for p in x["performance"]["counters"]} for x,y in pairs]
            ys=[{p["name"]:p for p in y["performance"]["counters"]} for x,y in pairs]
            allnames=set().union(*(set(d) for d in xs+ys))
            for x,y in pairs:
                allnames.update(x["performance"].get("unavailable",[]))
                allnames.update(y["performance"].get("unavailable",[]))
            for name in sorted(allnames):
                if not all(name in d for d in xs+ys):
                    row["unavailable"].append(name);continue
                units={d[name]["unit"] for d in xs+ys}
                if len(units)!=1:raise ValueError("Changed counter units "+name)
                for field in ("median","p90","peak"):
                    bs=[d[name][field] for d in xs]
                    as_=[d[name][field] for d in ys]
                    if not all(math.isfinite(x) for x in bs+as_):raise ValueError("Invalid counter "+name)
                    record(name+":"+field,next(iter(units)),bs,as_)
            for i,(x,y) in enumerate(zip(xs,ys),1):
                row["counterSamplesByRun"].append({"run":i,"before":{k:v["samples"] for k,v in x.items()},"after":{k:v["samples"] for k,v in y.items()}})
            m=row["metrics"]
            def budget(key,limit,relative=False):
                v=m.get(key)
                if v is None:
                    row["diagnosticBudget"].append({"metric":key,"status":"unavailable"});return
                actual=v["deltaPercent"] if relative else v["delta"]
                row["diagnosticBudget"].append({"metric":key,"delta":actual,"limit":limit,
                    "status":"within" if actual is not None and actual<=limit else "remeasure"})
            limitdraw=20 if mode=="lobby" else min(10,m["Draw Calls Count:median"]["beforeMedian"]*.02)
            budget("Draw Calls Count:median",limitdraw)
            budget("SetPass Calls Count:median",12 if mode=="lobby" else 10)
            budget("Total Used Memory:median",4*MIB if mode=="lobby" else 1*MIB)
            budget("Total Reserved Memory:median",8*MIB)
            budget("Render Textures Bytes:median",0)
            budget("medianMs",10 if mode=="lobby" else 5,True)
            budget("p90Ms",10 if mode=="lobby" else 5,True)
            result["cases"].append(row)
            print(f"{arena}/{tier}/{mode}: {m['medianMs']['beforeMedian']:.1f} -> {m['medianMs']['afterMedian']:.1f}ms; draws Δ{m['Draw Calls Count:median']['delta']:+g}; budget remeasure:",[x["metric"] for x in row["diagnosticBudget"] if x["status"]=="remeasure"])
    write(a.work/"paired-perf-report.json",result)
    print("Validated matched captures, build report and physical fingerprints; diagnostic budget warnings are not a hardware FPS verdict.")


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("action",choices=("capture","compare"))
    p.add_argument("--phase",choices=("before","after"))
    p.add_argument("--root",type=Path,default=Path(__file__).resolve().parents[2])
    p.add_argument("--work",type=Path)
    p.add_argument("--player",type=Path)
    p.add_argument("--build",type=Path)
    p.add_argument("--inspection",type=Path)
    p.add_argument("--width",type=int,default=960);p.add_argument("--height",type=int,default=540)
    p.add_argument("--frames",type=int,default=20,metavar="20..300")
    p.add_argument("--repeat",type=int,default=1,choices=(1,3))
    a=p.parse_args();setup(a)
    capture(a) if a.action=="capture" else compare(a)

if __name__=="__main__":main()
