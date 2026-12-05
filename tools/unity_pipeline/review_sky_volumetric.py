#!/usr/bin/env python3
"""Compose verified native sky-volume A/B, physical mechanisms and Blender previews."""
import argparse,json
from pathlib import Path
from PIL import Image
import numpy as np
from review_glacier import grid,ROOT
MODES=("reference","sky-crossing","sky-clouds","sky-clouds-clear","sky-horizon",
       "sky-approach","sky-winch","sky-winch-break","sky-edge","sky-break")
def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--out",type=Path,default=ROOT/"art-review/sky-volumetric/final")
    p.add_argument("--before",type=Path,default=ROOT/"art-review/forest-organic/all-maps")
    p.add_argument("--assets",type=Path,default=ROOT/"art-review/sky-volumetric")
    p.add_argument("--ritual",type=Path)
    p.add_argument("--media",type=Path,default=ROOT/"docs/unity/media")
    a=p.parse_args();a.media.mkdir(parents=True,exist_ok=True);frames={};reports=[]
    for mode in MODES:
        f=a.out/f"sky-{mode}.png";r=json.loads(f.with_suffix(".json").read_text())
        assert r["arena"]=="sky" and r["mode"]==mode and r["renderer"]!="Null" and r["screenshot"]!="MISSING",r
        assert r["cloudVolume"]==(mode!="sky-clouds-clear"),r
        with Image.open(f) as im:
            assert im.size==(1280,720);im.convert("RGB").save(a.media/f"sky-volumetric-{mode}.webp",quality=90,method=6)
        frames[mode]=f;r["screenshot"]=f"sky-volumetric-{mode}.webp";reports.append(r)
    by={r["mode"]:r for r in reports}
    assert by["sky-winch"]["winchStage"]==0 and by["sky-winch-break"]["winchStage"]==1
    def rgb(path):
        with Image.open(path) as im:return np.asarray(im.convert("RGB"),dtype=np.int16)
    diff=float(np.mean(np.max(np.abs(rgb(frames["sky-clouds"])-rgb(frames["sky-clouds-clear"])),axis=2)>12))
    assert diff>.04,"The actual volume must change the native image"
    before=a.before/"sky-reference.png";baseline=json.loads(before.with_suffix(".json").read_text())
    assert baseline["arena"]=="sky" and baseline["renderer"]==by["reference"]["renderer"]
    with Image.open(ROOT/"docs/reference/six-arena-mood-sheet.png") as im:concept=im.crop((3,473,557,889))
    grid([
        [("Concept · ruínas no céu",concept),("Unity · antes, massas sólidas",before),("Unity · nova atmosfera",frames["reference"])],
        [("Unity · travessia real",frames["sky-crossing"]),("Unity · mar de nuvens",frames["sky-clouds"]),("Unity · profundidade das ilhas",frames["sky-horizon"])]
    ],a.media/"sky-volumetric-comparison.webp")
    grid([[("Diagnóstico · sem densidade",frames["sky-clouds-clear"]),("Volume real · mesma câmera",frames["sky-clouds"])]],a.media/"sky-volumetric-cloud-ab.webp",640,360)
    grid([[("Degraus da ilha exterior",frames["sky-approach"]),("Borda e nuvens",frames["sky-edge"])],
          [("Guincho íntegro e cabo",frames["sky-winch"]),("Guincho no estágio 1",frames["sky-winch-break"])],
          [("Travessia com plataformas",frames["sky-crossing"]),("Setor móvel destruído",frames["sky-break"])]],
          a.media/"sky-volumetric-physics.webp",640,360)
    models=(("Blender · guincho","hero_sky_winch"),("Blender · ilha e ruína","sky_scenic_island_3"),("Blender · hera pendente","sky_hanging_ivy_1"))
    if all((a.assets/(name+".png")).is_file() for _,name in models):
        grid([[(title,a.assets/(name+".png")) for title,name in models]],a.media/"sky-volumetric-assets.webp",400,400)
    if a.ritual:
        r=json.loads(a.ritual.read_text());assert r["arena"]=="sky" and r["restored"] and len(r["confirmed"])==3
        shots={Path(x).stem:Path(x) for x in r["screenshots"]}
        grid([[("Chuva do Fim",shots["rituals-meteorfall-weather"]),("Desvio Astral",shots["rituals-astral_shift-weather"]),("Era Glacial",shots["rituals-frost_age-weather"])]],
             a.media/"sky-volumetric-rituals.webp",480,270)
        r["screenshots"]=[Path(x).name for x in r["screenshots"]]
        (a.media/"sky-volumetric-ritual-report.json").write_text(json.dumps(r,indent=2)+"\n")
    (a.media/"sky-volumetric-report.json").write_text(json.dumps({"native":True,"volumePixelsChanged":round(diff*100,2),"baselineMedianMs":baseline["medianMs"],"winchStages":[0,1],"review_modes":reports},indent=2,ensure_ascii=False)+"\n")
    print("SKY VOLUMETRIC REVIEW PASS: 10 native views, A/B pixels changed",round(diff*100,2),"%")
if __name__=="__main__":main()
