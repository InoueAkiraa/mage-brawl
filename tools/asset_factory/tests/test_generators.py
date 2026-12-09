#!/usr/bin/env python3
"""Factory unit tests (no Blender required)."""
from __future__ import annotations
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT))


def test_stone_repro():
    from generators.stone_wall import plan_wall

    a = plan_wall(seed=42)
    b = plan_wall(seed=42)
    c = plan_wall(seed=43)
    assert a["input_hash"] == b["input_hash"]
    assert a["chunks"] == b["chunks"]
    assert a["input_hash"] != c["input_hash"]
    assert all(ch["size"][1] >= 0.4 for ch in a["chunks"]), "wall must have real thickness"
    assert a["anchors"], "foundation anchors required"
    assert a["bonds"], "bonds required"


def test_wood_and_pillar():
    from generators.wood_wall import plan_wall as wood
    from generators.pillar import plan_pillar

    w = wood(seed=7)
    p = plan_pillar(seed=11)
    assert w["generator"] == "wood_wall"
    assert p["generator"] == "pillar"
    assert len(p["chunks"]) >= 28  # wedge ashlar drums (v2)
    assert len(p["bonds"]) >= len(p["chunks"]) - 1
    assert any(c.get("anchored") for c in p["chunks"])


def test_wizard_tower_interior():
    from generators.wizard_tower import plan_tower

    t = plan_tower(seed=99, floors=3)
    roles = {c["role"] for c in t["chunks"]}
    assert "foundation" in roles and "floor" in roles and "pillar" in roles
    assert t["params"]["interior_clear_m"] >= 2.0
    assert len(t["chunks"]) > 40


def test_bridge():
    from generators.bridge import plan_bridge

    b = plan_bridge(seed=21)
    assert b["anchors"]
    assert any(c["role"] == "floor" for c in b["chunks"])
    assert b["bonds"]


def test_ruins_and_gate():
    from generators.ruins import plan_ruins
    from generators.gate import plan_gate

    r = plan_ruins(seed=88)
    g = plan_gate(seed=33)
    assert r["generator"] == "ruins" and r["anchors"]
    assert any(c["role"] == "door" for c in g["chunks"])
    assert any(c["role"] == "beam_primary" for c in g["chunks"])
    assert g["bonds"]


def test_beam_roof_floor_generators_exist():
    """Studio convert stems beam/roof/floor stay registered for lab heroes."""
    from generators.beam import plan_beam
    from generators.roof import plan_roof
    from generators.floor import plan_floor

    b = plan_beam(seed=17)
    r = plan_roof(seed=19)
    f = plan_floor(seed=27)
    assert b.get("chunks") and r.get("chunks") and f.get("chunks")
    assert b.get("anchors") and f.get("anchors")


def main():
    test_stone_repro()
    test_wood_and_pillar()
    test_wizard_tower_interior()
    test_bridge()
    test_ruins_and_gate()
    test_beam_roof_floor_generators_exist()
    print("asset_factory_tests_ok")


if __name__ == "__main__":
    main()
