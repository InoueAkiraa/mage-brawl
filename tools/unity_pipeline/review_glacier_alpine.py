#!/usr/bin/env python3
"""Assemble the new glacier evidence from actual native and Blender outputs."""
import argparse,json
from pathlib import Path
from PIL import Image
from review_glacier import ROOT,grid
MODES=("reference","glacier-bridge","glacier-edge","overview","glacier-break","glacier-dais","glacier-alpine","glacier-snow")
def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--out",type=Path,default=ROOT/"art-review/glacier-alpine/final")
    p.add_argument("--assets",type=Path,default=ROOT/"art-review/glacier-alpine")
    p.add_argument("--baseline",type=Path,default=ROOT/"docs/unity/media/glacier-alpine-baseline.webp")
    p.add_argument("--media",type=Path,default=ROOT/"docs/unity/media")
    a=p.parse_args();a.media.mkdir(parents=True,exist_ok=True)
    reports=[];captures={}
    for mode in MODES:
        frame=a.out/f"glacier-{mode}.png"
        report=json.loads(frame.with_suffix(".json").read_text())
        if report["arena"]!="glacier" or report["mode"]!=mode or report["renderer"]=="Null" or report["screenshot"]=="MISSING":raise ValueError(mode)
        with Image.open(frame) as im:
            if im.size!=(1280,720):raise ValueError(frame)
            im.convert("RGB").save(a.media/f"glacier-alpine-{mode}.webp",quality=89,method=6)
        report["screenshot"]=f"glacier-alpine-{mode}.webp";captures[mode]=frame;reports.append(report)
    with Image.open(ROOT/"docs/reference/six-arena-mood-sheet.png") as im:concept=im.crop((561,52,1108,468))
    grid([[("Concept aprovado · Geleira",concept),("Unity · antes",a.baseline),("Unity · mesma câmera",captures["reference"])],
          [("Unity · relevo alpino",captures["glacier-alpine"]),("Unity · lajes e neve",captures["glacier-snow"]),("Unity · altar em três níveis",captures["glacier-dais"])]],
         a.media/"glacier-alpine-comparison.webp")
    grid([[("Unity · ponte existente",captures["glacier-bridge"]),("Unity · fendas e gelo",captures["glacier-edge"])],
          [("Unity · arena completa",captures["overview"]),("Unity · ruptura real",captures["glacier-break"])]],a.media/"glacier-alpine-physics.webp",640,360)
    grid([[("Blender · relevo SRTM e neve",a.assets/"massif-final.png"),("Blender · parede glacial",a.assets/"serac-preview.png")]],a.media/"glacier-alpine-assets.webp",540,540)
    baseline=json.loads(a.baseline.with_suffix(".json").read_text())
    if baseline["arena"]!="glacier" or baseline["mode"]!="reference" or baseline["renderer"]=="Null":raise ValueError("Invalid baseline")
    baseline["screenshot"]="Baseline before alpine pass"
    (a.media/"glacier-alpine-report.json").write_text(json.dumps({"native":True,"baseline":baseline,"review_modes":reports},indent=2,ensure_ascii=False)+"\n")
    print("GLACIER ALPINE REVIEW PASS:",", ".join(MODES))
if __name__=="__main__":main()
