#!/usr/bin/env python3
"""Blender Bullet collapse evidence (requires blender on PATH)."""
from __future__ import annotations

import json
import shutil
import subprocess
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
SCRIPT = ROOT / "tools/asset_factory/simulate_blender_phys_collapse.py"
OUT = ROOT / "docs/unity/destruction_blender_phys_collapse.json"


def _run_scenario(scenario: str, out: Path, frames: int = 36) -> dict:
    cp = subprocess.run(
        [
            "blender",
            "--background",
            "--factory-startup",
            "--python",
            str(SCRIPT),
            "--",
            "--type",
            "wizard_tower",
            "--seed",
            "99",
            "--scenario",
            scenario,
            "--frames",
            str(frames),
            "--out",
            str(out),
        ],
        cwd=str(ROOT),
        capture_output=True,
        text=True,
    )
    if cp.returncode != 0:
        raise AssertionError(cp.stderr[-800:] if cp.stderr else cp.stdout[-800:])
    return json.loads(out.read_text(encoding="utf-8"))


class BlenderPhysCollapseTests(unittest.TestCase):
    @unittest.skipUnless(shutil.which("blender"), "blender not on PATH")
    def test_tower_foundation_loss_drops_com(self):
        data = _run_scenario("E", OUT, frames=36)
        self.assertTrue(data["ok"], data)
        self.assertEqual(data["method"], "blender_bullet_rigidbody")
        self.assertGreaterEqual(data["com_drop_m"], 0.45)

    @unittest.skipUnless(shutil.which("blender"), "blender not on PATH")
    def test_asymmetric_base_tips_with_active_bonds(self):
        out = ROOT / "docs/unity/destruction_blender_phys_collapse_D.json"
        data = _run_scenario("D", out, frames=72)
        self.assertTrue(data["ok"], data)
        self.assertGreaterEqual(int(data.get("bonds") or 0), 50, "ACTIVE–ACTIVE masonry bonds")
        tip = float(data.get("tip_deg_approx") or 0)
        lever = float(data.get("lever_m") or 0)
        drop = float(data.get("com_drop_m") or 0)
        self.assertTrue(
            tip >= 8 or lever >= 0.35 or drop >= 0.8,
            f"D tip evidence tip={tip} lever={lever} drop={drop}",
        )


if __name__ == "__main__":
    unittest.main()
