"""Foundation slabs — heavy anchored ashlar for structural bases."""
from __future__ import annotations

from .stone_wall import plan_wall, build_blender


def plan_foundation(
    *,
    seed: int = 0,
    width: float = 4.0,
    height: float = 0.55,
    thickness: float = 4.0,
    profile=None,
) -> dict:
    """Thick low platform; all chunks anchored for graph support."""
    plan = plan_wall(
        seed=seed,
        width=width,
        height=height,
        thickness=thickness,
        profile=profile,
    )
    plan["generator"] = "foundation"
    plan["params"]["role"] = "foundation"
    for c in plan["chunks"]:
        c["anchored"] = True
        c["role"] = "foundation"
        c["structural"] = True
        c["level"] = 1
        c["strength"] = max(1.2, float(c.get("strength", 1.0)) * 1.35)
    return plan


__all__ = ["plan_foundation", "build_blender"]
