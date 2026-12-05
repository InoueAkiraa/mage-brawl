#!/usr/bin/env python3
"""Diff two real native review runs; preserve measurements and unavailable data."""
import argparse
import json
from pathlib import Path
from PIL import Image, ImageDraw

TIERS = ("high", "medium", "potato")
LABEL = {"high": "ALTO", "medium": "MÉDIO", "potato": "BATATA"}


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


def profiles(root):
    results = {}
    for tier in TIERS:
        for src in sorted((root / tier).glob("*.json")):
            if src.name == "review-report.json":
                continue
            row = read(src)
            if row.get("performance", {}).get("quality") != tier:
                continue
            row["screenshot"] = Path(row["screenshot"]).name
            results[(row["arena"], row["mode"], tier)] = row
    return results


def compare(old, new):
    for key in ("arena", "mode", "renderer", "device", "width", "height", "frames"):
        if old[key] != new[key]:
            raise ValueError(f"Cannot compare different {key}: {old[key]} vs {new[key]}")
    common = {}
    a = {row["name"]: row for row in old["performance"]["counters"]}
    b = {row["name"]: row for row in new["performance"]["counters"]}
    for k in sorted(a.keys() & b.keys()):
        if a[k]["unit"] != b[k]["unit"]:
            raise ValueError(f"Counter changed unit: {k}")
        before, after = a[k]["median"], b[k]["median"]
        common[k] = {"before": before, "after": after, "unit": a[k]["unit"],
                     "percent": None if before == 0 else round(100 * (after / before - 1), 3)}
    return common


def build(root):
    path = root / "optimized-build.json"
    if not path.exists():
        return None
    row = read(path)
    return {k: row[k] for k in ("bytes", "compression", "seconds")}


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--before", type=Path, required=True)
    p.add_argument("--after", type=Path, required=True)
    p.add_argument("--out", type=Path, required=True)
    p.add_argument("--gallery", type=Path)
    a = p.parse_args()
    before, after = profiles(a.before), profiles(a.after)
    if not after:
        raise SystemExit("No valid profiled captures in " + str(a.after))
    cases = []
    for key, row in after.items():
        old = before.get(key)
        cases.append({"arena": key[0], "mode": key[1], "tier": key[2], "before": old,
                      "after": row, "commonCounters": compare(old, row) if old else None})
        print(*key, f"{row['medianMs']:.1f} ms",
              f"prior {old['medianMs']:.1f} ms" if old else "no matching prior capture")
    obj = {"schema": 1, "build": {"before": build(a.before), "after": build(a.after)}, "cases": cases}
    a.out.parent.mkdir(parents=True, exist_ok=True)
    a.out.write_text(json.dumps(obj, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    if a.gallery:
        places = sorted({key[:2] for key in after})
        w, h, caption, pad = 480, 270, 28, 7
        sheet = Image.new("RGB", (3*w+4*pad, len(places)*(h+caption+pad)+pad), "#15121a")
        draw = ImageDraw.Draw(sheet)
        for i, (arena, mode) in enumerate(places):
            for j, tier in enumerate(TIERS):
                key = (arena, mode, tier)
                if key not in after:
                    continue
                x, y = pad+j*(w+pad), pad+i*(h+caption+pad)
                with Image.open(a.after/tier/after[key]["screenshot"]) as image:
                    sheet.paste(image.convert("RGB").resize((w,h), Image.Resampling.LANCZOS), (x,y))
                draw.text((x+8,y+h+5), f"{arena.upper()} | {LABEL[tier]}", fill="#efdcae")
        a.gallery.parent.mkdir(parents=True, exist_ok=True)
        sheet.save(a.gallery,"WEBP",quality=88,method=6)


if __name__ == "__main__":
    main()
