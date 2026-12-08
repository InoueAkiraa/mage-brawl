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


class BlenderPhysCollapseTests(unittest.TestCase):
    @unittest.skipUnless(shutil.which("blender"), "blender not on PATH")
    def test_tower_foundation_loss_drops_com(self):
        out = OUT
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
                "E",
                "--frames",
                "36",
                "--out",
                str(out),
            ],
            cwd=str(ROOT),
            capture_output=True,
            text=True,
        )
        self.assertEqual(cp.returncode, 0, cp.stderr[-800:] if cp.stderr else cp.stdout[-800:])
        data = json.loads(out.read_text())
        self.assertTrue(data["ok"], data)
        self.assertEqual(data["method"], "blender_bullet_rigidbody")
        self.assertGreaterEqual(data["com_drop_m"], 0.45)


if __name__ == "__main__":
    unittest.main()
