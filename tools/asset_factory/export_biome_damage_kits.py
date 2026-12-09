#!/usr/bin/env python3
"""Blender: export DamageKits FBX for biome portals / winch / brazier + shrine/reliquary."""
from __future__ import annotations

import json
import random
import sys
from pathlib import Path

ARGS = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
OUT = Path(ARGS[0]) if ARGS else Path("unity/Assets/BrawlArcano/Art/Generated/DamageKits")
REPORT = Path(ARGS[1]) if len(ARGS) > 1 else Path("docs/unity/destruction_biome_damage_kits.json")

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/unity_pipeline"))
sys.path.insert(0, str(ROOT / "tools/art_pipeline"))
sys.path.insert(0, str(ROOT / "tools/asset_factory"))

from staged_blocks import StagedMasonry, export_staged  # noqa: E402
from export_arena_damage_kits import kit_column, kit_wall, stage_for  # noqa: E402


def kit_portal(*, seed: int, width: float = 5.4, height: float = 7.0, depth: float = 1.7, ice: bool = False) -> StagedMasonry:
    rng = random.Random(seed)
    staged = StagedMasonry()
    mats = ["Patina", "StoneLight"] if ice else ["Sandstone", "StoneLight", "StoneDark"]
    staged.block("RuinBase", (0, 0, 0.12), (width + 0.3, depth + 0.3, 0.24), mats[0], 0.05)
    # Coarser ashlar for tall portals (triangle budget).
    pitch = max(0.55, height / 8)
    rows = max(4, int(height / pitch))
    cols = max(5, int(width / 0.85))
    door_h = min(3.6, height * 0.45)
    for i in range(rows):
        z = pitch * (i + 0.5)
        stage = stage_for(z, height)
        for j in range(cols):
            x = -width / 2 + width * (j + 0.5) / cols
            # Door cavity
            if abs(x) < width * 0.18 and 0.35 < z < door_h:
                continue
            w = width / cols - 0.05
            staged.block(
                stage,
                (x, rng.uniform(-0.012, 0.012), z),
                (w, depth, pitch - 0.04),
                rng.choice(mats),
                0.025,
            )
    staged.block("DamageTop", (0, 0, height - 0.1), (width + 0.15, depth + 0.12, 0.3), mats[-1], 0.04)
    return staged


def kit_shrine_fbx(*, seed: int = 55) -> StagedMasonry:
    rng = random.Random(seed)
    staged = StagedMasonry()
    w, d, h = 2.8, 2.2, 2.4
    staged.block("RuinBase", (0, 0, 0.12), (w + 0.35, d + 0.35, 0.24), "StoneDark", 0.05)
    for side in (-1, 1):
        x = side * (w * 0.42)
        for i in range(4):
            z = 0.4 + i * 0.45
            deep = d * (0.55 if i in (1, 2) else 0.85)
            staged.block(stage_for(z, h), (x, rng.uniform(-0.02, 0.02), z), (0.38, deep, 0.4), rng.choice(["Sandstone", "StoneLight"]), 0.03)
    for i in range(4):
        z = 0.4 + i * 0.45
        staged.block(stage_for(z, h), (0, d * 0.38, z), (w * 0.85, 0.35, 0.4), "StoneLight", 0.03)
    for side in (-1, 1):
        staged.block("DamageLower", (side * w * 0.4, -d * 0.35, 0.7), (0.32, 0.32, 1.1), "Sandstone", 0.03)
        staged.block("DamageMiddle", (side * w * 0.4, -d * 0.35, 1.55), (0.28, 0.28, 0.7), "StoneLight", 0.03)
    staged.block("DamageTop", (0, 0, h - 0.15), (w + 0.2, d + 0.15, 0.32), "StoneLight", 0.04)
    staged.block("DamageTop", (0, -0.1, h + 0.15), (w * 0.55, d * 0.4, 0.28), "Bronze", 0.03)
    return staged


def kit_reliquary_fbx(*, seed: int = 56) -> StagedMasonry:
    rng = random.Random(seed)
    staged = StagedMasonry()
    w, d, h = 2.2, 1.8, 2.0
    staged.block("RuinBase", (0, 0, 0.1), (w + 0.25, d + 0.25, 0.22), "StoneDark", 0.05)
    for i in range(3):
        z = 0.35 + i * 0.42
        for x, y in ((-0.7, 0), (0.7, 0), (0, -0.55), (0, 0.55)):
            staged.block(
                stage_for(z, h),
                (x + rng.uniform(-0.01, 0.01), y + rng.uniform(-0.01, 0.01), z),
                (0.45, 0.4, 0.38),
                rng.choice(["Sandstone", "StoneLight"]),
                0.03,
            )
    staged.block("DamageTop", (0, 0, h - 0.12), (w * 0.95, d * 0.95, 0.28), "StoneLight", 0.04)
    staged.block("DamageTop", (0, 0, h + 0.12), (w * 0.55, d * 0.55, 0.2), "Bronze", 0.03)
    return staged


KITS = {
    "glacier_portal": lambda: kit_portal(seed=811, ice=True),
    "volcano_portal": lambda: kit_portal(seed=812, width=9.5, height=12.0, depth=2.4),
    "sanctuary_portal": lambda: kit_portal(seed=813, width=10.0, height=12.5, depth=2.2),
    "sky_winch": lambda: kit_column(seed=821, height=2.0, radius=0.55, drums=4),
    "sanctuary_brazier": lambda: kit_column(seed=831, height=1.4, radius=0.48, drums=3),
    "shrine": kit_shrine_fbx,
    "reliquary": kit_reliquary_fbx,
}


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    rows = []
    for kind, factory in KITS.items():
        staged = factory()
        dest = OUT / f"damage_{kind}.fbx"
        budget = 22000 if "portal" in kind else 12000
        row = export_staged(staged, dest, budget=budget)
        row["kind"] = kind
        rows.append(row)
        print("DAMAGE_KIT", kind, row.get("blocks"), dest, flush=True)
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text(json.dumps(rows, indent=2) + "\n")
    print("WROTE", REPORT, len(rows), flush=True)


if __name__ == "__main__":
    main()
