#!/usr/bin/env python3
"""Compare actual native forest captures with the approved concept; separate
Blender renders only for the asset gallery, not gameplay evidence."""
import argparse,json
from pathlib import Path
from PIL import Image
from review_glacier import grid,ROOT
MODES=("reference","forest-court","forest-oak","overview","forest-break")
def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--out",type=Path,default=ROOT/"art-review/forest-production/final")
    p.add_argument("--assets",type=Path,default=ROOT/"art-review/forest-production")
    p.add_argument("--media",type=Path,default=ROOT/"docs/unity/media")
    a=p.parse_args();a.media.mkdir(parents=True,exist_ok=True)
    captures={};reports=[]
    for mode in MODES:
        frame=a.out/f"forest-{mode}.png";report=json.loads(frame.with_suffix(".json").read_text())
        if report["arena"]!="forest" or report["mode"]!=mode or report["renderer"]=="Null" or report["screenshot"]=="MISSING":raise ValueError(mode)
        with Image.open(frame) as im:
            if im.size!=(1280,720):raise ValueError(frame)
            im.convert("RGB").save(a.media/f"forest-production-{mode}.webp",quality=90,method=6)
        report["screenshot"]=f"forest-production-{mode}.webp";captures[mode]=frame;reports.append(report)
    with Image.open(ROOT/"docs/reference/six-arena-mood-sheet.png") as im:concept=im.crop((561,473,1108,889))
    grid([[("Concept aprovado · Floresta",concept),("Unity · antes desta passagem",a.media/"biome-forest-reference.webp"),("Unity · nova composição",captures["reference"])],
          [("Unity · praça de ritual",captures["forest-court"]),("Unity · carvalho e raízes",captures["forest-oak"]),("Unity · arena completa",captures["overview"])]],a.media/"forest-production-comparison.webp")
    grid([[("Unity · carvalho e templo intactos",captures["forest-court"]),("Unity · copa, setor e arco destruídos",captures["forest-break"])]],a.media/"forest-production-physics.webp",640,360)
    names=[("Blender · carvalho","hero_forest_oak"),("Blender · pilar esculpido","hero_forest_pier"),("Blender · árvore média CC0","forest_tree_medium_1"),("Blender · sete árvores agrupadas","forest_grove_2")]
    if all((a.assets/(name+".png")).exists() for _,name in names):
        grid([[(title,a.assets/(name+".png")) for title,name in names[:2]],[(title,a.assets/(name+".png")) for title,name in names[2:]]],a.media/"forest-production-assets.webp",400,400)
    (a.media/"forest-production-report.json").write_text(json.dumps({"native":True,"review_modes":reports},indent=2,ensure_ascii=False)+"\n")
    print("FOREST REVIEW PASS:",", ".join(MODES))
if __name__=="__main__":main()
