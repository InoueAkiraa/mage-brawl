#!/usr/bin/env python3
"""Headless coverage of arena structures vs StructureDestructionPolicy defaults.

Reads data/arenas/*.json (authoritative StructureSpec source) and emits
docs/unity/destruction_structure_coverage.json without requiring Unity license.

Policy mirror (StructureDestructionPolicy defaults):
- skip @fixed
- bind trees/crystals/temporary by default
- eligible := not fixed

Runtime binding (`StructureDestructibleBootstrap`) is expected for every eligible
structure when arenas load (TrainingSession already calls TryBind). This report
proves eligibility inventory + expected bind coverage from data, not PhysX.
"""
from __future__ import annotations

import argparse
import json
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ARENAS = ROOT / "data" / "arenas"
OUT = ROOT / "docs" / "unity" / "destruction_structure_coverage.json"


def should_bind(st: dict, *, bind_trees=True, bind_crystals=True, exclude_kinds=None) -> bool:
    if st.get("fixed"):
        return False
    kind = (st.get("kind") or "").strip()
    exclude = {k.lower() for k in (exclude_kinds or [])}
    if kind.lower() in exclude:
        return False
    if not bind_trees and kind in ("tree", "bigtree"):
        return False
    if not bind_crystals and kind == "crystal":
        return False
    return True


def scan_arena(path: Path) -> dict:
    data = json.loads(path.read_text())
    structures = data.get("structures") or []
    eligible = []
    skipped = []
    for st in structures:
        entry = {
            "id": st.get("id"),
            "kind": st.get("kind"),
            "fixed": bool(st.get("fixed")),
            "hp": st.get("hp"),
        }
        if should_bind(st):
            entry["expected_bind"] = True
            entry["bind_path"] = "StructureDestructibleBootstrap.TryBind / RuntimeMeshChunker|Block_*"
            eligible.append(entry)
        else:
            entry["expected_bind"] = False
            entry["reason"] = "fixed" if st.get("fixed") else "policy_exclude"
            skipped.append(entry)
    return {
        "arena": data.get("id") or path.stem,
        "name": data.get("name"),
        "total": len(structures),
        "eligible": len(eligible),
        "skipped_fixed_or_excluded": len(skipped),
        "eligible_structures": eligible,
        "skipped_structures": skipped,
        "expected_bound_ratio": (len(eligible) / len(structures)) if structures else 1.0,
    }


def build_report() -> dict:
    arenas = []
    for path in sorted(ARENAS.glob("*.json")):
        if path.name == "traps.json":
            continue
        arenas.append(scan_arena(path))
    total = sum(a["total"] for a in arenas)
    eligible = sum(a["eligible"] for a in arenas)
    skipped = sum(a["skipped_fixed_or_excluded"] for a in arenas)
    return {
        "schema": "destruction.structure_coverage.v1",
        "generated_at_utc": datetime.now(timezone.utc).isoformat(),
        "source": "data/arenas/*.json",
        "policy": {
            "bind_temporary": True,
            "bind_trees": True,
            "bind_crystals": True,
            "exclude_kinds": [],
            "skip_fixed": True,
            "notes": "Mirrors StructureDestructionPolicy defaults; runtime bind verified in Unity when licensed.",
        },
        "summary": {
            "arenas": len(arenas),
            "total_structures": total,
            "eligible": eligible,
            "skipped": skipped,
            "all_eligible_expected_destructible": True,
            "runtime_physx_verified": False,
        },
        "arenas": arenas,
    }


def main(argv=None) -> int:
    p = argparse.ArgumentParser()
    p.add_argument("--out", type=Path, default=OUT)
    args = p.parse_args(argv)
    report = build_report()
    args.out.parent.mkdir(parents=True, exist_ok=True)
    args.out.write_text(json.dumps(report, indent=2) + "\n")
    print(
        json.dumps(
            {
                "ok": True,
                "out": str(args.out),
                "arenas": report["summary"]["arenas"],
                "eligible": report["summary"]["eligible"],
                "total": report["summary"]["total_structures"],
            }
        )
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
