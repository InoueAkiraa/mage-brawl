#!/usr/bin/env python3
"""Produce a native review of both deterministic Festival artifact cohorts."""
import argparse,json
from pathlib import Path
from types import SimpleNamespace
from PIL import Image
from review_citadel_districts import ROOT,gallery,read
from review_live_events import validate,TIERS,tests,verify_native_fingerprint

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--metadata",type=Path,default=ROOT/"art-review/art-next/phenomena-v3")
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity")
    p.add_argument("--frames",type=int,default=8);p.add_argument("--width",type=int,default=960);p.add_argument("--height",type=int,default=540)
    a=p.parse_args()
    opts=SimpleNamespace(arena="island",work=a.metadata/"live-island",frames=a.frames,width=a.width,height=a.height)
    for q in TIERS:verify_native_fingerprint(opts.work,"island","citadel-event-festival",q)
    verify_native_fingerprint(opts.work,"island","citadel-event-festival-classic","high")
    modern={q:validate(opts,"citadel-event-festival","citadel_festival",q) for q in TIERS}
    classic=validate(opts,"citadel-event-festival-classic","citadel_festival","high")
    old={"Bule do Oráculo","Sino do Riso","Lamparina do Caos","Ampulheta Desastrada"}
    new={"Scanner Interdimensional","Câmera do Amanhã","Holofote da Realidade","Console do Outro Mundo"}
    for row,phases in modern.values():
        if row["matchSeed"]!=401 or set(phases["active"]["worldArtifacts"])!=new:raise ValueError("Wrong modern cohort")
    if classic[0]["matchSeed"]!=400 or set(classic[1]["active"]["worldArtifacts"])!=old:raise ValueError("Wrong classic cohort")
    root=opts.work;media=a.out/"media"
    modern_row,modern_p=modern["high"]
    def path(phases,phase):return root/phases[phase]["screenshot"]
    gallery(media/"festival-v2-comparison.webp",[
        [("Cajado original",path(modern_p,"before")),("Câmera do Amanhã",path(modern_p,"active")),("Inspeção",root/modern_row["inspectionScreenshot"])],
        [("Família clássica",path(classic[1],"active")),("Inspeção clássica",root/classic[0]["inspectionScreenshot"]),("Restaurado",path(modern_p,"after"))]],w=555,h=312)
    gallery(media/"festival-v2-world.webp",[
        [(x["artifact"],root/x["screenshot"]) for x in modern_row["artifactScreenshots"]],
        [(x["artifact"],root/x["screenshot"]) for x in classic[0]["artifactScreenshots"]]],w=555,h=312)
    gallery(media/"festival-v2-profiles.webp",[
        [(q,path(modern[q][1],"active")) for q in TIERS]],w=555,h=312)
    for key,file in (("active",path(modern_p,"active")),("inspect",root/modern_row["inspectionScreenshot"])):
        with Image.open(file) as im:im.convert("RGB").save(media/f"festival-v2-{key}.webp","WEBP",quality=91,method=6)
    rows=[v[0] for v in modern.values()]+[classic[0]]
    (a.out/"festival-v2-report.json").write_text(json.dumps({"native":True,"reviews":rows,"tests":{m:tests(a.metadata/(m+".xml")) for m in ("editmode","playmode")}},indent=2,ensure_ascii=False)+"\n")
    print("FESTIVAL PASS: both cohorts, eight unique artifacts, three native presets")
if __name__=="__main__":main()
