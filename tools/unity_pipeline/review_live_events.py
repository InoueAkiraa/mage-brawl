#!/usr/bin/env python3
"""Native event review: deterministic phase capture, real profile counters,
   restoration and per-arena geometry invariants. Reusable for new event maps."""
import argparse
import json
import subprocess
import sys
import xml.etree.ElementTree as ET
from pathlib import Path
from PIL import Image
from review_citadel_districts import ROOT, gallery, read

EVENTS = {
    "sky": (("sky-event-tide","sky_tide","Maré de Nuvens"),
            ("sky-event-leviathans","sky_leviathans","Cortejo dos Leviatãs"),
            ("sky-event-windturn","sky_windturn","Virada dos Ventos")),
    "island": (("citadel-event-alignment","citadel_alignment","Arquivo Celeste"),
               ("citadel-event-parade","citadel_parade","Desfile dos Distritos Perdidos"),
               ("citadel-event-festival","citadel_festival","Feira dos Relicários Impossíveis")),
    "glacier": (("glacier-event-aurora","glacier_aurora","Aurora nas Fendas"),
                ("glacier-event-fracture","glacier_fracture","A Rachadura Antiga"),
                ("glacier-event-giant","glacier_giant","Sopro do Gigante Adormecido")),
    "volcano": (("volcano-event-caldera","volcano_caldera","Respiração do Caldeirão"),
                ("volcano-event-ash","volcano_ash","Cinzas de Obsidiana"),
                ("volcano-event-inversion","volcano_inversion","Nascente Invertida")),
    "forest": (("forest-event-bloom","forest_bloom","Floração Miraculosa"),
               ("forest-event-walking","forest_walking","Caminhada da Mata"),
               ("forest-event-carnival","forest_carnival","Carnaval dos Familiares")),
    "traps": (("traps-event-ghostbells","sanctuary_ghostbells","Marcha dos Sinos Fantasmas"),
              ("traps-event-resonance","sanctuary_resonance","Ressonância dos Oito Altares"),
              ("traps-event-mirror-moon","sanctuary_mirror_moon","Lua Espelhada"))
}
TIERS=("high","medium","potato")
PHASES=("before","warning","active","wide","recovery","after")

def capture(args):
    from dev import display
    with display() as env:
        for tier in args.quality or TIERS:
            cmd=[sys.executable,str(ROOT/"tools/unity_pipeline/review_arenas.py"),
                 "--player",str(args.player),"--arena",args.arena,"--quality",tier,
                 "--width",str(args.width),"--height",str(args.height),"--frames",str(args.frames),
                 "--out",str(args.work/tier)]
            if args.glcore:cmd.append("--glcore")
            for mode,_,_ in EVENTS[args.arena]:
                if not args.mode or mode in args.mode:cmd.extend(("--mode",mode))
            subprocess.run(cmd,env=env,check=True)

def tests(path):
    root=ET.parse(path).getroot()
    if int(root.get("failed","-1"))!=0 or int(root.get("passed","0"))<1:
        raise ValueError("Test gate failed: "+str(path))
    return {k:int(root.get(k,"0")) for k in ("total","passed","failed","skipped")}

def validate(args,mode,event,tier):
    stem=f"{args.arena}-{mode}"
    base=args.work/tier
    row=read(base/(stem+".json"))
    if row["arena"]!=args.arena or row["mode"]!=mode or row["eventId"]!=event or row["quality"]!=tier or row["renderer"]=="Null":
        raise ValueError("Invalid native result "+stem)
    if not row["restored"] or row["collidersBefore"]!=row["collidersAfter"] or row["frames"]!=args.frames:
        raise ValueError("Lifecycle/profile gate failed "+stem)
    if (row["width"],row["height"])!=(args.width,args.height):raise ValueError("Different review resolution")
    for key in ("beforePerformance","performance"):
        perf=row[key]
        if perf["quality"]!=tier or not all(any(c["name"]==name and c["samples"]>0 for c in perf["counters"]) for name in ("Draw Calls Count","Triangles Count","Render Textures Bytes","Total Used Memory")):
            raise ValueError("Missing measured native counters "+stem)
    phases={p["phase"]:p for p in row["phases"]}
    if tuple(phases)!=PHASES:raise ValueError("Missing phase "+stem)
    if not (.05<phases["warning"]["intensity"]<.26 and phases["active"]["intensity"]>.99 and .1<phases["recovery"]["intensity"]<.9):
        raise ValueError("Incorrect visual envelope "+stem)
    for k in ("before","after"):
        p=phases[k]
        if p["objects"] or p["uniqueTriangles"] or p["intensity"] or p["gravity"]!=1 or any(p["cloud"].values()) or any(p["gust"].values()) or any(p.get(k,0) for k in ("districtDisplacement","crownAlignment","festivalRelics","carnivalHats","carnivalCharms")) or any(p.get("eventSky",{}).values()) or p.get("volcanicPulse",0):
            raise ValueError("Event state leaked "+stem)
    for p in row["phases"]:
        file=base/p["screenshot"]
        with Image.open(file) as im:
            if im.size!=(args.width,args.height):raise ValueError("Bad native screenshot "+str(file))
            im.verify()
    active=phases["active"]
    if event=="sky_windturn":
        expected={"high":12,"medium":9,"potato":6}[tier]
        if abs(active["gravity"]-.78)>.001 or active["objects"]!=expected or active["gust"]["z"]<=0:
            raise ValueError("Wind authority/visibility failed "+stem)
    elif event=="sky_leviathans":
        if active["objects"]!=3 or not 5000<active["uniqueTriangles"]<10000:raise ValueError("Leviathan mesh gate")
    elif event=="sky_tide":
        if active["cloud"]["x"]<35 or active["objects"]:raise ValueError("Optical tide missing")
    elif event=="citadel_alignment":
        if abs(active["gravity"]-.86)>.001 or active["crownAlignment"]<.99 or active["eventSky"]["x"]!=1 or active["eventSky"]["y"]<.99 or active["objects"]!={"high":7,"medium":5,"potato":4}[tier]:
            raise ValueError("Celestial alignment authority/visibility gate "+stem)
    elif event=="citadel_parade":
        if active["gravity"]!=1 or active["districtDisplacement"]<15 or active["objects"]!={"high":10,"medium":8,"potato":5}[tier]:
            raise ValueError("District parade visibility gate "+stem)
    elif event=="citadel_festival":
        if (active["festivalRelics"]!=5 or len(set(active["worldArtifacts"]))!=4 or
            active["firstPersonArtifact"]!=active["worldArtifacts"][0] or not row["inspectionStarted"] or
            row["inspectionDisplacement"]<.045 or len(row["artifactScreenshots"])!=3):
            raise ValueError("Festival relic/inspection gate "+stem)
        files=[row["inspectionScreenshot"]]+[a["screenshot"] for a in row["artifactScreenshots"]]
        for file in files:
            with Image.open(base/file) as im:
                if im.size!=(args.width,args.height):raise ValueError("Bad artifact screenshot "+file)
                im.verify()
        row["inspectionScreenshot"]=(Path(tier)/row["inspectionScreenshot"]).as_posix()
        for a in row["artifactScreenshots"]:a["screenshot"]=(Path(tier)/a["screenshot"]).as_posix()
    elif event.startswith("volcano_"):
        expected={"volcano_caldera":(21,14,9),"volcano_ash":(9,7,5),"volcano_inversion":(20,14,9)}[event][TIERS.index(tier)]
        if active["objects"]!=expected or active["uniqueTriangles"]<500:
            raise ValueError("Volcanic geometry/budget gate "+stem)
        if event in ("volcano_ash","volcano_inversion") and active.get("volcanicPulse",0)<=0:
            raise ValueError("Missing thermal emission "+stem)
        if event=="volcano_inversion" and abs(active["gravity"]-.84)>.001:raise ValueError("Gravity mismatch")
    elif event.startswith("sanctuary_"):
        expected={"sanctuary_ghostbells":(12,9,6),"sanctuary_resonance":(16,12,8),"sanctuary_mirror_moon":(8,6,5)}[event][TIERS.index(tier)]
        if active["objects"]!=expected or active["uniqueTriangles"]<500:raise ValueError("Sanctuary geometry/budget gate "+stem)
    elif event.startswith("glacier_"):
        expected={"glacier_aurora":(6,5,3),"glacier_giant":(11,9,6)}
        if event in expected and active["objects"]!=expected[event][TIERS.index(tier)]:raise ValueError("Glacier budget "+stem)
        if event=="glacier_fracture" and not 1<=active["objects"]<=30:raise ValueError("Fissure budget "+stem)
        if event=="glacier_aurora" and active["eventSky"]["x"]!=31:raise ValueError("Aurora atmosphere missing")
        if event=="glacier_giant" and abs(active["friction"]-.8)>.001:raise ValueError("Glacier friction")
        if active["uniqueTriangles"]<1:raise ValueError("Glacier geometry missing")
    elif event.startswith("forest_"):
        expected={"forest_bloom":(21,16,10),"forest_walking":(12,9,6),"forest_carnival":(9,9,9)}[event][TIERS.index(tier)]
        if active["objects"]!=expected or active["uniqueTriangles"]<1:raise ValueError("Forest geometry/budget "+stem)
        if event=="forest_carnival":
            if active["carnivalHats"]!=4 or active["carnivalCharms"]!=5 or len(row["artifactScreenshots"])!=3:raise ValueError("Carnival hat/charm gate")
            for art in row["artifactScreenshots"]:
                with Image.open(base/art["screenshot"]) as im:
                    if im.size!=(args.width,args.height):raise ValueError("Bad carnival screenshot")
                    im.verify()
                art["screenshot"]=(Path(tier)/art["screenshot"]).as_posix()
    else:
        if active["objects"]<1 or active["uniqueTriangles"]<1:raise ValueError("Missing event geometry "+stem)
    row["screenshot"]=(Path(tier)/(stem+".png")).as_posix()
    for p in row["phases"]:p["screenshot"]=(Path(tier)/p["screenshot"]).as_posix()
    return row,phases

def verify_native_fingerprint(work,arena,mode,tier):
    marker=work.parent/"native-fingerprint.txt"
    if not marker.is_file():return # older recorded checkpoint
    proof=work/tier/(arena+"-"+mode+".build.sha256")
    if not proof.is_file() or proof.read_text().strip()!=marker.read_text().strip():
        raise ValueError("Capture belongs to another native build: "+arena+" "+mode+" "+tier)

def report(args):
    out=args.out;media=out/"media"
    rows=[];comparisons=[];phase_gallery=[];profile_gallery=[]
    for mode,event,label in EVENTS[args.arena]:
        for tier in TIERS:verify_native_fingerprint(args.work,args.arena,mode,tier)
        profiles={tier:validate(args,mode,event,tier) for tier in TIERS}
        for row,_ in profiles.values():rows.append(row)
        high=profiles["high"][1]
        def file(tier,phase):return args.work/profiles[tier][1][phase]["screenshot"]
        comparisons.append([(label+" · Antes",file("high","before")),
                            ("Clímax",file("high","active")),("Horizonte",file("high","wide"))])
        phase_gallery.append([(label+" · Aviso",file("high","warning")),("Clímax",file("high","active")),
                              ("Retorno",file("high","recovery")),("Restaurado",file("high","after"))])
        profile_gallery.append([(label+" · Alto",file("high","active")),("Médio",file("medium","active")),("Batata",file("potato","active"))])
        media.mkdir(parents=True,exist_ok=True)
        for phase in ("active","wide"):
            with Image.open(file("high",phase)) as im:im.convert("RGB").save(media/f"live-{event}-{phase}.webp","WEBP",quality=89,method=6)
        if event=="forest_carnival":
            row=profiles["high"][0]
            gallery(media/"live-forest-carnival-artifacts.webp",[[("Primeira pessoa",file("high","active")),*( (a["artifact"],args.work/a["screenshot"]) for a in row["artifactScreenshots"]) ]],w=445,h=250)
        if event=="citadel_festival":
            row=profiles["high"][0]
            gallery(media/"live-island-festival-artifacts.webp",[
                [(high["active"]["firstPersonArtifact"]+" · Primeira pessoa",file("high","active")),
                 ("Inspeção",args.work/row["inspectionScreenshot"])],
                [(a["artifact"],args.work/a["screenshot"]) for a in row["artifactScreenshots"]]],w=555,h=312)
    # Do not quietly accept changes to unrelated arenas or physical meshes.
    old=read(args.baseline/"inspection.json");new=read(args.work/"inspection.json")
    by_id={x["id"]:x for x in old["byArena"]}
    if by_id!={x["id"]:x for x in new["byArena"]}:raise ValueError("An arena prefab geometry invariant changed")
    build=read(args.work/"build.json");previous=read(args.baseline/"build.json")
    summary={"schema":1,"native":True,"arena":args.arena,"buildBefore":{k:previous[k] for k in ("bytes","compression","development","seconds")},
             "buildAfter":{k:build[k] for k in ("bytes","compression","development","seconds")},
             "sameArenaGeometry":True,"geometry":[x for x in new["byArena"]],
             "tests":{m:tests(args.work/(m+".xml")) for m in ("editmode","playmode")}, "reviews":rows}
    (out/f"live-{args.arena}-report.json").write_text(json.dumps(summary,indent=2,ensure_ascii=False)+"\n",encoding="utf8")
    gallery(media/f"live-{args.arena}-comparison.webp",comparisons,w=555,h=312)
    gallery(media/f"live-{args.arena}-phases.webp",phase_gallery,w=445,h=250)
    gallery(media/f"live-{args.arena}-profiles.webp",profile_gallery,w=555,h=312)
    print(f"LIVE EVENTS PASS: {len(rows)} real native reviews, six phases each, {len(by_id)} unchanged arenas")

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("action",choices=("capture","report"))
    p.add_argument("--arena",choices=tuple(EVENTS),default="sky")
    p.add_argument("--work",type=Path)
    p.add_argument("--baseline",type=Path)
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity")
    p.add_argument("--player",type=Path,default=ROOT/"unity/Builds/BrawlArcano.x86_64")
    p.add_argument("--width",type=int,default=1280);p.add_argument("--height",type=int,default=720)
    p.add_argument("--frames",type=int,default=30)
    p.add_argument("--quality",choices=TIERS,action="append");p.add_argument("--mode",action="append")
    p.add_argument("--glcore",action="store_true")
    a=p.parse_args();a.work=(a.work or ROOT/("art-review/art-next/live-sky" if a.arena=="sky" else "art-review/art-next/live-citadel-v2" if a.arena=="island" else f"art-review/art-next/live-{a.arena}")).resolve()
    a.baseline=a.baseline or ROOT/("art-review/art-next/sky-districts" if a.arena=="sky" else "art-review/art-next/live-citadel")
    allowed={m for m,_,_ in EVENTS[a.arena]}
    if a.mode and not set(a.mode)<=allowed:p.error("Unknown event mode for arena: "+str(a.mode))
    if a.action=="capture":capture(a)
    else:report(a)
if __name__=="__main__":main()
