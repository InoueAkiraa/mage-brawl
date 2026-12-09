#!/usr/bin/env python3
"""Blender: export only damage_astral_buttress + damage_glacier_buttress FBX."""
from __future__ import annotations

import json
import sys
from pathlib import Path

ARGS = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
OUT = Path(ARGS[0]) if ARGS else Path("unity/Assets/BrawlArcano/Art/Generated/DamageKits")
REPORT = Path(ARGS[1]) if len(ARGS) > 1 else Path("docs/unity/destruction_buttress_damage_kits.json")

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/unity_pipeline"))
sys.path.insert(0, str(ROOT / "tools/art_pipeline"))
sys.path.insert(0, str(ROOT / "tools/asset_factory"))

from staged_blocks import export_staged  # noqa: E402
from export_arena_damage_kits import kit_buttress  # noqa: E402


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    rows = []
    kits = {
        "astral_buttress": kit_buttress(seed=701, height=7.05, ice=False),
        "glacier_buttress": kit_buttress(seed=702, height=6.4, ice=True),
    }
    for kind, staged in kits.items():
        dest = OUT / f"damage_{kind}.fbx"
        row = export_staged(staged, dest, budget=12000)
        row["kind"] = kind
        rows.append(row)
        print("DAMAGE_KIT", kind, row.get("blocks"), dest, flush=True)
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text(json.dumps(rows, indent=2) + "\n")
    print("WROTE", REPORT, len(rows), flush=True)


if __name__ == "__main__":
    main()
