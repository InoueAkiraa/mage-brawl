#!/usr/bin/env python3
"""Coverage classification mirrors ArenaFactory hero-first art keys."""
from __future__ import annotations
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT))

from structure_coverage_report import classify, uses_biome_or_citadel_hero, build_report


def test_citadel_prefer_factory_kinds_use_factory_ashlar():
    assert uses_biome_or_citadel_hero("island", "column")
    assert uses_biome_or_citadel_hero("island", "tower")
    assert uses_biome_or_citadel_hero("island", "statue")
    col = classify("column", "island")
    assert col["fidelity"] == "factory_prefer_runtime", col
    assert col.get("prefer_factory") is True
    assert "hero" in col["art_key_hint"]
    tower = classify("tower", "island")
    assert tower["fidelity"] == "factory_prefer_runtime", tower
    assert "wizard_tower_99" in tower["art_key_hint"]


def test_generic_wall_uses_damage_kit():
    # walls on forest/sky/etc. are not Citadel heroes — damage kits apply.
    w = classify("wall", "forest")
    assert w["fidelity"] == "authored_damage_blocks", w


def test_forest_trees_preserve_hero():
    assert uses_biome_or_citadel_hero("forest", "tree")
    t = classify("tree", "forest")
    # PreferFactory hero stem tree_201 — ashlar Factory first; art key still hero_mesh.
    assert t["fidelity"] == "factory_prefer_runtime", t
    assert t.get("prefer_factory") is True
    assert "tree_201" in t["art_key_hint"]
    big = classify("bigtree", "forest")
    assert big["fidelity"] == "factory_prefer_runtime", big
    assert "bigtree_202" in big["art_key_hint"]
    statue = classify("statue", "island")
    assert statue["fidelity"] == "factory_prefer_runtime", statue
    assert "statue_303" in statue["art_key_hint"]
    ob = classify("obelisk", "traps")
    assert ob["fidelity"] == "factory_prefer_runtime", ob
    assert "obelisk_404" in ob["art_key_hint"]


def test_modular_prefer_factory_cover():
    house = classify("house", "traps")
    assert house["fidelity"] == "factory_prefer_runtime", house
    bridge = classify("bridge", "traps")
    assert bridge["fidelity"] == "factory_prefer_runtime", bridge
    curtain = classify("curtain", "traps")
    assert curtain["fidelity"] == "factory_prefer_runtime", curtain


def test_all_eligible_localized():
    report = build_report()
    assert report["summary"]["localized_plan_or_ashlar_ratio"] == 1.0
    assert report["summary"]["fidelity"]["runtime_mesh_chunker_fallback"] == 0
    assert report["summary"]["fidelity"].get("factory_prefer_runtime", 0) > 0


def main():
    test_citadel_prefer_factory_kinds_use_factory_ashlar()
    test_generic_wall_uses_damage_kit()
    test_forest_trees_preserve_hero()
    test_modular_prefer_factory_cover()
    test_all_eligible_localized()
    print("structure_fidelity_ok")


if __name__ == "__main__":
    main()
