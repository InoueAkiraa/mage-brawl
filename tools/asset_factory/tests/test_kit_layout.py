#!/usr/bin/env python3
"""Kit layout Block_* naming matches authored damage kits (no Blender)."""
from __future__ import annotations

import json
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tools/asset_factory"))

from kit_layout import KINDS, STAGES, build, export_all  # noqa: E402


class KitLayoutTests(unittest.TestCase):
    def test_all_kinds_export_stage_block_names(self):
        for kind in KINDS:
            lay, seed, gen = build(kind)
            payload = lay.payload(seed=seed, generator=gen)
            self.assertGreaterEqual(len(payload["chunks"]), 4, kind)
            self.assertTrue(any(c["anchored"] for c in payload["chunks"]), kind)
            for c in payload["chunks"]:
                self.assertTrue(
                    any(c["name"].startswith(f"Block_{s}_") for s in STAGES),
                    f"{kind} bad name {c['name']}",
                )

    def test_wall_has_damage_lower_course(self):
        lay, seed, gen = build("wall")
        payload = lay.payload(seed=seed, generator=gen)
        lowers = [c for c in payload["chunks"] if c["name"].startswith("Block_DamageLower_")]
        self.assertGreaterEqual(len(lowers), 2)

    def test_export_writes_resources(self):
        report = export_all(["column", "wall"])
        self.assertTrue(report["ok"])
        col = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/KitLayouts/column.json"
        self.assertTrue(col.is_file())
        data = json.loads(col.read_text())
        self.assertEqual(data["schema"], "destruction.kit_layout.v1")
        self.assertTrue(data["chunks"][0]["name"].startswith("Block_"))


if __name__ == "__main__":
    unittest.main()
