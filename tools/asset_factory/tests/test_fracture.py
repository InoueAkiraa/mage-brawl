#!/usr/bin/env python3
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from fracturing.cell_fracture import fracture_plan_chunk, procedural_box_shards, profile_for


def test_profiles_distinct():
    stone = profile_for("stone")
    wood = profile_for("wood")
    glass = profile_for("glass")
    assert wood["points"] < stone["points"]
    assert glass["points"] > stone["points"]
    assert wood.get("elongate") == "x"


def test_procedural_shards_repro():
    a = procedural_box_shards(center=(0, 1, 0), size=(2, 2, 0.5), material="stone", seed=7, parent_id="w")
    b = procedural_box_shards(center=(0, 1, 0), size=(2, 2, 0.5), material="stone", seed=7, parent_id="w")
    assert len(a) == len(b) and len(a) >= 4
    assert a[0]["center"] == b[0]["center"]
    assert a[0]["level"] == 3


def test_fracture_plan_chunk_raises_level():
    chunk = {
        "id": "wall_001",
        "center": [0, 1, 0],
        "size": [1.2, 0.8, 0.5],
        "material": "CitadelAshlar",
        "level": 2,
    }
    kids = fracture_plan_chunk(chunk, seed=3)
    assert kids
    assert all(k["level"] == 3 for k in kids)
    assert all(k["parent"] == "wall_001" for k in kids)


if __name__ == "__main__":
    test_profiles_distinct()
    test_procedural_shards_repro()
    test_fracture_plan_chunk_raises_level()
    print("fracture_tests_ok")
