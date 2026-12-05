"""Matched native images of the volcano, plus separate Blender evidence.
Runs only after real player capture; rejects missing/non-graphic reports."""
from pathlib import Path
import argparse,json
from PIL import Image
from review_glacier import grid,ROOT
MATCHED=("reference","volcano-approach","volcano-edge","overview")
DETAILS=("volcano-lava","volcano-eruption","volcano-break")
def main():
    cli=argparse.ArgumentParser()
    cli.add_argument("--before",type=Path,default=ROOT/"art-review/volcano-crust/before")
    cli.add_argument("--after",type=Path,default=ROOT/"art-review/volcano-crust/final")
    cli.add_argument("--assets",type=Path,default=ROOT/"art-review/volcano-crust")
    cli.add_argument("--media",type=Path,default=ROOT/"docs/unity/media")
    args=cli.parse_args();args.media.mkdir(parents=True,exist_ok=True)
    reports=[];shots={}
    for phase,folder,modes in (("before",args.before,MATCHED),("after",args.after,MATCHED+DETAILS)):
        for mode in modes:
            p=folder/f"volcano-{mode}.png";r=json.loads(p.with_suffix(".json").read_text())
            assert r["arena"]=="volcano" and r["mode"]==mode and r["renderer"]!="Null" and r["screenshot"]!="MISSING",r
            with Image.open(p) as im:
                assert im.size==(1280,720),p
                name=f"volcanic-crust-{mode.removeprefix('volcano-')}-{phase}.webp"
                im.convert("RGB").save(args.media/name,quality=88,method=5)
            r["phase"]=phase;r["screenshot"]=name
            shots[phase,mode]=p;reports.append(r)
    grid([[(f"{mode} · anterior",shots["before",mode]),(f"{mode} · atual",shots["after",mode])] for mode in MATCHED],
         args.media/"volcanic-crust-comparison.webp",640,360)
    with Image.open(ROOT/"docs/reference/six-arena-mood-sheet.png") as im:
        concept=im.crop((1112,52,1668,468))
    grid([[("Concept · Templo Vulcânico",concept),("Unity · câmera de jogo",shots["after","reference"])],
          [("Unity · escarpas e lava",shots["after","volcano-edge"]),("Unity · cratera em atividade",shots["after","volcano-eruption"])]],
         args.media/"volcanic-crust-concept.webp",640,360)
    grid([[("Unity · crostas e poça perigosa",shots["after","volcano-lava"]),("Unity · setor e pier em dano real",shots["after","volcano-break"])]],
         args.media/"volcanic-crust-physics.webp",640,360)
    scan=args.assets/"scan/cut-2.png";models=args.assets/"monument/gateway.png"
    if scan.is_file() and models.is_file():
        grid([[("Blender · recorte CC0 de falésia",scan),("Blender · novo relicário",models)]],
            args.media/"volcanic-crust-assets.webp",480,480)
    (args.media/"volcanic-crust-report.json").write_text(json.dumps({"native":True,"sameCameras":True,"reviews":reports},indent=2)+"\n")
    print("VOLCANIC CRUST REVIEW PASS",len(reports),"native frames")
if __name__=="__main__":main()
