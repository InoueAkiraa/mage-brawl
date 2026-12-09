#!/usr/bin/env python3
"""Every eligible arena structure kind must have Factory / DamageKit / KitLayout bind inputs."""
from __future__ import annotations

import json
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
COV = ROOT / "docs/unity/destruction_structure_coverage.json"
DK = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/DamageKits"
KL = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/KitLayouts"
FAC = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Factory"
COV_PY = ROOT / "tools/asset_factory/structure_coverage_report.py"

ALIASES = {
    "pillar": "column",
    "wing_wall": "wall",
    "observatory_gate": "arcade",
    "parapet": "wall",
}


def prefer_factory_stems() -> dict[str, str]:
    text = COV_PY.read_text(encoding="utf-8")
    block = re.search(r"PREFER_FACTORY_STEM\s*=\s*\{(.*?)\}", text, re.S)
    assert block, "PREFER_FACTORY_STEM missing"
    out: dict[str, str] = {}
    for m in re.finditer(r'"(\w+)"\s*:\s*"([^"]+)"', block.group(1)):
        out[m.group(1)] = m.group(2)
    assert out
    return out


def kind_has_bind_input(kind: str, stems: dict[str, str]) -> list[str]:
    hits: list[str] = []
    stem = stems.get(kind)
    if stem and (FAC / f"{stem}.fbx").is_file():
        hits.append(f"factory:{stem}")
    if (DK / f"damage_{kind}.json").is_file() or (DK / f"damage_{kind}.fbx").is_file():
        hits.append(f"damagekit:{kind}")
    if (KL / f"{kind}.json").is_file():
        hits.append(f"kitlayout:{kind}")
    alias = ALIASES.get(kind)
    if alias:
        if (KL / f"{alias}.json").is_file():
            hits.append(f"kitlayout:{alias}")
        if (DK / f"damage_{alias}.json").is_file() or (DK / f"damage_{alias}.fbx").is_file():
            hits.append(f"damagekit:{alias}")
    return hits


class ArenaBindResourcesTests(unittest.TestCase):
    def test_every_coverage_kind_has_bind_input(self):
        self.assertTrue(COV.is_file(), f"missing {COV}")
        cov = json.loads(COV.read_text(encoding="utf-8"))
        kinds = sorted(
            {
                s["kind"]
                for a in cov["arenas"]
                for s in a.get("eligible_structures") or []
                if s.get("kind")
            }
        )
        self.assertGreaterEqual(len(kinds), 20, kinds)
        stems = prefer_factory_stems()
        missing = []
        for kind in kinds:
            hits = kind_has_bind_input(kind, stems)
            if not hits:
                missing.append(kind)
        self.assertEqual(missing, [], f"kinds without Factory/DamageKit/KitLayout: {missing}")


if __name__ == "__main__":
    unittest.main(verbosity=2)
