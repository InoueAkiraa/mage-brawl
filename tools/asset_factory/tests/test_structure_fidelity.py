#!/usr/bin/env python3
"""Coverage classification mirrors ArenaFactory hero-first art keys."""
from __future__ import annotations
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT))

from structure_coverage_report import classify, uses_biome_or_citadel_hero, build_report


def test_citadel_heroes_use_kit_layouts_not_damage_kits():
    assert uses_biome_or_citadel_hero("island", "column")
    assert uses_biome_or_citadel_hero("island", "tower")
    assert uses_biome_or_citadel_hero("island", "statue")
    col = classify("column", "island")
    assert col["fidelity"] == "factory_kit_layout_runtime", col
    assert "hero" in col["art_key_hint"]


def test_generic_wall_uses_damage_kit():
    # walls on forest/sky/etc. are not Citadel heroes — damage kits apply.
    w = classify("wall", "forest")
    assert w["fidelity"] == "authored_damage_blocks", w


def test_forest_trees_preserve_hero():
    assert uses_biome_or_citadel_hero("forest", "tree")
    t = classify("tree", "forest")
    assert t["fidelity"] == "factory_kit_layout_runtime", t


def test_all_eligible_localized():
    report = build_report()
    assert report["summary"]["localized_plan_or_ashlar_ratio"] == 1.0
    assert report["summary"]["fidelity"]["runtime_mesh_chunker_fallback"] == 0


def main():
    test_citadel_heroes_use_kit_layouts_not_damage_kits()
    test_generic_wall_uses_damage_kit()
    test_forest_trees_preserve_hero()
    test_all_eligible_localized()
    print("structure_fidelity_ok")


if __name__ == "__main__":
    main()
