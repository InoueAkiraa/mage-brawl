#!/usr/bin/env python3
"""Compose verified native volcano review frames; Blender images are separate asset evidence."""
import argparse,json
from pathlib import Path
from PIL import Image
from review_glacier import grid,ROOT
MODES=("reference","volcano-approach","volcano-edge","overview","volcano-break")
def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--out",type=Path,default=ROOT/"art-review/volcano-production/final")
    p.add_argument("--assets",type=Path,default=ROOT/"art-review/volcano-production")
    p.add_argument("--media",type=Path,default=ROOT/"docs/unity/media")
    a=p.parse_args();a.media.mkdir(parents=True,exist_ok=True)
    captures={};reports=[]
    for mode in MODES:
        frame=a.out/f"volcano-{mode}.png";report=json.loads(frame.with_suffix(".json").read_text())
        if report["arena"]!="volcano" or report["mode"]!=mode or report["renderer"]=="Null" or report["screenshot"]=="MISSING":raise ValueError(mode)
        with Image.open(frame) as im:
            if im.size!=(1280,720):raise ValueError(frame)
            im.convert("RGB").save(a.media/f"volcano-production-{mode}.webp",quality=90,method=6)
        report["screenshot"]=f"volcano-production-{mode}.webp";captures[mode]=frame;reports.append(report)
    with Image.open(ROOT/"docs/reference/six-arena-mood-sheet.png") as im:concept=im.crop((1112,52,1668,468))
    grid([[("Concept aprovado · Vulcão",concept),("Unity · antes desta passagem",a.media/"extreme-volcano-reference.webp"),("Unity · mesma câmera, nova arte",captures["reference"])],
          [("Unity · fachada do templo",captures["volcano-approach"]),("Unity · escarpas de basalto",captures["volcano-edge"]),("Unity · arena completa",captures["overview"])]],a.media/"volcano-production-comparison.webp")
    grid([[("Unity · basalto e lava",captures["volcano-edge"]),("Unity · setor e colunata destruídos",captures["volcano-break"])]],a.media/"volcano-production-physics.webp",640,360)
    names=[("Blender · santuário","hero_volcano_gateway"),("Blender · pilar","hero_volcano_ward"),("Blender · escarpa","volcano_basalt_cliff_1"),("Blender · caldeira","volcano_active_caldera")]
    if all((a.assets/(name+".png")).exists() for _,name in names):
        grid([[(title,a.assets/(name+".png")) for title,name in names[:2]],[(title,a.assets/(name+".png")) for title,name in names[2:]]],a.media/"volcano-production-assets.webp",400,400)
    (a.media/"volcano-production-report.json").write_text(json.dumps({"native":True,"review_modes":reports},indent=2,ensure_ascii=False)+"\n")
    print("VOLCANO REVIEW PASS:",", ".join(MODES))
if __name__=="__main__":main()
