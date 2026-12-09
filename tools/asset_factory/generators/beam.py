"""Wooden structural beams — elongated fiber-aligned chunks."""
from __future__ import annotations

import hashlib
import random
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from art_style.load_profile import load as load_profile
from generators.wood_wall import build_blender

GENERATOR_VERSION = 2
SCHEMA = "destruction.manifest.v1"


def plan_beam(
    *,
    seed: int = 0,
    length: float = 4.0,
    width: float = 0.22,
    height: float = 0.28,
    segments: int = 12,
    twins: int = 2,
    profile=None,
) -> dict:
    profile = profile or load_profile()
    rng = random.Random(seed)
    chunks = []
    bonds = []
    seg_len = length / max(1, segments)
    cid = 0
    rows = []
    for t in range(max(1, twins)):
        z_off = (t - (twins - 1) * 0.5) * (width * 1.15)
        row = []
        for i in range(segments):
            jitter = (rng.random() - 0.5) * 0.01
            tid = f"beam_{cid:03d}"
            chunks.append(
                {
                    "id": tid,
                    "name": f"Block_Damage_{cid:03d}",
                    "role": "beam_primary" if i in (0, segments - 1) else "beam_secondary",
                    "material": "Wood",
                    "structural": True,
                    "anchored": i == 0 and t == 0,
                    "level": 2,
                    "strength": 0.9 if i in (0, segments - 1) else 0.72,
                    "density": 700,
                    "bevel": 0.018,
                    "size": [seg_len * 0.96, height * (1.0 + jitter * 0.5), width * (1.0 + jitter)],
                    "center": [seg_len * (i + 0.5) - length * 0.5, height * 0.5, z_off],
                    "fiber": "horizontal",
                }
            )
            row.append(tid)
            cid += 1
        rows.append(row)
        for i in range(segments - 1):
            bonds.append(
                {
                    "a": row[i],
                    "b": row[i + 1],
                    "kind": "timber",
                    "strength": 0.92,
                    "area": width * height,
                }
            )
    # Cross ties between twin beams
    if twins > 1:
        for i in range(0, segments, 2):
            bonds.append(
                {
                    "a": rows[0][i],
                    "b": rows[1][i],
                    "kind": "timber",
                    "strength": 0.7,
                    "area": height * seg_len * 0.3,
                }
            )
            # short blocking chunk
            tid = f"beam_{cid:03d}"
            chunks.append(
                {
                    "id": tid,
                    "name": f"Block_Damage_{cid:03d}",
                    "role": "beam_secondary",
                    "material": "Timber",
                    "structural": True,
                    "anchored": False,
                    "level": 2,
                    "strength": 0.65,
                    "density": 680,
                    "bevel": 0.012,
                    "size": [seg_len * 0.4, height * 0.7, width * 1.1],
                    "center": [
                        seg_len * (i + 0.5) - length * 0.5,
                        height * 0.45,
                        0.0,
                    ],
                    "fiber": "horizontal",
                }
            )
            bonds.append({"a": tid, "b": rows[0][i], "kind": "timber", "strength": 0.6, "area": 0.03})
            bonds.append({"a": tid, "b": rows[1][i], "kind": "timber", "strength": 0.6, "area": 0.03})
            cid += 1

    params = {
        "seed": seed,
        "length": length,
        "width": width,
        "height": height,
        "segments": segments,
        "twins": twins,
    }
    return {
        "schema": SCHEMA,
        "schema_version": 1,
        "generator": "beam",
        "generator_version": GENERATOR_VERSION,
        "art_style": profile.get("id", "citadel"),
        "params": params,
        "input_hash": hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16],
        "chunks": chunks,
        "bonds": bonds,
        "anchors": [c["id"] for c in chunks if c.get("anchored")],
        "materials": ["Wood", "Timber", "BrokenInterior"],
    }


__all__ = ["plan_beam", "build_blender"]
