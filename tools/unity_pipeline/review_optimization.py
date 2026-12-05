#!/usr/bin/env python3
"""Build an auditable third-pass A/B report from actual native player captures.

Run the cases in PERFORMANCE.md first. Never infer CPU/GPU counters unavailable
on the runtime backend. Each isolation case uses the same compiled player.
"""
import argparse
import json
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageStat

ROOT = Path(__file__).resolve().parents[2]
ARENAS = ("island", "forest", "traps", "sky")
NAMES = {"island": "CIDADELA", "forest": "FLORESTA", "traps": "SANTUÁRIO", "sky": "RUÍNAS CELESTES"}


def read(path):
    return json.loads(path.read_text(encoding="utf8"))


def capture(work, directory, arena, mode):
    row = read(work / directory / f"{arena}-{mode}.json")
    if row.get("arena") != arena or row.get("mode") != mode or not row.get("performance"):
        raise ValueError("Missing or invalid native profile")
    row["screenshot"] = str(Path(directory) / Path(row["screenshot"]).name)
    return row


def compare(before, after, *, stress=False):
    for key in ("arena", "mode", "renderer", "device", "width", "height"):
        if before[key] != after[key]:
            raise ValueError(f"Incomparable {key}: {before[key]} vs {after[key]}")
    if not stress and before["frames"] != after["frames"]:
        raise ValueError("Frame sample counts differ")
    a = {r["name"]: r for r in before["performance"]["counters"]}
    b = {r["name"]: r for r in after["performance"]["counters"]}
    common = {}
    for k in sorted(a.keys() & b.keys()):
        if a[k]["unit"] != b[k]["unit"]:
            raise ValueError("Counter unit changed: " + k)
        common[k] = {"before": a[k]["median"], "after": b[k]["median"], "unit": a[k]["unit"]}
    return {"before": before, "after": after, "commonMedianCounters": common}


def delta(work, a, b):
    with Image.open(work/a["screenshot"]) as x, Image.open(work/b["screenshot"]) as y:
        q = ImageChops.difference(x.convert("RGB"), y.convert("RGB"))
        m = ImageChops.lighter(ImageChops.lighter(q.getchannel("R"), q.getchannel("G")), q.getchannel("B"))
        return {"meanAbsoluteRGB0to255": round(sum(ImageStat.Stat(q).mean)/3, 4),
                "percentAllChannelsWithin8": round(100*sum(m.histogram()[:9])/(m.width*m.height), 4)}


def gallery(work, path, rows, *, w=620, h=349):
    cols = max(len(row) for row in rows)
    pad, caption = 9, 28
    result = Image.new("RGB", (cols*(w+pad)+pad, len(rows)*(h+caption+pad)+pad), "#140f1b")
    draw = ImageDraw.Draw(result)
    for i, row in enumerate(rows):
        for j, (title, source) in enumerate(row):
            x, y = pad+j*(w+pad), pad+i*(h+caption+pad)
            with Image.open(work/source["screenshot"]) as image:
                result.paste(image.convert("RGB").resize((w,h),Image.Resampling.LANCZOS),(x,y))
            draw.text((x+8,y+h+5),title,fill="#efdfbf")
    path.parent.mkdir(parents=True,exist_ok=True)
    result.save(path,"WEBP",quality=88,method=6)


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--work",type=Path,default=ROOT/"art-review/performance-pass-3")
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity")
    args=p.parse_args();work,out=args.work,args.out
    old,new=(read(work/f"{name}-inspection.json") for name in ("baseline","candidate"))
    geometry=[]
    for a in old["byArena"]:
        b=next(r for r in new["byArena"] if r["id"]==a["id"])
        # The existing visible geometry and exact collision fingerprints are
        # invariant. Invisible casting-only buffers are inventoried separately.
        if any(a[k]!=b[k] for k in a):
            raise ValueError("Existing visual/physics inspection changed: "+a["id"])
        geometry.append({"before":a,"after":b})
    build=lambda n:{k:v for k,v in read(work/f"{n}-build.json").items() if k in ("bytes","compression","seconds")}
    high=[];rows=[]
    for arena in ARENAS:
        for mode in ("reference","combat"):
            a,b=(capture(work,d,arena,mode) for d in ("baseline","optimized"))
            cmp=compare(a,b);high.append(cmp)
            if mode=="reference":
                cmp["imageDelta"]=delta(work,a,b)
                rows.append([(NAMES[arena]+" | ANTES",a),(NAMES[arena]+" | OTIMIZADO",b)])
    shadow=[]
    for arena in ("island","sky"):
        a,b=(capture(work,d,arena,"reference") for d in ("original-shadows","optimized"))
        cmp=compare(a,b);cmp["imageDelta"]=delta(work,a,b);shadow.append(cmp)
    cpu=compare(capture(work,"retain-cpu","island","reference"),capture(work,"optimized","island","reference"))
    a,b=(capture(work,d,"island","stress") for d in ("stress-linear","stress-indexed"))
    stress=compare(a,b,stress=True)
    for k,row in (("linear",a),("indexed",b)):
        q=row["performance"]
        stress[k+"PerTick"]={"floorQueries":q["floorQueries"]/row["stressTicks"],
                            "floorCandidateChecks":q["floorCandidateChecks"]/row["stressTicks"]}
    tiers=[];tierrows=[]
    for arena in ("island","sky"):
        row=[capture(work,d,arena,"reference") for d in ("optimized","medium","potato")]
        tiers.extend(row);tierrows.append([(NAMES[arena]+" | "+t,v) for t,v in zip(("ALTO","MÉDIO","BATATA"),row)])
    result={"schema":1,"build":{"before":build("baseline"),"after":build("candidate")},"geometry":geometry,
            "nativeHigh":high,"shadowIsolation":shadow,"cpuCopyIsolation":cpu,"stress":stress,"tiers":tiers,
            "destruction":capture(work,"destruction","island","destruction")}
    out.mkdir(parents=True,exist_ok=True)
    (out/"performance-third-pass-report.json").write_text(json.dumps(result,ensure_ascii=False,indent=2)+"\n",encoding="utf8")
    media=out/"media"
    gallery(work,media/"performance-third-high.webp",rows)
    gallery(work,media/"performance-third-tiers.webp",tierrows,w=480,h=270)
    gallery(work,media/"performance-third-stress.webp",[[("CONSULTA LINEAR",a),("ÍNDICE ESPACIAL",b)]])
    with Image.open(work/result["destruction"]["screenshot"]) as im:
        im.convert("RGB").save(media/"performance-third-destruction.webp","WEBP",quality=88,method=6)
    print("Report:",out/"performance-third-pass-report.json")
    for row in high:
        a,b=row["before"],row["after"];c=row["commonMedianCounters"]["Draw Calls Count"]
        print(a["arena"],a["mode"],f"{a['medianMs']:.1f} -> {b['medianMs']:.1f} ms; draws {c['before']:.0f} -> {c['after']:.0f}")
    print("Stress checks/tick:",stress["linearPerTick"],"->",stress["indexedPerTick"])


if __name__=="__main__":
    main()
