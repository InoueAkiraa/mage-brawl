#!/usr/bin/env python3
"""Create a six-map comparison based only on the approved mood sheet and
verified native player reference screenshots. No generated art substitutes."""
import argparse,json
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[2]
MAPS=(("island","Cidadela Astral"),("glacier","Geleira Partida"),("volcano","Templo Vulcânico"),
      ("sky","Ruínas no Céu"),("forest","Floresta Arcana"),("traps","Santuário das Armadilhas"))

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--captures",type=Path,required=True)
    p.add_argument("--citadel",type=Path,required=True)
    p.add_argument("--media",type=Path,default=ROOT/"docs/unity/media")
    a=p.parse_args();media=a.media.resolve();media.mkdir(parents=True,exist_ok=True)
    with Image.open(ROOT/"docs/reference/six-arena-mood-sheet.png") as im:
        concept=im.convert("RGB")
    # The six concept panels are arranged in two rows and three columns.
    boxes=[(3,52,557,468),(561,52,1108,468),(1112,52,1668,468),
           (3,473,557,889),(561,473,1108,889),(1112,473,1668,889)]
    w1,w2,h,label=520,693,390,27
    result=Image.new("RGB",(w1+w2,len(MAPS)*(h+label)),"#17111d")
    draw=ImageDraw.Draw(result);font=ImageFont.truetype(str(ROOT/"client/assets/fonts/AlegreyaSans-Medium.ttf"),20);rows=[]
    for i,(id,name) in enumerate(MAPS):
        pos=i*(h+label)
        frame=(a.citadel if id=="island" else a.captures)/f"{id}-reference.png"
        report=json.loads(frame.with_suffix(".json").read_text())
        if report["arena"]!=id or report["mode"]!="reference" or report["renderer"]=="Null" or report["screenshot"]=="MISSING":
            raise ValueError(f"Invalid screenshot {id}")
        result.paste(concept.crop(boxes[i]).resize((w1,h),Image.Resampling.LANCZOS),(0,pos+label))
        with Image.open(frame) as im:
            if im.size!=(1280,720):raise ValueError(f"Unexpected resolution {id}")
            result.paste(im.convert("RGB").resize((w2,h),Image.Resampling.LANCZOS),(w1,pos+label))
        draw.text((10,pos+4),name.upper()+" · CONCEPT",font=font,fill="#eddfc4")
        draw.text((w1+10,pos+4),"UNITY · revisão real (em evolução)",font=font,fill="#eddfc4")
        report["screenshot"]=frame.name;rows.append(report)
    result.save(media/"six-arena-current-comparison.webp",quality=88,method=6)
    (media/"six-arena-current-report.json").write_text(json.dumps(rows,indent=2,ensure_ascii=False)+"\n")
    print("FIDELITY GALLERY PASS: 6 native arena captures")
if __name__=="__main__":main()
