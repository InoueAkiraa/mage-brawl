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


KITS = {
    "glacier_portal": lambda: kit_portal(seed=811, ice=True),
    "volcano_portal": lambda: kit_portal(seed=812, width=9.5, height=12.0, depth=2.4),
    "sanctuary_portal": lambda: kit_portal(seed=813, width=10.0, height=12.5, depth=2.2),
    "sky_winch": lambda: kit_column(seed=821, height=2.4, radius=0.55, drums=7),
    "sanctuary_brazier": lambda: kit_column(seed=831, height=1.8, radius=0.5, drums=6),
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
