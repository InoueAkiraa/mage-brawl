#!/usr/bin/env python3
"""Compare actual native captures and build reports, never estimate missing counters."""
import argparse
import json
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageStat

ROOT = Path(__file__).resolve().parents[2]
MAPS = ("island", "forest", "sky", "traps")
PROFILES = ("baseline", "high", "medium", "potato")
LABELS = {"baseline": "ANTES · ALTO", "high": "DEPOIS · ALTO",
          "medium": "DEPOIS · MÉDIO", "potato": "DEPOIS · BATATA"}
TITLES = {"island": "CIDADELA ASTRAL", "forest": "FLORESTA",
          "sky": "RUÍNAS CELESTES", "traps": "SANTUÁRIO"}


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


def comparable(rows):
    keys = ("arena", "mode", "renderer", "device", "width", "height", "frames")
    for row in rows[1:]:
        for key in keys:
            if row[key] != rows[0][key]:
                raise ValueError(f"Incomparable {key}: {row[key]} vs {rows[0][key]}")
    for row, tier in zip(rows, PROFILES):
        if row.get("performance", {}).get("quality") != tier:
            raise ValueError("Wrong or missing measured quality: " + tier)


def make_gallery(work, path):
    tilew, tileh, gutter, cap = 480, 270, 8, 29
    image = Image.new("RGB", (tilew * 4 + gutter * 5, (tileh + cap) * len(MAPS) + gutter * (len(MAPS) + 1)), "#13141c")
    draw = ImageDraw.Draw(image)
    for i, arena in enumerate(MAPS):
        for j, tier in enumerate(PROFILES):
            x, y = gutter + j * (tilew + gutter), gutter + i * (tileh + cap + gutter)
            with Image.open(work / tier / f"{arena}-reference.png") as source:
                image.paste(source.convert("RGB").resize((tilew, tileh), Image.Resampling.LANCZOS), (x, y))
            draw.text((x + 8, y + tileh + 7), TITLES[arena] + "  |  " + LABELS[tier], fill="#eed9ae")
    path.parent.mkdir(parents=True, exist_ok=True)
    image.save(path, "WEBP", quality=88, method=6)


def image_delta(before, after):
    with Image.open(before) as a, Image.open(after) as b:
        a, b = a.convert("RGB"), b.convert("RGB")
        if a.size != b.size:
            raise ValueError("Capture sizes differ")
        diff = ImageChops.difference(a, b)
        # Different particle/time state also changes pixels. This is not an
        # equivalence proof, and must not be interpreted as one.
        max_channel = ImageChops.lighter(ImageChops.lighter(diff.getchannel("R"), diff.getchannel("G")), diff.getchannel("B"))
        histogram = max_channel.histogram()
        total = a.width * a.height
        return {"meanAbsoluteChannelDelta0to255": round(sum(ImageStat.Stat(diff).mean) / 3, 3),
                "pixelsAllChannelsWithin8Percent": round(100 * sum(histogram[:9]) / total, 3)}


def build_summary(path):
    build = read(path)
    files = build["files"]
    roles = {}
    for row in files:
        role = row["role"]
        roles[role] = roles.get(role, 0) + row["size"]
    return {"bytes": build["bytes"], "compression": build["compression"],
            "reportedBuildSeconds": build["seconds"], "bytesByRole": roles,
            "reportedFiles": len(files)}


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--work", type=Path, default=ROOT / "art-review/performance-pass")
    p.add_argument("--out", type=Path, default=ROOT / "docs/unity")
    args = p.parse_args()
    work, dest = args.work, args.out
    dest.mkdir(parents=True, exist_ok=True)
    old, new = (read(work / f"{v}-inspection.json") for v in ("baseline", "optimized"))
    by_arena = {}
    for row in old["byArena"]:
        other = next(r for r in new["byArena"] if r["id"] == row["id"])
        if row["terrainFingerprint"] != other["terrainFingerprint"]:
            raise ValueError("Physical terrain changed: " + row["id"])
        if any(row[key] != other[key] for key in ("structures", "terrainSectors", "triangles", "visualSlabs")):
            raise ValueError("Authoritative counts or triangle topology changed: " + row["id"])
        by_arena[row["id"]] = {"before": row, "after": other, "samePhysicalFingerprint": True}
    measurements = {}
    for arena in MAPS:
        rows = [read(work / tier / f"{arena}-reference.json") for tier in PROFILES]
        comparable(rows)
        for row in rows:
            row["screenshot"] = Path(row["screenshot"]).name
        measurements[arena] = dict(zip(PROFILES, rows))
        measurements[arena]["highImageDelta"] = image_delta(
            work / "baseline" / f"{arena}-reference.png", work / "high" / f"{arena}-reference.png")
    before, after = (build_summary(work / f"{v}-build.json") for v in ("baseline", "optimized"))
    report = {"schema": 1, "method": "Native Unity player, one fresh process per camera/profile, 30 sampled frames; same resolution, renderer and device. Software GL results are not physical GPU benchmarks.",
              "build": {"before": before, "after": after, "reductionPercent": round(100 * (1 - after["bytes"] / before["bytes"]), 3)},
              "geometry": by_arena, "native": measurements}
    (dest / "performance-report.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    make_gallery(work, dest / "media/performance-profiles.webp")
    print("Performance report:", before["bytes"], "→", after["bytes"], "bytes", report["build"]["reductionPercent"], "%")
    for arena in MAPS:
        print(arena, "frame ms:", " / ".join(f"{measurements[arena][tier]['medianMs']:.1f}" for tier in PROFILES))


if __name__ == "__main__":
    main()
