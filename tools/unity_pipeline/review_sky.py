#!/usr/bin/env python3
"""Native sky arena concept comparison and separate Blender asset previews."""
import argparse,json
from pathlib import Path
from PIL import Image
from review_glacier import grid,ROOT
MODES=("reference","sky-crossing","sky-edge","overview","sky-break")
def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--out",type=Path,default=ROOT/"art-review/sky-production/final")
    p.add_argument("--assets",type=Path,default=ROOT/"art-review/sky-production")
    p.add_argument("--media",type=Path,default=ROOT/"docs/unity/media")
    a=p.parse_args();a.media.mkdir(parents=True,exist_ok=True)
    captures={};reports=[]
    for mode in MODES:
        frame=a.out/f"sky-{mode}.png";report=json.loads(frame.with_suffix(".json").read_text())
        if report["arena"]!="sky" or report["mode"]!=mode or report["renderer"]=="Null" or report["screenshot"]=="MISSING":raise ValueError(mode)
        with Image.open(frame) as im:
            if im.size!=(1280,720):raise ValueError(frame)
            im.convert("RGB").save(a.media/f"sky-production-{mode}.webp",quality=90,method=6)
        report["screenshot"]=f"sky-production-{mode}.webp";captures[mode]=frame;reports.append(report)
    with Image.open(ROOT/"docs/reference/six-arena-mood-sheet.png") as im:concept=im.crop((3,473,557,889))
    grid([[("Concept aprovado · Ruínas no Céu",concept),("Unity · antes desta passagem",a.media/"biome-sky-reference.webp"),("Unity · nova composição",captures["reference"])],
          [("Unity · travessia suspensa real",captures["sky-crossing"]),("Unity · escarpas e nuvens",captures["sky-edge"]),("Unity · arena completa",captures["overview"])]],a.media/"sky-production-comparison.webp")
    grid([[("Unity · vãos, terraços e nuvens",captures["sky-edge"]),("Unity · ponte e arco destruídos",captures["sky-break"])]],a.media/"sky-production-physics.webp",640,360)
    names=[("Blender · portal esculpido","sky_carved_vault"),("Blender · pilar","hero_sky_pier"),("Blender · ilha inteira","sky_scenic_island_1"),("Blender · volume de nuvem","sky_cloud_bank_2")]
    if all((a.assets/(name+".png")).exists() for _,name in names):
        grid([[(title,a.assets/(name+".png")) for title,name in names[:2]],[(title,a.assets/(name+".png")) for title,name in names[2:]]],a.media/"sky-production-assets.webp",400,400)
    (a.media/"sky-production-report.json").write_text(json.dumps({"native":True,"review_modes":reports},indent=2,ensure_ascii=False)+"\n")
    print("SKY REVIEW PASS:",", ".join(MODES))
if __name__=="__main__":main()
