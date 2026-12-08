#!/usr/bin/env python3
"""Export factory plans as Unity Resources JSON for RuntimeMeshChunker.

These plans give aspect-correct ashlar/drum layouts at bind time without needing
ArtCatalog rebuild or a licensed Editor. Companion Blender damage_* FBX kits
(export_arena_damage_kits.py) upgrade visuals after ProjectBuilder.

Writes:
  unity/Assets/BrawlArcano/Resources/Destruction/Plans/<kind>.json
  + deterministic .meta (TextScriptImporter)
"""
from __future__ import annotations

import argparse
import hashlib
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Plans"
sys.path.insert(0, str(Path(__file__).resolve().parent))


def guid_for(rel_posix: str) -> str:
    return hashlib.sha256(("brawl-arcano:" + rel_posix).encode()).hexdigest()[:32]


META = """TextScriptImporter:
  externalObjects: {}
  userData: 
  assetBundleName: 
  assetBundleVariant: """

FOLDER_META = """folderAsset: yes
DefaultImporter:
  externalObjects: {}
  userData: 
  assetBundleName: 
  assetBundleVariant: """


def write_meta(path: Path, body: str) -> None:
    unity = ROOT / "unity"
    rel = path.relative_to(unity).as_posix()
    dest = Path(str(path) + ".meta")
    dest.write_text(
        "fileFormatVersion: 2\nguid: "
        + guid_for(rel)
        + "\n"
        + "\n".join(line.rstrip() for line in body.splitlines())
        + "\n",
        encoding="utf-8",
    )


def ensure_folders() -> None:
    # Resources/Destruction/Plans (+ parents under Assets/BrawlArcano)
    chain = [
        ROOT / "unity/Assets/BrawlArcano/Resources",
        ROOT / "unity/Assets/BrawlArcano/Resources/Destruction",
        OUT,
    ]
    for folder in chain:
        folder.mkdir(parents=True, exist_ok=True)
        write_meta(folder, FOLDER_META)


def slim(plan: dict, *, kind: str, max_chunks: int = 48) -> dict:
    """Unity JsonUtility-friendly payload (arrays, not Lists of complex nests beyond chunks)."""
    chunks = plan.get("chunks") or []
    # Prefer structural chunks; drop decorative shells if over budget.
    structural = [c for c in chunks if c.get("structural", True) and not c.get("shell")]
    if len(structural) > max_chunks:
        # Keep foundations + evenly sample the rest.
        foundations = [c for c in structural if c.get("role") == "foundation" or c.get("anchored")]
        rest = [c for c in structural if c not in foundations]
        step = max(1, len(rest) // max(1, max_chunks - len(foundations)))
        structural = foundations + rest[::step]
        structural = structural[:max_chunks]
    out_chunks = []
    for c in structural:
        out_chunks.append(
            {
                "id": c.get("id") or c.get("name"),
                "name": c.get("name") or "Block_Damage",
                "role": c.get("role") or "block",
                "material": c.get("material") or "CitadelAshlar",
                "structural": bool(c.get("structural", True)),
                "anchored": bool(c.get("anchored", False)),
                "strength": float(c.get("strength", 1.0)),
                "center": [float(x) for x in c["center"]],
                "size": [float(x) for x in c["size"]],
            }
        )
    return {
        "schema": "destruction.runtime_plan.v1",
        "kind": kind,
        "generator": plan.get("generator"),
        "seed": (plan.get("params") or {}).get("seed"),
        "chunks": out_chunks,
        "anchors": [c["id"] for c in out_chunks if c.get("anchored")],
    }


def build_plan(kind: str) -> dict:
    from generators.pillar import plan_pillar
    from generators.stone_wall import plan_wall
    from generators.ruins import plan_ruins
    from generators.gate import plan_gate
    from generators.wizard_tower import plan_tower
    from generators.foundation import plan_foundation
    from generators.glass_panel import plan_panel
    from generators.curtain_wall import plan_wall as plan_curtain
    from generators.medieval_house import plan_house

    if kind in ("column", "basalt"):
        return plan_pillar(seed=1100 + hash(kind) % 97, height=4.0, radius=0.42, drums=8)
    if kind == "icepillar":
        return plan_pillar(seed=1201, height=3.6, radius=0.36, drums=7)
    if kind in ("wall", "parapet"):
        h = 2.2 if kind == "parapet" else 2.8
        return plan_wall(seed=42 if kind == "wall" else 77, width=4.0, height=h, thickness=0.55)
    if kind == "arcade":
        return plan_gate(seed=33)
    if kind == "ruin":
        return plan_ruins(seed=88)
    if kind in ("shrine", "reliquary"):
        return plan_house(seed=55 if kind == "shrine" else 56)
    if kind == "tower":
        return plan_tower(seed=99, floors=2)
    if kind == "boulder":
        return plan_foundation(seed=2)
    if kind == "crystal":
        return plan_panel(seed=3)
    if kind == "curtain":
        return plan_curtain(seed=77)
    if kind in ("tree", "bigtree"):
        # Tall wood drums — localized trunk holes without vaporizing the canopy volume.
        h = 6.5 if kind == "bigtree" else 4.2
        r = 0.55 if kind == "bigtree" else 0.32
        return plan_pillar(seed=201 if kind == "tree" else 202, height=h, radius=r, drums=9 if kind == "bigtree" else 7)
    if kind == "statue":
        return plan_pillar(seed=303, height=3.2, radius=0.45, drums=6)
    raise KeyError(kind)


# Arena StructureSpec.kind values that should use factory plans.
KINDS = (
    "column",
    "basalt",
    "icepillar",
    "wall",
    "parapet",
    "arcade",
    "ruin",
    "shrine",
    "reliquary",
    "tower",
    "boulder",
    "crystal",
    "tree",
    "bigtree",
    "statue",
)


def main() -> int:
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--kinds", nargs="*", default=list(KINDS))
    a = p.parse_args()
    ensure_folders()
    written = []
    for kind in a.kinds:
        plan = build_plan(kind)
        payload = slim(plan, kind=kind)
        path = OUT / f"{kind}.json"
        path.write_text(json.dumps(payload, indent=2) + "\n", encoding="utf-8")
        write_meta(path, META)
        written.append({"kind": kind, "chunks": len(payload["chunks"]), "path": str(path.relative_to(ROOT))})
        print("PLAN", kind, len(payload["chunks"]))
    report = ROOT / "docs/unity/destruction_runtime_plans.json"
    report.write_text(json.dumps({"ok": True, "plans": written}, indent=2) + "\n")
    print(json.dumps({"ok": True, "count": len(written), "report": str(report)}))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
