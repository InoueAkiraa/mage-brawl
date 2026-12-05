#!/usr/bin/env python3
"""Create real native Glacier evidence and compare the approved concept panel.
Input is the review_arenas.py PNG/JSON; Blender images only appear in the separate
asset gallery. Resizing, label and compression are the only image operations."""
import argparse,json
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageOps
ROOT=Path(__file__).resolve().parents[2]
MODES=("reference","glacier-bridge","glacier-edge","overview","glacier-break")
def grid(rows,path,w=512,h=288):
    canvas=Image.new("RGB",(max(len(row) for row in rows)*w,len(rows)*(h+27)),"#17111d")
    draw=ImageDraw.Draw(canvas);font=ImageFont.truetype(str(ROOT/"client/assets/fonts/AlegreyaSans-Medium.ttf"),19)
    for y,row in enumerate(rows):
        for x,(title,src) in enumerate(row):
            if isinstance(src,Image.Image):im=src.convert("RGB")
            else:
                with Image.open(src) as f:im=f.convert("RGB")
            im=ImageOps.contain(im,(w,h),Image.Resampling.LANCZOS)
            canvas.paste(im,(x*w+(w-im.width)//2,y*(h+27)+(h-im.height)//2))
            draw.text((x*w+8,y*(h+27)+h+4),title,font=font,fill="#e8d8bc")
    canvas.save(path,quality=89,method=6)
def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--out",type=Path,default=ROOT/"art-review/glacier-production/final")
    p.add_argument("--assets",type=Path,default=ROOT/"art-review/glacier-production")
    p.add_argument("--media",type=Path,default=ROOT/"docs/unity/media")
    a=p.parse_args();a.media.mkdir(parents=True,exist_ok=True)
    captures={};reports=[]
    for mode in MODES:
        frame=a.out/f"glacier-{mode}.png"
        report=json.loads(frame.with_suffix(".json").read_text())
        if report["arena"]!="glacier" or report["mode"]!=mode or report["renderer"]=="Null" or report["screenshot"]=="MISSING":raise ValueError(mode)
        with Image.open(frame) as im:
            if im.size!=(1280,720):raise ValueError(frame)
            im.convert("RGB").save(a.media/f"glacier-production-{mode}.webp",quality=90,method=6)
        report["screenshot"]=f"glacier-production-{mode}.webp";captures[mode]=frame;reports.append(report)
    with Image.open(ROOT/"docs/reference/six-arena-mood-sheet.png") as im:concept=im.crop((561,52,1108,468))
    grid([[("Concept aprovado · Geleira",concept),("Unity · antes desta passagem",a.media/"extreme-glacier-reference.webp"),("Unity · mesma câmera, nova arte",captures["reference"])],
          [("Unity · passagem física",captures["glacier-bridge"]),("Unity · fendas e gelo estratificado",captures["glacier-edge"]),("Unity · arena completa",captures["overview"])]],
         a.media/"glacier-production-comparison.webp")
    grid([[("Unity · fenda/hazards visíveis",captures["glacier-edge"]),("Unity · setor e arco destruídos",captures["glacier-break"])]],a.media/"glacier-production-physics.webp",640,360)
    names=[("Blender · santuário","hero_glacier_gateway"),("Blender · pilar","hero_glacier_pier"),("Blender · escarpa","glacier_ice_cliff_1"),("Blender · maciço de neve","glacier_massif_2")]
    if all((a.assets/(name+".png")).exists() for _,name in names):
        grid([[(title,a.assets/(name+".png")) for title,name in names[:2]],[(title,a.assets/(name+".png")) for title,name in names[2:]]],a.media/"glacier-production-assets.webp",400,400)
    (a.media/"glacier-production-report.json").write_text(json.dumps({"native":True,"review_modes":reports},indent=2,ensure_ascii=False)+"\n")
    print("GLACIER REVIEW PASS:",", ".join(MODES))
if __name__=="__main__":main()
