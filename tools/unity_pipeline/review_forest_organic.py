#!/usr/bin/env python3
"""Native forest art, root stage evidence and separate Blender model previews."""
import argparse,json
from pathlib import Path
from PIL import Image
from review_glacier import grid,ROOT
MODES=("reference","forest-path","forest-roots","forest-root-break",
       "forest-approach","forest-oak","overview","forest-break")
def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--out",type=Path,default=ROOT/"art-review/forest-organic/final")
    p.add_argument("--before",type=Path,default=ROOT/"art-review/integrated-lighting/final")
    p.add_argument("--assets",type=Path,default=ROOT/"art-review/forest-organic")
    p.add_argument("--media",type=Path,default=ROOT/"docs/unity/media")
    a=p.parse_args();a.media.mkdir(parents=True,exist_ok=True);frames={};reports=[]
    for mode in MODES:
        image=a.out/f"forest-{mode}.png";r=json.loads(image.with_suffix(".json").read_text())
        assert r["arena"]=="forest" and r["mode"]==mode and r["renderer"]!="Null" and r["screenshot"]!="MISSING",r
        with Image.open(image) as im:
            assert im.size==(1280,720)
            im.convert("RGB").save(a.media/f"forest-organic-{mode}.webp",quality=90,method=6)
        frames[mode]=image;r["screenshot"]=f"forest-organic-{mode}.webp";reports.append(r)
    roots=next(r for r in reports if r["mode"]=="forest-roots")
    broken=next(r for r in reports if r["mode"]=="forest-root-break")
    assert roots["rootStage"]==0 and broken["rootStage"]==1 and roots["rootTile"]==broken["rootTile"]
    before=a.before/"forest-reference.png";prior=json.loads(before.with_suffix(".json").read_text())
    assert prior["arena"]=="forest" and prior["mode"]=="reference" and prior["renderer"]==reports[0]["renderer"] and prior["device"]==reports[0]["device"]
    with Image.open(ROOT/"docs/reference/six-arena-mood-sheet.png") as concept:
        crop=concept.crop((561,473,1108,889))
    grid([
        [("Concept · caminho e bosque ancestral",crop),("Unity · iluminação anterior",before),("Unity · novo caminho e dossel",frames["reference"])],
        [("Unity · trilha de peregrinação",frames["forest-path"]),("Unity · degraus físicos",frames["forest-approach"]),("Unity · carvalho ancestral",frames["forest-oak"])]
    ],a.media/"forest-organic-comparison.webp")
    grid([
        [("Unity · raiz intacta e colisão",frames["forest-roots"]),("Unity · raiz fraturada após impacto confirmado",frames["forest-root-break"])],
        [("Unity · arena completa",frames["overview"]),("Unity · setor e árvore destruídos",frames["forest-break"])]
    ],a.media/"forest-organic-physics.webp",640,360)
    models=(("Blender · carvalho","hero_forest_oak"),("Blender · pedestal de cristal","hero_forest_crystal"),("Blender · aduelas ornamentadas","forest_split_vault"))
    if all((a.assets/(name+".png")).is_file() for _,name in models):
        grid([[(title,a.assets/(name+".png")) for title,name in models]],a.media/"forest-organic-assets.webp",400,400)
    (a.media/"forest-organic-report.json").write_text(json.dumps({"native":True,"baselineReferenceMedianMs":prior["medianMs"],
              "rootOwner":roots["rootTile"],"rootStagesConfirmed":[0,1],"review_modes":reports},indent=2,ensure_ascii=False)+"\n")
    print("FOREST ORGANIC REVIEW PASS: matched reference, roots stages 0/1, eight native views")
if __name__=="__main__":main()
