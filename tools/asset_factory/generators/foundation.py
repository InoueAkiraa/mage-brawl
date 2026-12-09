"""Foundation slabs — heavy anchored ashlar for structural bases."""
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


def plan_foundation(
    *,
    seed: int = 0,
    width: float = 4.0,
    height: float = 0.55,
    thickness: float = 4.0,
    tile: float = 0.5,
    profile=None,
) -> dict:
    """Dense low platform; all chunks anchored for graph support."""
    profile = profile or load_profile()
    rng = random.Random(seed)
    # width × thickness footprint (Blender Z-up: X width, Y thickness/depth, Z height)
    nx = max(4, int(round(width / tile)))
    ny = max(4, int(round(thickness / tile)))
    nz = max(2, int(round(height / 0.22)))
    chunks = []
    bonds = []
    cid = 0
    grid = [[[None for _ in range(nz)] for _ in range(ny)] for _ in range(nx)]
    for ix in range(nx):
        for iy in range(ny):
            for iz in range(nz):
                x = (ix + 0.5) * (width / nx) - width * 0.5
                y = (iy + 0.5) * (thickness / ny) - thickness * 0.5
                z = (iz + 0.5) * (height / nz)
                jitter = (rng.random() - 0.5) * 0.01
                tid = f"foundation_{cid:03d}"
                chunks.append(
                    {
                        "id": tid,
                        "name": f"Block_Damage_{cid:03d}",
                        "role": "foundation",
                        "material": "CitadelAshlar" if (ix + iy + iz) % 2 == 0 else "CitadelTrim",
                        "structural": True,
                        "anchored": True,
                        "level": 1,
                        "strength": 1.4,
                        "density": 2400,
                        "bevel": 0.02,
                        "size": [
                            width / nx * 0.95,
                            thickness / ny * 0.95,
                            height / nz * 0.94,
                        ],
                        "center": [x + jitter, y, z],
                    }
                )
                grid[ix][iy][iz] = tid
                cid += 1
    for ix in range(nx):
        for iy in range(ny):
            for iz in range(nz):
                a = grid[ix][iy][iz]
                if ix + 1 < nx:
                    bonds.append({"a": a, "b": grid[ix + 1][iy][iz], "kind": "mortar", "strength": 1.3, "area": 0.08})
                if iy + 1 < ny:
                    bonds.append({"a": a, "b": grid[ix][iy + 1][iz], "kind": "mortar", "strength": 1.3, "area": 0.08})
                if iz + 1 < nz:
                    bonds.append({"a": a, "b": grid[ix][iy][iz + 1], "kind": "mortar", "strength": 1.35, "area": 0.1})
    params = {
        "seed": seed,
        "width": width,
        "height": height,
        "thickness": thickness,
        "tile": tile,
        "role": "foundation",
    }
    return {
        "schema": SCHEMA,
        "schema_version": 1,
        "generator": "foundation",
        "generator_version": GENERATOR_VERSION,
        "art_style": profile.get("id", "citadel"),
        "params": params,
        "input_hash": hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16],
        "chunks": chunks,
        "bonds": bonds,
        "anchors": [c["id"] for c in chunks],
        "materials": ["CitadelAshlar", "CitadelTrim", "BrokenInterior"],
    }


__all__ = ["plan_foundation", "build_blender"]
