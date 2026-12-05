#!/usr/bin/env python3
"""Auditable Citadel production review: native captures, actual FBX stats and physics."""
import argparse
import json
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
ARENAS = ("island", "forest", "sky", "glacier", "volcano", "traps")
DETAILS = ("overview", "composition", "edge", "ground-detail", "citadel-crown", "citadel-district", "destruction")
PHYSICAL = ("structures", "terrainSectors", "stagedStructures", "visualSlabs", "stageVertices", "terrainFingerprint")


def read(path):
    return json.loads(path.read_text(encoding="utf8"))


def capture(work, folder, mode, arena="island"):
    path = work / folder / f"{arena}-{mode}.png"
    row = read(path.with_suffix(".json"))
    if row.get("arena") != arena or row.get("mode") != mode or row.get("renderer") == "Null" or row.get("screenshot") == "MISSING":
        raise ValueError("Invalid native capture: " + str(path))
    with Image.open(path) as im:
        if im.size != (1280, 720):
            raise ValueError(f"Unexpected capture resolution: {path}")
        im.verify()
    row["screenshot"] = path.relative_to(work).as_posix()
    return row, path


def gallery(path, rows, w=540, h=304):
    caption, pad = 28, 7
    cols = max(len(row) for row in rows)
    canvas = Image.new("RGB", (cols*(w+pad)+pad, len(rows)*(h+caption+pad)+pad), "#17121d")
    draw = ImageDraw.Draw(canvas)
    font = ImageFont.truetype(str(ROOT / "client/assets/fonts/AlegreyaSans-Medium.ttf"), 18)
    for i, row in enumerate(rows):
        for j, (title, src) in enumerate(row):
            x, y = pad+j*(w+pad), pad+i*(h+caption+pad)
            with Image.open(src) as im:
                image=im.convert("RGB")
                if image.width == image.height and w != h:
                    fitted=image.resize((h,h),Image.Resampling.LANCZOS)
                    canvas.paste(fitted,(x+(w-h)//2,y))
                else:
                    canvas.paste(image.resize((w,h),Image.Resampling.LANCZOS),(x,y))
            draw.text((x+7,y+h+5),title,font=font,fill="#efdbb4")
    path.parent.mkdir(parents=True,exist_ok=True)
    canvas.save(path,"WEBP",quality=89,method=6)


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--work",type=Path,default=ROOT/"art-review/art-next/citadel-release")
    p.add_argument("--baseline-inspection",type=Path,default=ROOT/"art-review/performance-pass-3/candidate-inspection.json")
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity")
    args=p.parse_args();work,out=args.work,args.out;media=out/"media"
    old=read(args.baseline_inspection);new=read(work/"inspection.json")
    geometry=[]
    for a in old["byArena"]:
        b=next(r for r in new["byArena"] if r["id"]==a["id"])
        if any(a[k]!=b[k] for k in PHYSICAL):
            raise ValueError("Physical or sector presentation topology changed: "+a["id"])
        geometry.append({"before":a,"after":b,"samePhysicalFingerprint":True})
    baseline={mode:capture(work,"baseline",mode) for mode in ("reference","overview","composition","edge")}
    high={arena:capture(work,"high","reference",arena) for arena in ARENAS}
    tiers={tier:(high["island"] if tier=="high" else capture(work,tier,"reference")) for tier in ("high","medium","potato")}
    details={mode:capture(work,"details",mode) for mode in DETAILS}
    before,after=baseline["reference"][0],high["island"][0]
    for key in ("renderer","device","width","height","frames","mode","arena"):
        if before[key]!=after[key]:raise ValueError("Reference profile differs: "+key)
    assets=read(work/"hero-observatory.json")+read(work/"citadel-monuments.json")
    build=read(work/"build.json")
    summary={"schema":1,"native":True,"build":{k:build[k] for k in ("bytes","compression","development","seconds")},
        "baselineReference":before,"baselineViews":[r[0] for r in baseline.values()],
        "nativeHigh":[r[0] for r in high.values()],"profiles":[r[0] for r in tiers.values()],
        "details":[r[0] for r in details.values()],"geometry":geometry,"assets":assets}
    out.mkdir(parents=True,exist_ok=True)
    (out/"citadel-districts-report.json").write_text(json.dumps(summary,indent=2,ensure_ascii=False)+"\n",encoding="utf8")
    gallery(media/"citadel-districts-comparison.webp",[
        [("Concept autoral",ROOT/"docs/reference/citadel-concept.png"),("Antes · referência",baseline["reference"][1]),("Agora · referência",high["island"][1])],
        [("Antes · arena inteira",baseline["overview"][1]),("Agora · arena inteira",details["overview"][1]),("Coroa no player",details["citadel-crown"][1])]])
    gallery(media/"citadel-districts-context.webp",[
        [("Antes · borda",baseline["edge"][1]),("Agora · borda e galerias",details["edge"][1])],
        [("Aqueduto e estratos reais",details["citadel-district"][1]),("Dano real de terreno / coroa",details["destruction"][1])]],w=640,h=360)
    gallery(media/"citadel-districts-profiles.webp",[[("Alto",tiers["high"][1]),("Médio",tiers["medium"][1]),("Batata",tiers["potato"][1])]])
    for mode in ("citadel-crown","citadel-district","overview","composition","edge","destruction"):
        with Image.open(details[mode][1]) as im:
            im.convert("RGB").save(media/f"citadel-districts-{mode}.webp","WEBP",quality=89,method=6)
    with Image.open(high["island"][1]) as im:
        im.convert("RGB").save(media/"citadel-districts-reference.webp","WEBP",quality=89,method=6)
    model_names=("hero_orrery","citadel_far_monument_2","citadel_far_monument_3")
    if all((work/"assets"/(n+".png")).is_file() for n in model_names):
        gallery(media/"citadel-districts-assets.webp",[[("Blender · "+label,work/"assets"/(name+".png")) for name,label in zip(model_names,("coroa","aqueduto","bastião"))]],w=400,h=400)
    print("CITADEL DISTRICTS PASS: 6 high references, 3 tiers, 7 details, 6 unchanged physical fingerprints")


if __name__=="__main__":
    main()
