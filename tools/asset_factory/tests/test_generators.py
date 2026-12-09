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
    assert len(p["chunks"]) >= 55  # denser wedge ashlar drums (v3)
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
    assert len(b["chunks"]) >= 24  # twin segmented beam v2
    assert len(f["chunks"]) >= 64  # denser floor ashlar v2
    assert len(r["chunks"]) >= 80  # denser roof tiles + ridge beam v2
    assert any(c.get("structural") for c in r["chunks"])


def test_door_stairs_foundation_dense():
    from generators.door import plan_door
    from generators.stairs import plan_stairs
    from generators.foundation import plan_foundation
    from generators.window import plan_window

    d = plan_door(seed=5)
    s = plan_stairs(seed=14)
    fnd = plan_foundation(seed=2)
    w = plan_window(seed=8)
    assert len(d["chunks"]) >= 30 and d["bonds"] and d["anchors"]
    assert len(s["chunks"]) >= 36 and s["anchors"]
    assert len(fnd["chunks"]) >= 48 and all(c.get("anchored") for c in fnd["chunks"])
    assert len(w["chunks"]) >= 40  # glass_panel v2 panes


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
