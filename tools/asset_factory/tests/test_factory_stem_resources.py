#!/usr/bin/env python3
"""FactoryStemFor kind→stem mappings must exist under Resources/Destruction/Factory."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
FACTORY = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Factory"

# Mirrors RuntimeMeshChunker.FactoryStemFor (common kinds).
STEMS = {
    "wall": "wall_stone_42",
    "curtain": "curtain_77",
    "tower": "wizard_tower_99",
    "column": "pillar_11",
    "bridge": "bridge_21",
    "house": "house_55",
    "glass": "glass_03",
    "ruin": "ruins_88",
    "gate": "gate_33",
    "door": "door_05",
    "window": "window_08",
    "stairs": "stairs_14",
    "foundation": "foundation_02",
    "tree": "tree_201",
    "bigtree": "bigtree_202",
    "statue": "statue_303",
    "obelisk": "obelisk_404",
    "crystal": "crystal_301",
    "astral_buttress": "astral_buttress_501",
    "glacier_buttress": "glacier_buttress_502",
    "glacier_portal": "glacier_portal_511",
    "volcano_portal": "volcano_portal_512",
    "sanctuary_portal": "sanctuary_portal_513",
    "sky_winch": "sky_winch_521",
    "sanctuary_brazier": "sanctuary_brazier_531",
}


class FactoryStemResourcesTests(unittest.TestCase):
    def test_all_mapped_stems_have_fbx_and_manifest(self):
        self.assertTrue(FACTORY.is_dir(), f"missing {FACTORY}")
        missing = []
        for kind, stem in STEMS.items():
            fbx = FACTORY / f"{stem}.fbx"
            man = FACTORY / f"{stem}.manifest.json"
            if not fbx.is_file() or not man.is_file():
                missing.append(f"{kind}->{stem}")
        self.assertEqual(missing, [], f"Resources Factory missing: {missing}")

    def test_factory_fbx_synced_prefer_factory_set(self):
        fbxs = sorted(FACTORY.glob("*.fbx"))
        self.assertGreaterEqual(len(fbxs), 29, f"expected ≥29 factory FBX, got {len(fbxs)}")


if __name__ == "__main__":
    unittest.main()
