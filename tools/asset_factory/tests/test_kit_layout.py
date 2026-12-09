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

    def test_payload_includes_contact_bonds(self):
        for kind in ("column", "wall", "tree", "footprint"):
            lay, seed, gen = build(kind)
            payload = lay.payload(seed=seed, generator=gen)
            self.assertGreaterEqual(len(payload["bonds"]), len(payload["chunks"]) - 1, kind)
            ids = {c["id"] for c in payload["chunks"]}
            for b in payload["bonds"]:
                self.assertIn(b["a"], ids, kind)
                self.assertIn(b["b"], ids, kind)
                self.assertGreater(b["strength"], 0.0, kind)
                self.assertEqual(b["kind"], "contact")

    def test_footprint_has_four_independent_bases(self):
        lay, seed, gen = build("footprint")
        payload = lay.payload(seed=seed, generator=gen)
        bases = [c for c in payload["chunks"] if c["name"].startswith("Block_RuinBase_")]
        self.assertEqual(len(bases), 4, "2×2 tip needs four RuinBase pads")
        self.assertTrue(all(c.get("anchored") for c in bases))
        # Removing one base must leave bonds that still connect remaining masonry (lever, not sand).
        kill = bases[0]["id"]
        remaining_bonds = [b for b in payload["bonds"] if kill not in (b["a"], b["b"])]
        self.assertGreater(len(remaining_bonds), 0)
        self.assertLess(len(remaining_bonds), len(payload["bonds"]))

    def test_tree_kits_use_wood_material(self):
        for kind in ("tree", "bigtree"):
            lay, seed, gen = build(kind)
            payload = lay.payload(seed=seed, generator=gen)
            mats = {c["material"] for c in payload["chunks"]}
            self.assertEqual(mats, {"Wood"}, f"{kind} materials={mats}")
            self.assertGreaterEqual(len(payload["chunks"]), 60, f"{kind} denser wedge ashlar")
            self.assertGreaterEqual(len([c for c in payload["chunks"] if c.get("anchored")]), 6)

    def test_dense_biome_and_cover_kits(self):
        mins = {
            "boulder": 50,
            "crystal": 45,
            "sky_winch": 55,
            "sanctuary_brazier": 45,
        }
        for kind, minimum in mins.items():
            lay, seed, gen = build(kind)
            payload = lay.payload(seed=seed, generator=gen)
            self.assertGreaterEqual(
                len(payload["chunks"]),
                minimum,
                f"{kind} expected denser ashlar (≥{minimum})",
            )
            self.assertTrue(payload["anchors"], f"{kind} needs anchors")
            self.assertGreater(len(payload["bonds"]), len(payload["chunks"]))

    def test_export_writes_resources(self):
        report = export_all(["column", "wall"])
        self.assertTrue(report["ok"])
        col = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/KitLayouts/column.json"
        self.assertTrue(col.is_file())
        data = json.loads(col.read_text())
        self.assertEqual(data["schema"], "destruction.kit_layout.v1")
        self.assertTrue(data["chunks"][0]["name"].startswith("Block_"))

    def test_layout_block_counts_match_damage_kit_report(self):
        kits_path = ROOT / "docs/unity/destruction_arena_damage_kits.json"
        layouts_path = ROOT / "docs/unity/destruction_kit_layouts.json"
        if not kits_path.is_file() or not layouts_path.is_file():
            self.skipTest("kit/fbx reports missing")
        # PreferFactory kinds (tower) bind factory ashlar, not thin DamageKit drums.
        from kit_layout import PREFER_FACTORY_KINDS  # type: ignore

        kits = {r["kind"]: r for r in json.loads(kits_path.read_text())}
        layouts = json.loads(layouts_path.read_text())["layouts"]
        for row in layouts:
            kind = row["kind"]
            if kind not in kits:
                continue
            if kind in PREFER_FACTORY_KINDS:
                # PreferFactory must retain dense Factory ashlar (not thin DamageKit drums).
                mins = {
                    "bridge": 60,
                    "curtain": 120,
                    "house": 100,
                    "tower": 150,
                    "ruin": 90,
                    "column": 55,
                    "basalt": 55,
                    "icepillar": 55,
                }
                self.assertGreaterEqual(
                    row["chunks"],
                    mins.get(kind, 20),
                    f"{kind} PreferFactory layout must keep factory ashlar density",
                )
                continue
            self.assertEqual(
                row["chunks"],
                kits[kind]["blocks"],
                f"{kind} layout chunks must match FBX block count for id parity",
            )

    def test_arcade_damage_kit_name_parity(self):
        """arcade stays off PreferFactory — Block_* names must match DamageKit JSON."""
        layout = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/KitLayouts/arcade.json"
        dmg = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/DamageKits/damage_arcade.json"
        if not layout.is_file() or not dmg.is_file():
            self.skipTest("arcade kit/layout missing")
        lay_names = [c["name"] for c in json.loads(layout.read_text())["chunks"]]
        dmg_names = [c["name"] for c in json.loads(dmg.read_text())["chunks"]]
        self.assertEqual(
            lay_names,
            dmg_names,
            "arcade KitLayout ↔ damage_arcade.json Block_* id parity required",
        )
        report = ROOT / "docs/unity/destruction_arena_damage_kits.json"
        if report.is_file():
            kits = {r["kind"]: r for r in json.loads(report.read_text())}
            if "arcade" in kits:
                self.assertEqual(
                    kits["arcade"]["blocks"],
                    len(lay_names),
                    "arcade FBX block count must match layout",
                )


if __name__ == "__main__":
    unittest.main()
