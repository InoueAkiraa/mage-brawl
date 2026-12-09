#!/usr/bin/env python3
from __future__ import annotations
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from nl_request import parse_request, blender_cmd


def test_tower_pt():
    p = parse_request(
        "Crie uma torre de mago antiga, de três andares, com paredes de pedra irregular, "
        "vigas de madeira, telhado estilizado e interior explorável"
    )
    assert p["type"] == "wizard_tower"
    assert p["floors"] == 3
    assert "wizard_tower_" in p["out"]
    assert any("irregular" in n or "wear" in n for n in p["notes"])


def test_wall_en():
    p = parse_request("stone wall seed 42")
    assert p["type"] == "stone_wall"
    assert p["seed"] == 42
    assert p["out"].endswith("wall_stone_42")


def test_bridge():
    p = parse_request("ponte de pedra largura 12")
    assert p["type"] == "bridge"
    assert p.get("width") == 12.0


def test_cmd_shape():
    p = parse_request("wizard tower three floors seed 99")
    cmd = blender_cmd(p)
    assert "--type" in cmd and "wizard_tower" in cmd
    assert "--floors" in cmd and "3" in cmd


if __name__ == "__main__":
    test_tower_pt()
    test_wall_en()
    test_bridge()
    test_cmd_shape()
    print("nl_request_tests_ok")
