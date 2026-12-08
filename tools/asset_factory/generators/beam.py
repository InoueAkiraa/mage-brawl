"""Wooden structural beams — elongated fiber-aligned chunks."""
from __future__ import annotations

import hashlib
import random
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from art_style.load_profile import load as load_profile
from generators.wood_wall import build_blender

GENERATOR_VERSION = 1
SCHEMA = "destruction.manifest.v1"


def plan_beam(
    *,
    seed: int = 0,
    length: float = 4.0,
    width: float = 0.22,
    height: float = 0.28,
    segments: int = 6,
    profile=None,
) -> dict:
    profile = profile or load_profile()
    rng = random.Random(seed)
    chunks = []
    seg_len = length / max(1, segments)
    for i in range(segments):
        jitter = (rng.random() - 0.5) * 0.012
        chunks.append(
            {
                "id": f"beam_{i:03d}",
                "name": f"Block_Damage_{i:03d}",
                "role": "beam_primary" if i in (0, segments - 1) else "beam_secondary",
                "material": "Wood",
                "structural": True,
                "anchored": i == 0,
                "level": 2,
                "strength": 0.85 if i in (0, segments - 1) else 0.7,
                "density": 700,
                "bevel": 0.02,
                "size": [seg_len * 0.96, height, width * (1.0 + jitter)],
                "center": [seg_len * (i + 0.5) - length * 0.5, height * 0.5, 0.0],
            }
        )
    bonds = []
    for i in range(segments - 1):
        bonds.append(
            {
                "a": chunks[i]["id"],
                "b": chunks[i + 1]["id"],
                "strength": 0.9,
                "area": width * height,
            }
        )
    params = {"seed": seed, "length": length, "width": width, "height": height, "segments": segments}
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
        "anchors": [chunks[0]["id"]],
        "materials": ["Wood", "Timber", "BrokenInterior"],
    }


__all__ = ["plan_beam", "build_blender"]
