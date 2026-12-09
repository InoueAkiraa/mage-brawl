#!/usr/bin/env python3
"""Unit tests for bake-time hierarchy expansion."""
from __future__ import annotations

import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT))
from bake_hierarchy import expand  # noqa: E402

REPO = Path(__file__).resolve().parents[3]
MANIFEST = REPO / "unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42.manifest.json"


def test_expand_l3_to_l4():
    plan = json.loads(MANIFEST.read_text())
    out = expand(
        plan,
        roles={"structural_wall", "infill_wall"},
        max_chunks=8,
        seed=7,
        max_level=3,
    )
    parents = out["hierarchy_bake"]["expanded_parents"]
    assert len(parents) == 8
    kids = [c for c in out["chunks"] if c.get("parent") in parents]
    assert kids, "expected L4 children"
    assert all(int(c.get("level", 0)) == 4 for c in kids)
    shells = [c for c in out["chunks"] if c.get("id") in parents]
    assert all(c.get("expanded") and c.get("shell") for c in shells)


def test_expand_skips_non_roles():
    plan = {
        "chunks": [
            {
                "id": "a",
                "role": "ornament",
                "level": 2,
                "center": [0, 0, 0],
                "size": [1, 1, 1],
                "material": "stone",
            }
        ],
        "bonds": [],
    }
    out = expand(plan, roles={"structural_wall"}, max_chunks=4, seed=1, max_level=3)
    assert out["hierarchy_bake"]["expanded_parents"] == []
    assert len(out["chunks"]) == 1


if __name__ == "__main__":
    test_expand_l3_to_l4()
    test_expand_skips_non_roles()
    print("bake_hierarchy_tests_ok")
