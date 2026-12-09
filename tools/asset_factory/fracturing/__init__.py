"""Bake-time fracturing helpers (Cell Fracture + procedural fallback)."""
from .cell_fracture import (
    MATERIAL_PROFILES,
    fracture_plan_chunk,
    procedural_box_shards,
    profile_for,
    try_cell_fracture,
)

__all__ = [
    "MATERIAL_PROFILES",
    "fracture_plan_chunk",
    "procedural_box_shards",
    "profile_for",
    "try_cell_fracture",
]
