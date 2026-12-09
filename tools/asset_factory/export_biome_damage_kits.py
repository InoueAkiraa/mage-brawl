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
from export_arena_damage_kits import (  # noqa: E402
    kit_column,
    kit_reliquary,
    kit_shrine,
    kit_wall,
    stage_for,
)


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


def kit_sky_winch(*, seed: int = 821) -> StagedMasonry:
    """Matches kit_layout.kit_sky_winch — pedestal + post + boom + spool."""
    import math

    rng = random.Random(seed)
    staged = StagedMasonry()
    height = 2.6
    staged.block("RuinBase", (0, 0, 0.1), (1.35, 1.35, 0.18), "StoneDark", 0.04)
    for sx, sy in ((-1, -1), (-1, 1), (1, -1), (1, 1)):
        staged.block("RuinBase", (sx * 0.48, sy * 0.48, 0.1), (0.28, 0.28, 0.16), "StoneDark", 0.035)
    wedges, courses = 6, 8
    radius = 0.42
    pitch = (height - 0.35) / courses
    for i in range(courses):
        z = 0.28 + pitch * (i + 0.5)
        stage = "DamageLower" if i < 2 else stage_for(z, height)
        if stage == "RuinBase":
            stage = "DamageLower"
        r = radius * (1.1 if i == 0 else 1.0) * (1.0 + rng.uniform(-0.02, 0.02))
        mat = "Sandstone" if i % 2 == 0 else "StoneLight"
        for wi in range(wedges):
            ang = (wi + 0.5) * (2.0 * math.pi / wedges)
            staged.block(
                stage,
                (r * 0.5 * math.cos(ang), r * 0.5 * math.sin(ang), z),
                (r * 0.95, r * 0.75, pitch - 0.03),
                mat,
                0.03,
            )
    for i, x in enumerate((-0.15, 0.25, 0.65, 1.05)):
        staged.block(
            "DamageMiddle" if i < 2 else "DamageTop",
            (x, 0.0, height - 0.15),
            (0.38, 0.18, 0.16),
            "StoneLight",
            0.025,
        )
    for i, z in enumerate((height - 0.35, height - 0.15, height + 0.05)):
        for wi in range(4):
            ang = wi * (math.pi * 0.5) + 0.2
            staged.block(
                "DamageTop",
                (1.15 + 0.18 * math.cos(ang), 0.18 * math.sin(ang), z),
                (0.16, 0.14, 0.12),
                "Sandstone",
                0.02,
            )
    return staged


def kit_sanctuary_brazier(*, seed: int = 831) -> StagedMasonry:
    """Matches kit_layout.kit_sanctuary_brazier — pedestal + bowl + grate."""
    import math

    rng = random.Random(seed)
    staged = StagedMasonry()
    staged.block("RuinBase", (0, 0, 0.1), (1.15, 1.15, 0.18), "StoneDark", 0.04)
    for wi in range(6):
        ang = (wi + 0.5) * (2.0 * math.pi / 6)
        staged.block(
            "RuinBase",
            (0.48 * math.cos(ang), 0.48 * math.sin(ang), 0.12),
            (0.26, 0.26, 0.14),
            "StoneDark",
            0.03,
        )
    for i in range(5):
        z = 0.3 + i * 0.22
        stage = "DamageLower" if i < 2 else "DamageMiddle"
        r = 0.38 - i * 0.02
        for wi in range(6):
            ang = (wi + 0.5) * (2.0 * math.pi / 6) + rng.uniform(-0.02, 0.02)
            staged.block(
                stage,
                (r * 0.45 * math.cos(ang), r * 0.45 * math.sin(ang), z),
                (r * 0.9, r * 0.7, 0.18),
                rng.choice(["Sandstone", "StoneLight"]),
                0.03,
            )
    bowl_z = 1.45
    for wi in range(8):
        ang = (wi + 0.5) * (2.0 * math.pi / 8)
        staged.block(
            "DamageTop",
            (0.55 * math.cos(ang), 0.55 * math.sin(ang), bowl_z),
            (0.22, 0.18, 0.14),
            "StoneLight",
            0.025,
        )
    for wi in range(6):
        ang = wi * (2.0 * math.pi / 6) + 0.15
        staged.block(
            "DamageTop",
            (0.22 * math.cos(ang), 0.22 * math.sin(ang), bowl_z - 0.08),
            (0.16, 0.14, 0.1),
            "Patina",
            0.02,
        )
    staged.block("DamageTop", (0, 0, bowl_z + 0.12), (0.35, 0.35, 0.12), "Patina", 0.02)
    return staged


KITS = {
    "glacier_portal": lambda: kit_portal(seed=811, ice=True),
    "volcano_portal": lambda: kit_portal(seed=812, width=9.5, height=12.0, depth=2.4),
    "sanctuary_portal": lambda: kit_portal(seed=813, width=10.0, height=12.5, depth=2.2),
    "sky_winch": kit_sky_winch,
    "sanctuary_brazier": kit_sanctuary_brazier,
    "shrine": kit_shrine,
    "reliquary": kit_reliquary,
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
