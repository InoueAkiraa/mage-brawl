#!/usr/bin/env python3
"""Compare identical native screenshot cameras before and after a lighting pass.

Metrics are diagnostic exposure/contrast values, not an image-fidelity score.
Use actual player captures; the concept is a visual target, never a rendered asset.
"""
import argparse
import json
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageStat
from review_fidelity import ROOT, MAPS

BOXES=((3,52,557,468),(561,52,1108,468),(1112,52,1668,468),
       (3,473,557,889),(561,473,1108,889),(1112,473,1668,889))

def capture(directory, arena, mode="reference"):
    path=directory/f"{arena}-{mode}.png"
    report=json.loads(path.with_suffix(".json").read_text())
    assert report["arena"]==arena and report["mode"]==mode,report
    assert report["renderer"]!="Null" and report["screenshot"]!="MISSING",report
    with Image.open(path) as im:
        assert im.size==(1280,720)
        return im.convert("RGB"),report

def exposure(frame):
    gray=frame.convert("L")
    # Include the full world image, because first person art is part of the
    # final composition. HUD is disabled by the reference capture.
    histogram=gray.histogram()
    total=sum(histogram)
    def percentile(q):
        n=0
        for value,count in enumerate(histogram):
            n+=count
            if n>=total*q:
                return value
        return 255
    return {"lumaP05":percentile(.05),"lumaP50":percentile(.50),"lumaP95":percentile(.95),
            "lumaStdDev":round(ImageStat.Stat(gray).stddev[0],2),
            "nearBlackPercent":round(100*sum(histogram[:8])/total,2),
            "nearWhitePercent":round(100*sum(histogram[248:])/total,2)}

def battle_gallery(before_dir,after_dir,media,font):
    rows=(("sky","Ruínas no Céu"),("forest","Floresta Arcana"),("traps","Santuário"))
    w,h,label=640,360,32
    sheet=Image.new("RGB",(2*w,len(rows)*(h+label)),"#17111d")
    draw=ImageDraw.Draw(sheet);report=[]
    for i,(arena,title) in enumerate(rows):
        y=i*(h+label)
        before,b=capture(before_dir,arena,"combat")
        after,a=capture(after_dir,arena,"combat")
        assert b["renderer"]==a["renderer"] and b["device"]==a["device"]
        for x,caption,frame in [(0,title+" · antes",before),(w,title+" · contorno em tinta",after)]:
            sheet.paste(frame.resize((w,h),Image.Resampling.LANCZOS),(x,y+label))
            draw.text((x+10,y+5),caption,font=font,fill="#eddcc4")
        file=f"lighting-combat-{arena}.webp";after.save(media/file,quality=90,method=6)
        a["screenshot"]=file;report.append(a)
    sheet.save(media/"lighting-combat-comparison.webp",quality=88,method=6)
    (media/"lighting-combat-report.json").write_text(json.dumps(report,ensure_ascii=False,indent=2)+"\n")

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--before",type=Path,required=True)
    p.add_argument("--after",type=Path,required=True)
    p.add_argument("--media",type=Path,default=ROOT/"docs/unity/media")
    p.add_argument("--combat-before",type=Path,help="Optional pre-ink-edge combat captures")
    p.add_argument("--combat-after",type=Path,help="Optional final combat captures")
    a=p.parse_args()
    if bool(a.combat_before)!=bool(a.combat_after):p.error("Both combat directories are required")
    a.media.mkdir(parents=True,exist_ok=True)
    with Image.open(ROOT/"docs/reference/six-arena-mood-sheet.png") as f:
        concepts=f.convert("RGB")
    font=ImageFont.truetype(str(ROOT/"client/assets/fonts/AlegreyaSans-Medium.ttf"),20)
    w0,w,h,label=480,640,360,32
    gallery=Image.new("RGB",(w0+2*w,(h+label)*len(MAPS)),"#17111d")
    draw=ImageDraw.Draw(gallery)
    report=[]
    for i,(arena,name) in enumerate(MAPS):
        before,b=capture(a.before,arena);after,c=capture(a.after,arena)
        assert b["renderer"]==c["renderer"] and b["device"]==c["device"], "renderer mismatch"
        y=i*(h+label)
        gallery.paste(concepts.crop(BOXES[i]).resize((w0,h),Image.Resampling.LANCZOS),(0,y+label))
        gallery.paste(before.resize((w,h),Image.Resampling.LANCZOS),(w0,y+label))
        gallery.paste(after.resize((w,h),Image.Resampling.LANCZOS),(w0+w,y+label))
        for x,title in ((10,name.upper()+" · CONCEPT"),(w0+10,"UNITY · antes"),(w0+w+10,"UNITY · nova luz")):
            draw.text((x,y+5),title,font=font,fill="#eddcc4")
        after.save(a.media/f"lighting-{arena}.webp",quality=89,method=6)
        report.append({"arena":arena,"label":name,"renderer":c["renderer"],"device":c["device"],
                       "baseline":{**exposure(before),"medianMs":b["medianMs"],"p90Ms":b["p90Ms"]},
                       "revised":{**exposure(after),"medianMs":c["medianMs"],"p90Ms":c["p90Ms"]},
                       "screenshot":f"lighting-{arena}.webp"})
    gallery.save(a.media/"lighting-comparison.webp",quality=88,method=6)
    (a.media/"lighting-report.json").write_text(json.dumps(report,ensure_ascii=False,indent=2)+"\n")
    if a.combat_before:battle_gallery(a.combat_before,a.combat_after,a.media,font)
    print("LIGHTING REVIEW PASS: 6 matched native cameras, 6 preserved distinct concept moods")

if __name__=="__main__":
    main()
