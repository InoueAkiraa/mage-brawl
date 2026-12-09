#!/usr/bin/env python3
"""Blender: rebuild PreferFactory DamageKits FBX from KitLayouts (ashlar id parity).

PreferFactory kinds keep dense Factory-uplifted KitLayouts (e.g. column=71 from
pillar_11). Thin drum FBX would desync JSON bonds — this exporter rebuilds FBX
Block_* meshes from the same layout centers/sizes.
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

ARGS = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
ROOT = Path(__file__).resolve().parents[2]
OUT = Path(ARGS[0]) if ARGS else ROOT / "unity/Assets/BrawlArcano/Art/Generated/DamageKits"
LAYOUTS = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/KitLayouts"
REPORT = Path(ARGS[1]) if len(ARGS) > 1 else ROOT / "docs/unity/destruction_prefer_factory_damage_kits.json"

sys.path.insert(0, str(ROOT / "tools/unity_pipeline"))
sys.path.insert(0, str(ROOT / "tools/art_pipeline"))
from staged_blocks import StagedMasonry, export_staged  # noqa: E402

# PreferFactoryOverDamageKit kinds with KitLayouts (pillar aliases column; glass → crystal FBX).
KINDS = (
    "column",
    "basalt",
    "icepillar",
    "tower",
    "ruin",
    "bridge",
    "curtain",
    "house",
    "gate",
    "stairs",
    "window",
    "door",
    "foundation",
    "beam",
    "floor",
    "roof",
    "obelisk",
    "bigtree",
    "tree",
    "statue",
    "crystal",
    "astral_buttress",
    "glacier_buttress",
    "glacier_portal",
    "volcano_portal",
    "sanctuary_portal",
    "sky_winch",
    "sanctuary_brazier",
)

MAT_ALIAS = {
    "CitadelAshlar": "Sandstone",
    "CitadelRecess": "StoneDark",
    "GlacierAshlar": "Patina",
    "Wood": "Sandstone",
    "Glass": "Patina",
}


def layout_to_staged(kind: str) -> StagedMasonry | None:
    """Preserve exact Block_* names from KitLayout (incl. 000-based factory uplift)."""
    from models import Mesh

    path = LAYOUTS / f"{kind}.json"
    if not path.is_file():
        return None
    data = json.loads(path.read_text(encoding="utf-8"))
    chunks = data.get("chunks") or []
    if len(chunks) < 4:
        return None
    staged = StagedMasonry()
    for c in chunks:
        name = c.get("name") or c.get("id") or ""
        stage = "DamageMiddle"
        for s in ("RuinBase", "DamageLower", "DamageMiddle", "DamageTop"):
            if s in name:
                stage = s
                break
        center = c.get("center") or [0, 0, 0]
        size = c.get("size") or [0.4, 0.4, 0.4]
        mat_src = c.get("material") or "CitadelAshlar"
        mat = MAT_ALIAS.get(mat_src, "Sandstone")
        # Bypass auto Block_{stage}_{n} so FBX names match KitLayout/DamageKit JSON.
        if stage not in staged.parts:
            stage = "DamageMiddle"
        m = Mesh(name if name.startswith("Block_") else f"Block_{stage}_{len(staged.parts[stage])+1:03d}")
        staged.parts[stage].append(m)
        staged._counts[stage] = len(staged.parts[stage])
        m.block(tuple(center), tuple(size), mat, 0.03)
    return staged


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    rows = []
    for kind in KINDS:
        staged = layout_to_staged(kind)
        if staged is None:
            print("SKIP", kind, flush=True)
            continue
        dest = OUT / f"damage_{kind}.fbx"
        row = export_staged(staged, dest, budget=20000)
        row["kind"] = kind
        rows.append(row)
        print("DAMAGE_KIT_FROM_LAYOUT", kind, row.get("blocks"), dest, flush=True)
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text(json.dumps(rows, indent=2) + "\n", encoding="utf-8")
    print("WROTE", REPORT, len(rows), flush=True)


if __name__ == "__main__":
    main()
