"""Playable floor plates — thick slabs with support roles for interiors."""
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


def plan_floor(
    *,
    seed: int = 0,
    width: float = 5.0,
    depth: float = 5.0,
    thickness: float = 0.28,
    tile: float = 1.1,
    profile=None,
) -> dict:
    profile = profile or load_profile()
    rng = random.Random(seed)
    nx = max(2, int(width / tile))
    nz = max(2, int(depth / tile))
    chunks = []
    bonds = []
    cid = 0
    grid = []
    for ix in range(nx):
        col = []
        for iz in range(nz):
            x = (ix + 0.5) * (width / nx) - width * 0.5
            z = (iz + 0.5) * (depth / nz) - depth * 0.5
            jitter = (rng.random() - 0.5) * float(profile.get("ashlar_irregularity", 0.014))
            edge = ix == 0 or iz == 0 or ix == nx - 1 or iz == nz - 1
            tid = f"floor_{cid:03d}"
            chunks.append(
                {
                    "id": tid,
                    "name": f"Block_Damage_{cid:03d}",
                    "role": "floor",
                    "material": "CitadelAshlar",
                    "structural": True,
                    "anchored": edge,
                    "level": 2,
                    "strength": 1.05 if edge else 0.9,
                    "density": 2200,
                    "bevel": float(profile.get("bevel_m", 0.035)) * 0.6,
                    "size": [width / nx * 0.96, thickness, depth / nz * 0.96],
                    "center": [x + jitter, thickness * 0.5, z],
                }
            )
            col.append(tid)
            cid += 1
        grid.append(col)
    for ix in range(nx):
        for iz in range(nz):
            a = grid[ix][iz]
            if ix + 1 < nx:
                bonds.append({"a": a, "b": grid[ix + 1][iz], "strength": 1.1, "area": thickness * (depth / nz)})
            if iz + 1 < nz:
                bonds.append({"a": a, "b": grid[ix][iz + 1], "strength": 1.1, "area": thickness * (width / nx)})
    params = {"seed": seed, "width": width, "depth": depth, "thickness": thickness, "tile": tile}
    return {
        "schema": SCHEMA,
        "schema_version": 1,
        "generator": "floor",
        "generator_version": GENERATOR_VERSION,
        "art_style": profile.get("id", "citadel"),
        "params": params,
        "input_hash": hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16],
        "chunks": chunks,
        "bonds": bonds,
        "anchors": [c["id"] for c in chunks if c.get("anchored")],
        "materials": ["CitadelAshlar", "BrokenInterior"],
    }


__all__ = ["plan_floor", "build_blender"]
