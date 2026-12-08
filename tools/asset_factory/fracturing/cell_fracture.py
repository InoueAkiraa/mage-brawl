"""Cell Fracture integration with procedural fallback (Blender production only).

Tries Blender's Cell Fracture / object.fracture APIs when available; otherwise
uses seeded grid/ashlar subdivision matching material profiles.

Not imported by the game client — GPL Blender tooling stays under tools/.
"""
from __future__ import annotations

import random
from typing import Any


MATERIAL_PROFILES = {
    "stone": {"points": 12, "recurse": 0, "min_size": 0.18, "irregularity": 0.22, "interior": "BrokenInterior"},
    "wood": {"points": 6, "recurse": 0, "min_size": 0.22, "irregularity": 0.12, "interior": "Bark", "elongate": "x"},
    "glass": {"points": 18, "recurse": 1, "min_size": 0.08, "irregularity": 0.35, "interior": "BrokenInterior"},
    "ceramic": {"points": 14, "recurse": 0, "min_size": 0.12, "irregularity": 0.28, "interior": "BrokenInterior"},
    "metal": {"points": 4, "recurse": 0, "min_size": 0.35, "irregularity": 0.08, "interior": "BrokenInterior"},
    "ice": {"points": 16, "recurse": 0, "min_size": 0.1, "irregularity": 0.4, "interior": "BrokenInterior"},
}


def profile_for(material: str) -> dict[str, Any]:
    key = (material or "stone").lower()
    for k, v in MATERIAL_PROFILES.items():
        if k in key:
            return dict(v)
    return dict(MATERIAL_PROFILES["stone"])


def try_cell_fracture(obj, *, material: str = "stone", seed: int = 0) -> list:
    """Attempt Blender Cell Fracture operator on obj. Returns fragment objects or []."""
    try:
        import bpy  # noqa: F401
    except ImportError:
        return []
    cfg = profile_for(material)
    rng = random.Random(seed)
    # Prefer object.cell_fracture if the extension registered it.
    try:
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        # Extension API varies; probe common operator ids.
        for op_id in ("object.cell_fracture", "object.add_fracture_cell_objects"):
            op = getattr(bpy.ops.object, op_id.split(".", 1)[-1], None)
            if op is None:
                continue
            try:
                # Many builds accept source_limit / recursion / noise.
                kwargs = {}
                if "source_limit" in getattr(op, "get_rna_type", lambda: None)().properties.keys() if hasattr(op, "get_rna_type") else []:
                    kwargs["source_limit"] = int(cfg["points"])
                result = op("INVOKE_DEFAULT") if False else op()
                if result == {"FINISHED"} or result == {"RUNNING_MODAL"}:
                    frags = [o for o in bpy.context.selected_objects if o != obj and o.type == "MESH"]
                    if frags:
                        return frags
            except Exception:
                continue
    except Exception:
        return []
    # Noise seed reserved for future operator kwargs
    _ = rng.random()
    return []


def procedural_box_shards(
    *,
    center: tuple[float, float, float],
    size: tuple[float, float, float],
    material: str = "stone",
    seed: int = 0,
    parent_id: str = "chunk",
    level: int = 3,
) -> list[dict]:
    """Fallback: deterministic irregular box shards (manifest-ready chunk dicts)."""
    cfg = profile_for(material)
    rng = random.Random(seed)
    sx, sy, sz = size
    points = max(2, int(cfg["points"]))
    # Choose split axis preference (wood elongates along X).
    elongate = cfg.get("elongate")
    nx = max(1, int(points ** (1 / 3) + (1 if elongate == "x" else 0)))
    ny = max(1, int(points ** (1 / 3)))
    nz = max(1, int(points ** (1 / 3)))
    while nx * ny * nz < points and nx < 8:
        nx += 1
    while nx * ny * nz > points * 2 and nz > 1:
        nz -= 1
    shards = []
    cid = 0
    for ix in range(nx):
        for iy in range(ny):
            for iz in range(nz):
                irr = float(cfg["irregularity"])
                jx = (rng.random() - 0.5) * irr * sx / nx
                jy = (rng.random() - 0.5) * irr * sy / ny
                jz = (rng.random() - 0.5) * irr * sz / nz
                csx = max(cfg["min_size"], sx / nx * (0.9 + rng.random() * 0.15))
                csy = max(cfg["min_size"] * 0.5, sy / ny * (0.9 + rng.random() * 0.15))
                csz = max(cfg["min_size"], sz / nz * (0.9 + rng.random() * 0.15))
                cx = center[0] - sx * 0.5 + (ix + 0.5) * (sx / nx) + jx
                cy = center[1] - sy * 0.5 + (iy + 0.5) * (sy / ny) + jy
                cz = center[2] - sz * 0.5 + (iz + 0.5) * (sz / nz) + jz
                safe = "".join(ch if ch.isalnum() or ch in "_-" else "_" for ch in parent_id)[-24:]
                shards.append(
                    {
                        "id": f"{parent_id}_f{cid:03d}",
                        "name": f"Block_Frag_{safe}_{cid:03d}",
                        "role": "fragment",
                        "material": material if material else "CitadelAshlar",
                        "structural": level <= 3,
                        "anchored": False,
                        "level": min(4, level),
                        "strength": 0.55 if level >= 3 else 0.85,
                        "density": 2200.0,
                        "size": [csx, csy, csz],
                        "center": [cx, cy, cz],
                        "parent": parent_id,
                    }
                )
                cid += 1
    return shards


def fracture_plan_chunk(
    chunk: dict, *, seed: int = 0, material: str | None = None, level: int | None = None
) -> list[dict]:
    """Produce child shards for one manifest chunk (bake-time hierarchy expansion)."""
    mat = material or chunk.get("material") or "stone"
    center = tuple(chunk.get("center") or (0, 0, 0))
    size = tuple(chunk.get("size") or (1, 1, 1))
    child_level = level if level is not None else int(chunk.get("level") or 3) + 1
    return procedural_box_shards(
        center=center,
        size=size,
        material=mat,
        seed=seed ^ hash(chunk.get("id", "x")) & 0xFFFFFFFF,
        parent_id=chunk.get("id", "chunk"),
        level=min(4, child_level),
    )
