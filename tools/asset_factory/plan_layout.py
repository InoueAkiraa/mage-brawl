#!/usr/bin/env python3
"""Shared ashlar kit/plan→envelope layout (mirrors server destructionChunks).

Prefers KitLayouts (Block_DamageLower_*) then Plans (Block_Damage_###).
Used by headless parity tests so centers/names match Unity RuntimeMeshChunker
and server predictBrokenChunkIds.
"""
from __future__ import annotations

import json
from pathlib import Path
from typing import Any

ROOT = Path(__file__).resolve().parents[2]
PLAN_DIR = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Plans"
KIT_DIR = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/KitLayouts"


def plan_key_for(kind: str | None) -> str | None:
    if not kind:
        return None
    k = kind.strip().lower()
    mapping = {
        "stone": "wall",
        "wood": "tree",
        "curtain": "wall",
        "glass": "crystal",
        "ice": "icepillar",
        "icewall": "icepillar",
    }
    if k in mapping:
        return mapping[k]
    if k in {
        "column",
        "basalt",
        "icepillar",
        "wall",
        "parapet",
        "arcade",
        "ruin",
        "shrine",
        "reliquary",
        "tower",
        "boulder",
        "crystal",
        "tree",
        "bigtree",
        "statue",
    }:
        return k
    return None


def destructible_envelope(sd: dict[str, Any]) -> dict[str, float]:
    y0 = float(sd.get("y") or 0)
    kind = sd.get("kind") or ""
    if sd.get("shape") == "cyl":
        r = max(0.2, float(sd.get("r") or 0.4))
        h = max(0.5, float(sd["h"]))
        cy = y0 + h * 0.5
        if kind in ("tree", "bigtree"):
            h = max(0.8, float(sd["h"]) * 0.42)
            r = max(0.15, float(sd.get("r") or 0.35) * (1.1 if kind == "bigtree" else 0.95))
            cy = y0 + h * 0.5
        return {
            "minX": float(sd["x"]) - r,
            "minY": cy - h * 0.5,
            "minZ": float(sd["z"]) - r,
            "sizeX": r * 2,
            "sizeY": h,
            "sizeZ": r * 2,
        }
    w = max(0.4, float(sd.get("w") or 1))
    d = max(0.4, float(sd.get("d") or 1))
    h = max(0.5, float(sd["h"]))
    cy = y0 + h * 0.5
    if kind == "statue":
        h = max(0.8, float(sd["h"]) * 0.75)
        w *= 0.7
        d *= 0.7
        cy = y0 + h * 0.5
    return {
        "minX": float(sd["x"]) - w * 0.5,
        "minY": cy - h * 0.5,
        "minZ": float(sd["z"]) - d * 0.5,
        "sizeX": w,
        "sizeY": h,
        "sizeZ": d,
    }


def _load_json(path: Path) -> dict[str, Any] | None:
    if not path.is_file():
        return None
    return json.loads(path.read_text(encoding="utf-8"))


def load_plan(key: str) -> dict[str, Any] | None:
    return _load_json(PLAN_DIR / f"{key}.json")


def load_kit(key: str) -> dict[str, Any] | None:
    return _load_json(KIT_DIR / f"{key}.json")


def _layout_from_source(
    sd: dict[str, Any],
    plan: dict[str, Any],
    *,
    max_chunks: int,
    preserve_names: bool,
) -> list[dict[str, Any]] | None:
    if not plan or not plan.get("chunks") or len(plan["chunks"]) < 4:
        return None

    env = destructible_envelope(sd)
    locals_: list[tuple[str, float, float, float, float, float, float, float]] = []
    min_x = min_y = min_z = float("inf")
    max_x = max_y = max_z = float("-inf")
    for c in plan["chunks"]:
        if not c.get("center") or not c.get("size"):
            continue
        if c.get("structural") is False:
            continue
        cx, cy, cz = float(c["center"][0]), float(c["center"][2]), float(c["center"][1])
        sx = max(0.05, float(c["size"][0]))
        sy = max(0.05, float(c["size"][2]))
        sz = max(0.05, float(c["size"][1]))
        strength = float(c["strength"]) if isinstance(c.get("strength"), (int, float)) else 1.0
        raw = str(c.get("name") or c.get("id") or "").strip()
        locals_.append((raw, cx, cy, cz, sx, sy, sz, strength))
        min_x = min(min_x, cx - sx * 0.5)
        max_x = max(max_x, cx + sx * 0.5)
        min_y = min(min_y, cy - sy * 0.5)
        max_y = max(max_y, cy + sy * 0.5)
        min_z = min(min_z, cz - sz * 0.5)
        max_z = max(max_z, cz + sz * 0.5)
        if len(locals_) >= max_chunks:
            break
    if len(locals_) < 4 or min_x == float("inf"):
        return None

    plan_size_x = max(0.01, max_x - min_x)
    plan_size_y = max(0.01, max_y - min_y)
    plan_size_z = max(0.01, max_z - min_z)
    scale_x = env["sizeX"] / plan_size_x
    scale_y = env["sizeY"] / plan_size_y
    scale_z = env["sizeZ"] / plan_size_z
    mortar = 0.035
    cells: list[dict[str, Any]] = []
    for i, (raw, lx, ly, lz, csx, csy, csz, strength) in enumerate(locals_[:max_chunks]):
        fallback = f"Block_Damage_{i:03d}"
        name = raw if preserve_names and raw.startswith("Block_") else fallback
        cells.append(
            {
                "name": name,
                "x": env["minX"] + (lx - min_x) * scale_x,
                "y": env["minY"] + (ly - min_y) * scale_y,
                "z": env["minZ"] + (lz - min_z) * scale_z,
                "hx": max(0.025, csx * scale_x * (1 - mortar) * 0.5),
                "hy": max(0.025, csy * scale_y * (1 - mortar * 0.6) * 0.5),
                "hz": max(0.025, csz * scale_z * (1 - mortar) * 0.5),
                "strength": strength,
            }
        )
    return cells if len(cells) >= 4 else None


def layout_from_kit(sd: dict[str, Any], max_chunks: int = 64) -> list[dict[str, Any]] | None:
    key = plan_key_for(sd.get("kind"))
    if not key:
        return None
    kit = load_kit(key)
    if not kit:
        return None
    return _layout_from_source(sd, kit, max_chunks=max_chunks, preserve_names=True)


def layout_from_plan(sd: dict[str, Any], max_chunks: int = 64) -> list[dict[str, Any]] | None:
    """Prefer kit layouts (stage Block_* names), else classic Plans."""
    from_kit = layout_from_kit(sd, max_chunks)
    if from_kit and len(from_kit) >= 4:
        return from_kit
    key = plan_key_for(sd.get("kind"))
    if not key:
        return None
    plan = load_plan(key)
    if not plan:
        return None
    return _layout_from_source(sd, plan, max_chunks=max_chunks, preserve_names=False)
