#!/usr/bin/env python3
"""Expand selected L2 modules into L3 physical shards (bake-time hierarchy).

Does not replace the intact L0/L1 representation — writes a sibling manifest
`*.hier.manifest.json` agents can import for high-granularity regions.

Assets that already emit L3 ashlar blocks are expanded into L4 shards (parent
kept as inactive shell metadata). True L2 modules expand into L3 children.

Example:
  python3 tools/asset_factory/bake_hierarchy.py \\
    --manifest unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42.manifest.json \\
    --roles structural_wall,infill_wall --max-chunks 24
"""
from __future__ import annotations
import argparse
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from fracturing.cell_fracture import fracture_plan_chunk


def expand(plan: dict, *, roles: set[str], max_chunks: int, seed: int, max_level: int = 3) -> dict:
    out_chunks = []
    parents = []
    for ch in plan.get("chunks", []):
        role = ch.get("role", "")
        level = int(ch.get("level") or 3)
        if role in roles and level <= max_level and not ch.get("expanded") and len(parents) < max_chunks:
            child_level = min(4, level + 1)
            kids = fracture_plan_chunk(
                ch,
                seed=seed ^ (hash(ch.get("id", "")) & 0xFFFF),
                level=child_level,
            )
            parent = dict(ch)
            parent["expanded"] = True
            parent["shell"] = True  # visual/collision shell until children activate
            parents.append(parent["id"])
            out_chunks.append(parent)
            out_chunks.extend(kids)
        else:
            out_chunks.append(ch)

    # Bonds: keep original; add parent→child seating
    bonds = list(plan.get("bonds") or [])
    by_id = {c["id"]: c for c in out_chunks}
    for ch in out_chunks:
        parent = ch.get("parent")
        if parent and parent in by_id:
            bonds.append(
                {
                    "a": parent,
                    "b": ch["id"],
                    "kind": "hierarchy",
                    "strength": float(ch.get("strength", 0.6)),
                    "area": 0.05,
                }
            )

    result = dict(plan)
    result["chunks"] = out_chunks
    result["bonds"] = bonds
    result["hierarchy_bake"] = {
        "schema": "destruction.hierarchy.v1",
        "expanded_parents": parents,
        "roles": sorted(roles),
        "seed": seed,
    }
    result["generator"] = (plan.get("generator") or "asset") + "+hierarchy"
    return result


def main(argv=None):
    p = argparse.ArgumentParser()
    p.add_argument("--manifest", type=Path, required=True)
    p.add_argument("--out", type=Path, default=None)
    p.add_argument("--roles", default="structural_wall,infill_wall")
    p.add_argument("--max-chunks", type=int, default=16)
    p.add_argument("--max-level", type=int, default=3, help="Expand chunks at this hierarchy level or below")
    p.add_argument("--seed", type=int, default=0)
    args = p.parse_args(argv)
    plan = json.loads(args.manifest.read_text())
    roles = {r.strip() for r in args.roles.split(",") if r.strip()}
    expanded = expand(
        plan, roles=roles, max_chunks=args.max_chunks, seed=args.seed, max_level=args.max_level
    )
    out = args.out
    if out is None:
        out = args.manifest.with_name(args.manifest.stem.replace(".manifest", "") + ".hier.manifest.json")
        if str(args.manifest).endswith(".manifest.json"):
            out = Path(str(args.manifest).replace(".manifest.json", ".hier.manifest.json"))
    out.write_text(json.dumps(expanded, indent=2) + "\n")
    print(
        json.dumps(
            {
                "ok": True,
                "out": str(out),
                "chunks": len(expanded["chunks"]),
                "expanded_parents": len(expanded["hierarchy_bake"]["expanded_parents"]),
            }
        )
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
