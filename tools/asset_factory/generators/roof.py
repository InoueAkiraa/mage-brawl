"""Ceramic roof tiles over a pitched ridge (decorative, low structural strength)."""
from __future__ import annotations

import hashlib
import random
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from art_style.load_profile import load as load_profile
from generators.stone_wall import build_blender

GENERATOR_VERSION = 2
SCHEMA = "destruction.manifest.v1"


def plan_roof(
    *,
    seed: int = 0,
    width: float = 5.0,
    depth: float = 4.0,
    pitch: float = 0.55,
    tile: float = 0.38,
    profile=None,
) -> dict:
    profile = profile or load_profile()
    rng = random.Random(seed)
    chunks = []
    bonds = []
    cid = 0
    nx = max(4, int(round(width / tile)))
    nz = max(3, int(round((depth * 0.5) / tile)))
    ids_grid = []
    # Ridge beam segments (lightly structural so localized ridge hits don't orphan the whole roof).
    ridge_ids = []
    for ix in range(nx):
        x = (ix + 0.5) * (width / nx) - width * 0.5
        tid = f"tile_{cid:03d}"
        chunks.append(
            {
                "id": tid,
                "name": f"Block_Damage_{cid:03d}",
                "role": "beam_primary",
                "material": "Timber",
                "structural": True,
                "anchored": ix in (0, nx - 1),
                "level": 3,
                "strength": 0.75,
                "density": 700,
                "bevel": 0.015,
                "size": [width / nx * 0.92, 0.1, 0.14],
                "center": [x, pitch + 0.08, 0.0],
            }
        )
        ridge_ids.append(tid)
        cid += 1
    for i in range(len(ridge_ids) - 1):
        bonds.append({"a": ridge_ids[i], "b": ridge_ids[i + 1], "kind": "timber", "strength": 0.7, "area": 0.04})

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
                        "role": "roof_ridge" if iz == 0 else "roof",
                        "material": "CitadelAshlar" if (ix + iz) % 2 == 0 else "CitadelTrim",
                        "structural": iz == 0,
                        "anchored": iz == 0 and ix in (0, nx - 1),
                        "level": 4,
                        "strength": 0.45 if iz == 0 else 0.32,
                        "density": 1800,
                        "bevel": 0.01,
                        "size": [width / nx * 0.94, 0.07, (depth * 0.5) / nz * 0.94],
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
                    bonds.append({"a": a, "b": side_ids[ix + 1][iz], "kind": "mortar", "strength": 0.4, "area": 0.035})
                if iz + 1 < nz:
                    bonds.append({"a": a, "b": side_ids[ix][iz + 1], "kind": "mortar", "strength": 0.42, "area": 0.04})
                # Tie ridge course to ridge beam
                if iz == 0:
                    bonds.append({"a": a, "b": ridge_ids[ix], "kind": "contact", "strength": 0.55, "area": 0.05})
        for ix in range(min(len(ids_grid[0]), len(ids_grid[1])) if len(ids_grid) == 2 else 0):
            pass
    if len(ids_grid) == 2:
        for ix in range(min(len(ids_grid[0]), len(ids_grid[1]))):
            bonds.append(
                {
                    "a": ids_grid[0][ix][0],
                    "b": ids_grid[1][ix][0],
                    "kind": "mortar",
                    "strength": 0.55,
                    "area": 0.05,
                }
            )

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
        "anchors": [c["id"] for c in chunks if c.get("anchored")],
        "materials": ["CitadelAshlar", "CitadelTrim", "Timber", "BrokenInterior"],
    }


__all__ = ["plan_roof", "build_blender"]
