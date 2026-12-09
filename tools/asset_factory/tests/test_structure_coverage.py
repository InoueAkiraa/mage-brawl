#!/usr/bin/env python3
from __future__ import annotations
import json
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tools" / "asset_factory"))

from structure_coverage_report import build_report, should_bind  # noqa: E402


class StructureCoverageTests(unittest.TestCase):
    def test_fixed_skipped(self):
        self.assertFalse(should_bind({"id": "t", "kind": "bigtree", "fixed": True}))

    def test_tower_eligible(self):
        self.assertTrue(should_bind({"id": "s0", "kind": "tower", "hp": 100}))

    def test_report_covers_arenas(self):
        report = build_report()
        self.assertEqual(report["schema"], "destruction.structure_coverage.v6")
        self.assertGreaterEqual(report["summary"]["arenas"], 6)  # includes traps
        self.assertGreater(report["summary"]["eligible"], 0)
        self.assertTrue(report["summary"]["all_eligible_expected_destructible"])
        # Authored Damage* + DamageKits FBX both count as true ashlar (v6).
        self.assertGreaterEqual(report["summary"]["true_ashlar_eligible_ratio"], 0.99)
        self.assertEqual(
            report["summary"]["true_ashlar_eligible_count"],
            report["summary"]["eligible"],
        )
        # Forest border trees are fixed → skipped; island towers eligible
        by_id = {a["arena"]: a for a in report["arenas"]}
        self.assertIn("island", by_id)
        self.assertIn("traps", by_id)
        self.assertGreater(by_id["island"]["eligible"], 0)
        self.assertGreater(by_id["traps"]["eligible"], 0)
        if "forest" in by_id:
            # Perimeter bigtrees are destructible ashlar (no fixed skips required).
            self.assertGreater(by_id["forest"]["eligible"], 0)
            self.assertEqual(by_id["forest"]["skipped_fixed_or_excluded"], 0)
        # Dense ashlar = authored Damage* + PreferFactory Factory stems (honest split in fidelity).
        fid = report["summary"]["fidelity"]
        dense = (
            fid.get("authored_damage_blocks", 0)
            + fid.get("factory_prefer_runtime", 0)
        ) / max(1, report["summary"]["eligible"])
        self.assertGreaterEqual(dense, 0.50)
        self.assertGreaterEqual(report["summary"]["authored_ashlar_ratio"], 0.50)
        self.assertGreater(fid.get("factory_prefer_runtime", 0), 0)

    def test_write_out(self):
        with tempfile.TemporaryDirectory() as td:
            out = Path(td) / "coverage.json"
            import structure_coverage_report as mod

            self.assertEqual(mod.main(["--out", str(out)]), 0)
            data = json.loads(out.read_text())
            self.assertEqual(data["summary"]["eligible"], build_report()["summary"]["eligible"])


if __name__ == "__main__":
    unittest.main()
