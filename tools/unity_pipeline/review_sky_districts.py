#!/usr/bin/env python3
"""Audit the sky districts: Blender/engine triangle parity, phases, physical
fingerprints, native before/after views, profile counters and test results."""
import argparse
import json
import re
import xml.etree.ElementTree as ET
from pathlib import Path
from PIL import Image,ImageOps
from review_citadel_districts import ROOT, ARENAS, PHYSICAL, read, capture, gallery

BEFORE_VIEWS = ("reference","overview","sky-edge","sky-horizon","sky-crossing","sky-winch","sky-break")
DETAILS = ("overview","sky-edge","sky-horizon","sky-crossing","sky-winch","sky-winch-break","sky-break","sky-district","sky-drain")
MODELS = ("sky_limestone_cliff_1","sky_limestone_cliff_2","sky_scenic_island_1","sky_scenic_island_2","sky_scenic_island_3")


def test_summary(path):
    row = ET.parse(path).getroot().attrib
    if int(row.get("failed", "-1")) or int(row.get("passed", "0")) < 1:
        raise ValueError(f"Test result did not pass: {path}")
    return {key: int(row[key]) for key in ("total", "passed", "failed", "inconclusive", "skipped") if key in row}


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--work",type=Path,default=ROOT/"art-review/art-next/sky-districts")
    p.add_argument("--baseline",type=Path,default=ROOT/"art-review/art-next/citadel-release")
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity")
    args=p.parse_args();work,out=args.work,args.out;media=out/"media"
    old=read(args.baseline/"inspection.json");new=read(work/"inspection.json")
    geometry=[]
    for a in old["byArena"]:
        b=next(r for r in new["byArena"] if r["id"]==a["id"])
        if any(a[k]!=b[k] for k in PHYSICAL):
            raise ValueError("Physical or sector presentation topology changed: "+a["id"])
        if a["id"]!="sky" and a!=b:
            raise ValueError("Unexpected other-arena geometry change: "+a["id"])
        geometry.append({"before":a,"after":b,"samePhysicalFingerprint":True})
    before={m:capture(work,"baseline",m,"sky") for m in BEFORE_VIEWS}
    high={a:capture(work,"high","reference",a) for a in ARENAS}
    baseline_high={a:capture(args.baseline,"high","reference",a) for a in ARENAS}
    for a,(row,_) in baseline_high.items():
        for key in ("renderer","device","width","height","frames","mode","arena"):
            if row[key]!=high[a][0][key]:raise ValueError(f"Noncomparable arena profile: {a}/{key}")
    profiles={tier:high["sky"] if tier=="high" else capture(work,tier,"reference","sky") for tier in ("high","medium","potato")}
    views={m:capture(work,"details",m,"sky") for m in DETAILS}
    lights={a:capture(work,"lights","light-study",a) for a in ARENAS}
    for a,(row,_) in lights.items():
        if float(row["keyAlignment"])>.1 or row["lightOrigin"] not in ("panorama","moon","volcanic-plume"):
            raise ValueError("Incorrect live directional light: "+a)
    for m,(row,_) in before.items():
        after=high["sky"][0] if m=="reference" else views[m][0]
        for key in ("renderer","device","width","height","frames","mode","arena"):
            if row[key]!=after[key]:
                raise ValueError(f"Reference profile differs: {m}/{key}")
    for tier,(row,_) in profiles.items():
        if row["performance"]["quality"]!=tier:raise ValueError("Incorrect graphics preset: "+tier)
    if views["sky-winch-break"][0]["winchStage"]!=1:
        raise ValueError("Winch damage was not confirmed in the player")
    current=read(work/"sky-production.json")
    prior=read(work/"baseline-inventory.json")["assets"]
    imported=dict(re.findall(r"SKY_GEOMETRY_IMPORT_PASS (Models/sky_[^\s]+\.fbx) (\d+)",(work/"foundation.log").read_text()))
    assets=[]
    for name in MODELS:
        row=next(r for r in current if r["output"]==name+".fbx")
        initial=next(r for r in prior if r["output"]=="Models/"+row["output"])
        engine=int(imported.get("Models/"+row["output"],-1))
        if engine!=row["triangles"] or row["roundtrip"]!="pass" or row["degenerate_triangles"]:
            raise ValueError("Asset import mismatch: "+name)
        assets.append({"beforeTriangles":initial["triangles"],"unityTriangles":engine,**row})
    build=read(work/"build.json");oldbuild=read(args.baseline/"build.json")
    summary={"schema":1,"native":True,"buildBefore":{k:oldbuild[k] for k in ("bytes","compression","development","seconds")},
        "buildAfter":{k:build[k] for k in ("bytes","compression","development","seconds")},
        "baseline":[r[0] for r in before.values()],"baselineHigh":[r[0] for r in baseline_high.values()],"nativeHigh":[r[0] for r in high.values()],
        "profiles":[r[0] for r in profiles.values()],"lighting":[r[0] for r in lights.values()],"details":[r[0] for r in views.values()],
        "geometry":geometry,"assets":assets,"tests":{mode:test_summary(work/(mode+".xml")) for mode in ("editmode","playmode")}}
    out.mkdir(parents=True,exist_ok=True)
    (out/"sky-districts-report.json").write_text(json.dumps(summary,indent=2,ensure_ascii=False)+"\n",encoding="utf8")
    with Image.open(ROOT/"docs/reference/six-arena-mood-sheet.png") as im:
        concept=work/"sky-concept-crop.png";ImageOps.pad(im.crop((3,473,557,889)).convert("RGB"),(960,540),color="#17121d").save(concept)
    gallery(media/"sky-districts-comparison.webp",[
        [("Concept autoral",concept),("Antes · referência",before["reference"][1]),("Agora · referência",high["sky"][1])],
        [("Antes · travessia real",before["sky-crossing"][1]),("Agora · travessia real",views["sky-crossing"][1]),("Distrito suspenso",views["sky-district"][1])]])
    gallery(media/"sky-districts-context.webp",[
        [("Antes · borda",before["sky-edge"][1]),("Agora · borda",views["sky-edge"][1])],
        [("Antes · horizonte",before["sky-horizon"][1]),("Agora · horizonte",views["sky-horizon"][1])],
        [("Antes · conjunto",before["overview"][1]),("Agora · conjunto",views["overview"][1])]],w=640,h=360)
    gallery(media/"sky-districts-physics.webp",[
        [("Guincho em movimento",views["sky-winch"][1]),("Dano real no guincho",views["sky-winch-break"][1])],
        [("Setor quebrado",views["sky-break"][1]),("Cascata na boca esculpida",views["sky-drain"][1])]],w=640,h=360)
    gallery(media/"celestial-lighting-audit.webp",[
        [(f"{a} · {row[0]['lightOrigin']} · {row[0]['keyElevation']:.1f}°",row[1]) for a,row in list(lights.items())[:3]],
        [(f"{a} · {row[0]['lightOrigin']} · {row[0]['keyElevation']:.1f}°",row[1]) for a,row in list(lights.items())[3:]]],w=540,h=304)
    gallery(media/"sky-districts-profiles.webp",[[("Alto",profiles["high"][1]),("Médio",profiles["medium"][1]),("Batata",profiles["potato"][1])]])
    for m in ("sky-district","sky-drain","sky-edge","sky-horizon","sky-crossing","sky-break","overview"):
        with Image.open(views[m][1]) as im:im.convert("RGB").save(media/f"sky-districts-{m}.webp","WEBP",quality=89,method=6)
    labels=("claustro", "aqueduto", "templo dos ventos","escarpa")
    studio=(*MODELS[2:],MODELS[0]);paths=[work/"assets"/(key+".png") for key in studio]
    if all(x.is_file() for x in paths):
        gallery(media/"sky-districts-assets.webp",[[("Blender · "+label,path) for label,path in zip(labels,paths)]],w=330,h=330)
    print("SKY DISTRICTS PASS: 5 Blender/Unity mesh matches, 6 exact physical fingerprints, 6 arenas, 3 tiers, 9 details, 6 light studies")


if __name__=="__main__":main()
