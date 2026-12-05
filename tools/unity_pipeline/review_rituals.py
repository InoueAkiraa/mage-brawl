#!/usr/bin/env python3
"""Native timed ritual review; all images/counters come from desktop player."""
import argparse,json,subprocess,sys
from pathlib import Path
from PIL import Image
from review_citadel_districts import ROOT,gallery,read
from review_arenas import ARENAS
from review_live_events import TIERS,tests,verify_native_fingerprint

RITUALS=(("meteorfall","Chuva do Fim"),("astral_shift","Ruptura Astral"),("frost_age","Era do Silêncio"))
PHASES=("before","warning","approach","impact","active","wide","recovery","after")

def capture(a):
    from dev import display
    with display() as env:
        for tier in a.quality or TIERS:
            cmd=[sys.executable,str(ROOT/"tools/unity_pipeline/review_arenas.py"),"--player",str(a.player),
                "--arena",a.arena,"--quality",tier,"--width",str(a.width),"--height",str(a.height),
                "--frames",str(a.frames),"--out",str(a.work/tier)]
            if a.glcore:cmd.append("--glcore")
            for id,_ in RITUALS:
                if not a.ritual or id in a.ritual:cmd.extend(("--mode","ritual-review-"+id))
            subprocess.run(cmd,env=env,check=True)

def validate(a,id,tier):
    stem=f"{a.arena}-ritual-review-{id}"
    base=a.work/tier;row=read(base/(stem+".json"))
    if row["arena"]!=a.arena or row["mode"]!="ritual-review-"+id or row["ritualId"]!=id or row["quality"]!=tier or row["renderer"]=="Null":
        raise ValueError("Invalid native ritual result "+stem)
    if not all(row[k] for k in ("restored","sourcePreserved","damagePreserved")) or row["confirmedImpacts"]!=row["initialMarks"] or row["initialMarks"]<1 or row["collidersBefore"]!=row["collidersAfter"]:
        raise ValueError("Ritual authority/restore gate "+stem)
    if (row["width"],row["height"],row["frames"])!=(a.width,a.height,a.frames):
        raise ValueError("Review sampling mismatch "+stem)
    for key in ("beforePerformance","performance"):
        perf=row[key]
        if perf["quality"]!=tier or not all(any(c["name"]==name and c["samples"]>0 for c in perf["counters"]) for name in ("Draw Calls Count","Triangles Count","Render Textures Bytes","Total Used Memory")):
            raise ValueError("Missing measured native counters "+stem)
    phases={p["phase"]:p for p in row["phases"]}
    if tuple(phases)!=PHASES:raise ValueError("Missing phase "+stem)
    for label in ("before","after"):
        p=phases[label]
        if p["weather"] or p["strength"] or p["running"] or p["marks"] or p["incoming"] or p["weatherObjects"] or p["weatherTriangles"] or p["frostSlots"] or p["gravity"]!=1 or p["friction"]!=1 or any(p["sky"].values()) or any(p["source"].values()):
            raise ValueError("Weather leaked "+stem)
    w=phases["warning"];active=phases["active"];rec=phases["recovery"]
    if w["weather"]!=id or w["running"] or not .2<w["strength"]<.57 or w["confirmed"] or w["gravity"]!=1 or w["friction"]!=1:
        raise ValueError("Ritual warning safety "+stem)
    if not active["running"] or active["strength"]<.99 or active["weatherObjects"]<1 or active["weatherTriangles"]<1 or phases["impact"]["confirmed"]!=1 or not 0<rec["strength"]<.65:
        raise ValueError("Climax/impact/recovery gate "+stem)
    if id=="meteorfall" and w["incoming"]<1:raise ValueError("Meteor approach missing")
    if id=="astral_shift" and abs(active["gravity"]-.46)>.001:raise ValueError("Astral rule mismatch")
    if id=="frost_age" and (abs(active["friction"]-.36)>.001 or active["frostSlots"]<1):raise ValueError("Frost layer or friction missing")
    for p in phases.values():
        file=base/p["screenshot"]
        with Image.open(file) as im:
            if im.size!=(a.width,a.height):raise ValueError("Bad screenshot "+str(file))
            im.verify()
        p["screenshot"]=(Path(tier)/p["screenshot"]).as_posix()
    row["screenshot"]=(Path(tier)/(stem+".png")).as_posix()
    return row,phases

def report(a):
    out=a.out;media=out/"media";media.mkdir(parents=True,exist_ok=True)
    builds=read(a.metadata/"build.json");old=read(a.baseline/"build.json")
    geoms=read(a.metadata/"inspection.json")["byArena"]
    if {v["id"]:v for v in geoms}!={v["id"]:v for v in read(a.baseline/"inspection.json")["byArena"]}:raise ValueError("Arena geometry changed")
    rows=[];comparisons=[];profiles=[];timeline=[]
    for id,title in RITUALS:
        for tier in TIERS:verify_native_fingerprint(a.work,a.arena,"ritual-review-"+id,tier)
        tiers={tier:validate(a,id,tier) for tier in TIERS}
        for row,_ in tiers.values():rows.append(row)
        def path(tier,phase):return a.work/tiers[tier][1][phase]["screenshot"]
        comparisons.append([(title+" · Antes",path("high","before")),("Clímax",path("high","active")),("Horizonte",path("high","wide"))])
        timeline.append([(title+" · Aproximação",path("high","approach")),("Impacto",path("high","impact")),("Retorno",path("high","recovery")),("Restaurado",path("high","after"))])
        profiles.append([(title+" · Alto",path("high","active")),("Médio",path("medium","active")),("Batata",path("potato","active"))])
        for phase in ("approach","impact","wide"):
            with Image.open(path("high",phase)) as im:im.convert("RGB").save(media/f"ritual-{a.arena}-{id}-{phase}.webp","WEBP",quality=89,method=6)
    result={"schema":1,"native":True,"arena":a.arena,"sameArenaGeometry":True,"geometry":geoms,
        "buildBefore":{k:old[k] for k in ("bytes","compression","development","seconds")},
        "buildAfter":{k:builds[k] for k in ("bytes","compression","development","seconds")},
        "tests":{m:tests(a.metadata/(m+".xml")) for m in ("editmode","playmode")},"reviews":rows}
    (out/f"ritual-{a.arena}-report.json").write_text(json.dumps(result,indent=2,ensure_ascii=False)+"\n")
    gallery(media/f"ritual-{a.arena}-comparison.webp",comparisons,w=555,h=312)
    gallery(media/f"ritual-{a.arena}-phases.webp",timeline,w=445,h=250)
    gallery(media/f"ritual-{a.arena}-profiles.webp",profiles,w=555,h=312)
    print(f"RITUALS PASS: {len(rows)} real reviews, eight phases each, actual damage preserved")

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("action",choices=("capture","report"))
    p.add_argument("--arena",choices=ARENAS,default="island")
    p.add_argument("--work",type=Path)
    p.add_argument("--metadata",type=Path,default=ROOT/"art-review/art-next/phenomena-v3")
    p.add_argument("--baseline",type=Path,default=ROOT/"art-review/art-next/live-citadel")
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity")
    p.add_argument("--player",type=Path,default=ROOT/"unity/Builds/BrawlArcano.x86_64")
    p.add_argument("--width",type=int,default=1024);p.add_argument("--height",type=int,default=576);p.add_argument("--frames",type=int,default=12)
    p.add_argument("--quality",choices=TIERS,action="append")
    p.add_argument("--ritual",choices=tuple(id for id,_ in RITUALS),action="append")
    p.add_argument("--glcore",action="store_true")
    a=p.parse_args();a.work=(a.work or a.metadata/("ritual-"+a.arena)).resolve()
    if a.action=="capture":capture(a)
    else:report(a)
if __name__=="__main__":main()
