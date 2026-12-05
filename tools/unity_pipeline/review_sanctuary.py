#!/usr/bin/env python3
"""Compose native sanctuary evidence and separate Blender-only asset previews."""
import argparse,json
from pathlib import Path
from PIL import Image
from review_glacier import grid,ROOT
MODES=("reference","traps-approach","traps-obelisk","overview","traps-break")
def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--out",type=Path,default=ROOT/"art-review/sanctuary-production/final")
    p.add_argument("--assets",type=Path,default=ROOT/"art-review/sanctuary-production")
    p.add_argument("--media",type=Path,default=ROOT/"docs/unity/media")
    a=p.parse_args();a.media.mkdir(parents=True,exist_ok=True)
    captures={};reports=[]
    for mode in MODES:
        frame=a.out/f"traps-{mode}.png";report=json.loads(frame.with_suffix(".json").read_text())
        assert report["arena"]=="traps" and report["mode"]==mode and report["renderer"]!="Null" and report["screenshot"]!="MISSING"
        with Image.open(frame) as im:
            assert im.size==(1280,720);im.convert("RGB").save(a.media/f"sanctuary-production-{mode}.webp",quality=90,method=6)
        report["screenshot"]=f"sanctuary-production-{mode}.webp";captures[mode]=frame;reports.append(report)
    with Image.open(ROOT/"docs/reference/six-arena-mood-sheet.png") as im:concept=im.crop((1112,473,1668,889))
    grid([[("Concept aprovado · Santuário",concept),("Unity · antes desta passagem",a.media/"extreme-traps-reference.webp"),("Unity · nova composição",captures["reference"])],
          [("Unity · fachada e degraus",captures["traps-approach"]),("Unity · obelisco esculpido",captures["traps-obelisk"]),("Unity · arena completa",captures["overview"])]],a.media/"sanctuary-production-comparison.webp")
    grid([[("Unity · aproximação física",captures["traps-approach"]),("Unity · setor, braseiro e arco destruídos",captures["traps-break"])]],a.media/"sanctuary-production-physics.webp",640,360)
    names=[("Blender · fachada","hero_sanctuary_gateway"),("Blender · obelisco de gelo","hero_sanctuary_obelisk_4"),("Blender · braseiro físico","hero_sanctuary_brazier"),("Blender · torre da ruína","sanctuary_cloister_1")]
    if all((a.assets/(name+".png")).exists() for _,name in names):
        grid([[(title,a.assets/(name+".png")) for title,name in names[:2]],[(title,a.assets/(name+".png")) for title,name in names[2:]]],a.media/"sanctuary-production-assets.webp",400,400)
    (a.media/"sanctuary-production-report.json").write_text(json.dumps({"native":True,"review_modes":reports},indent=2,ensure_ascii=False)+"\n")
    print("SANCTUARY REVIEW PASS:",", ".join(MODES))
if __name__=="__main__":main()
