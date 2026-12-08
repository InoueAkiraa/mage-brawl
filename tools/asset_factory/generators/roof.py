"""Ceramic roof tiles over a pitched ridge (decorative, low structural strength)."""
from __future__ import annotations

import hashlib
import random
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from art_style.load_profile import load as load_profile
from generators.stone_wall import build_blender

GENERATOR_VERSION = 1
SCHEMA = "destruction.manifest.v1"


def plan_roof(
    *,
    seed: int = 0,
    width: float = 5.0,
    depth: float = 4.0,
    pitch: float = 0.55,
    tile: float = 0.55,
    profile=None,
) -> dict:
    profile = profile or load_profile()
    rng = random.Random(seed)
    chunks = []
    bonds = []
    cid = 0
    nx = max(2, int(width / tile))
    nz = max(2, int((depth * 0.5) / tile))
    ids_grid = []
    for side in (-1, 1):
        side_ids = []
        for ix in range(nx):
            col = []
            for iz in range(nz):
                x = (ix + 0.5) * (width / nx) - width * 0.5
                z_local = (iz + 0.5) * ((depth * 0.5) / nz)
                z = side * z_local
                y = pitch * (1.0 - z_local / max(0.01, depth * 0.5)) + 0.05
                wear = (rng.random() - 0.5) * 0.02
                tid = f"tile_{cid:03d}"
                chunks.append(
                    {
                        "id": tid,
                        "name": f"Block_Damage_{cid:03d}",
                        "role": "roof",
                        "material": "CitadelAshlar",
                        "structural": False,
                        "anchored": False,
                        "level": 4,
                        "strength": 0.35,
                        "density": 1800,
                        "bevel": 0.012,
                        "size": [width / nx * 0.94, 0.08, (depth * 0.5) / nz * 0.94],
                        "center": [x + wear, y, z],
                    }
                )
                col.append(tid)
                cid += 1
            side_ids.append(col)
        ids_grid.append(side_ids)
        for ix in range(nx):
            for iz in range(nz):
                a = side_ids[ix][iz]
                if ix + 1 < nx:
                    bonds.append({"a": a, "b": side_ids[ix + 1][iz], "strength": 0.4, "area": 0.04})
                if iz + 1 < nz:
                    bonds.append({"a": a, "b": side_ids[ix][iz + 1], "strength": 0.45, "area": 0.05})
    ridge_anchors = []
    for ix in range(min(len(ids_grid[0]), len(ids_grid[1]))):
        bonds.append({"a": ids_grid[0][ix][0], "b": ids_grid[1][ix][0], "strength": 0.55, "area": 0.06})
        # Ridge tiles rest on imaginary wall plate (anchor) so indirect hits don't drop the whole roof.
        for side_ids in ids_grid:
            tid = side_ids[ix][0]
            for c in chunks:
                if c["id"] == tid:
                    c["anchored"] = True
                    c["role"] = "roof_ridge"
                    ridge_anchors.append(tid)
                    break

    params = {"seed": seed, "width": width, "depth": depth, "pitch": pitch, "tile": tile}
    return {
        "schema": SCHEMA,
        "schema_version": 1,
        "generator": "roof",
        "generator_version": GENERATOR_VERSION,
        "art_style": profile.get("id", "citadel"),
        "params": params,
        "input_hash": hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16],
        "chunks": chunks,
        "bonds": bonds,
        "anchors": ridge_anchors,
        "materials": ["CitadelAshlar", "BrokenInterior"],
    }


__all__ = ["plan_roof", "build_blender"]
