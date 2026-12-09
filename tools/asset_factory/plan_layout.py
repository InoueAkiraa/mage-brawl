#!/usr/bin/env python3
"""Shared ashlar kit/plan→envelope layout (mirrors server destructionChunks).

Order: PreferFactory stems → DamageKits → KitLayouts → Plans.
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
DAMAGE_KIT_DIR = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/DamageKits"
FACTORY_DIR = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Factory"

# Mirrors server PREFER_FACTORY_STEM / RuntimeMeshChunker.PreferFactoryOverDamageKit.
# arcade stays off PreferFactory (authored damage_arcade needs layout↔FBX parity).
PREFER_FACTORY_STEM: dict[str, str] = {  # noqa: keep in sync with server + RuntimeMeshChunker
    "tower": "wizard_tower_99",
    "house": "house_55",
    "ruin": "ruins_88",
    "curtain": "curtain_77",
    "bridge": "bridge_21",
    "column": "pillar_11",
    "pillar": "pillar_11",
    "basalt": "pillar_11",
    "icepillar": "pillar_11",
    "gate": "gate_33",
    "stairs": "stairs_14",
    "window": "window_08",
    "door": "door_05",
    "foundation": "foundation_02",
    "beam": "beam_17",
    "floor": "floor_27",
    "roof": "roof_19",
    "tree": "tree_201",
    "bigtree": "bigtree_202",
    "statue": "statue_303",
    "obelisk": "obelisk_404",
    "crystal": "crystal_301",
    "glass": "glass_03",
    "astral_buttress": "astral_buttress_501",
    "glacier_buttress": "glacier_buttress_502",
    "glacier_portal": "glacier_portal_511",
    "volcano_portal": "volcano_portal_512",
    "sanctuary_portal": "sanctuary_portal_513",
    "sky_winch": "sky_winch_521",
    "sanctuary_brazier": "sanctuary_brazier_531",
}


def chunk_budget_for(kind: str | None) -> int:
    """Mirrors server chunkBudgetFor / StructureDestructionPolicy.BudgetForKind."""
    raw = (kind or "").strip().lower()
    key = plan_key_for(raw) or raw
    budgets = {
        "tower": 200,
        "curtain": 180,
        "house": 160,
        "ruin": 120,
        "bridge": 96,
        "column": 80,
        "pillar": 80,
        "basalt": 80,
        "icepillar": 80,
        "wall": 80,
        "arcade": 80,
        "parapet": 96,
        "tree": 100,
        "bigtree": 100,
        "statue": 80,
        "crystal": 64,
        "footprint": 48,
        "astral_buttress": 96,
        "glacier_buttress": 96,
        "glacier_portal": 240,
        "sanctuary_portal": 240,
        "volcano_portal": 240,
        "shrine": 96,
        "reliquary": 96,
        "sky_winch": 96,
        "sanctuary_brazier": 96,
        "boulder": 96,
        "gate": 96,
        "stairs": 64,
        "window": 64,
        "door": 32,
        "beam": 48,
        "floor": 96,
        "roof": 48,
        "foundation": 160,
    }
    return budgets.get(key, 96)


def plan_key_for(kind: str | None) -> str | None:
    if not kind:
        return None
    k = kind.strip().lower()
    mapping = {
        "stone": "wall",
        "wood": "tree",
        "glass": "crystal",
        "ice": "icepillar",
        "icewall": "icepillar",
        "pillar": "column",
        "wing_wall": "wall",
        "observatory_gate": "arcade",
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
        "curtain",
        "bridge",
        "footprint",
        "ruin",
        "shrine",
        "reliquary",
        "tower",
        "boulder",
        "crystal",
        "tree",
        "bigtree",
        "statue",
        "house",
        "astral_buttress",
        "glacier_buttress",
        "glacier_portal",
        "volcano_portal",
        "sanctuary_portal",
        "sky_winch",
        "sanctuary_brazier",
    }:
        return k
    return None


def _adopt_priority(name: str) -> int:
    if "RuinBase" in name or "Foundation" in name:
        return 0
    if "DamageLower" in name:
        return 1
    if "DamageMiddle" in name:
        return 2
    if "DamageTop" in name:
        return 3
    return 4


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
    # Mirror server: adoptPriority then name, then truncate.
    locals_.sort(key=lambda t: (_adopt_priority(t[0]), t[0]))
    locals_ = locals_[:max_chunks]
    if len(locals_) < 4:
        return None

    min_x = min_y = min_z = float("inf")
    max_x = max_y = max_z = float("-inf")
    for raw, cx, cy, cz, sx, sy, sz, strength in locals_:
        min_x = min(min_x, cx - sx * 0.5)
        max_x = max(max_x, cx + sx * 0.5)
        min_y = min(min_y, cy - sy * 0.5)
        max_y = max(max_y, cy + sy * 0.5)
        min_z = min(min_z, cz - sz * 0.5)
        max_z = max(max_z, cz + sz * 0.5)
    if min_x == float("inf"):
        return None

    plan_size_x = max(0.01, max_x - min_x)
    plan_size_y = max(0.01, max_y - min_y)
    plan_size_z = max(0.01, max_z - min_z)
    scale_x = env["sizeX"] / plan_size_x
    scale_y = env["sizeY"] / plan_size_y
    scale_z = env["sizeZ"] / plan_size_z
    mortar = 0.035
    cells: list[dict[str, Any]] = []
    for i, (raw, lx, ly, lz, csx, csy, csz, strength) in enumerate(locals_):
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


def load_damage_kit(kind: str) -> dict[str, Any] | None:
    if not kind:
        return None
    return _load_json(DAMAGE_KIT_DIR / f"damage_{kind}.json")


def load_factory_manifest(stem: str) -> dict[str, Any] | None:
    if not stem:
        return None
    for name in (f"{stem}.hier.manifest.json", f"{stem}.manifest.json"):
        plan = _load_json(FACTORY_DIR / name)
        if plan and plan.get("chunks"):
            return plan
    return None


def layout_from_factory(sd: dict[str, Any], max_chunks: int | None = None) -> list[dict[str, Any]] | None:
    kind = (sd.get("kind") or "").strip().lower()
    budget = max_chunks if max_chunks is not None else chunk_budget_for(kind)
    key = plan_key_for(kind)
    stem = PREFER_FACTORY_STEM.get(kind) or (PREFER_FACTORY_STEM.get(key) if key else None)
    if not stem:
        return None
    plan = load_factory_manifest(stem)
    if not plan:
        return None
    return _layout_from_source(sd, plan, max_chunks=budget, preserve_names=True)


def layout_from_damage_kit(sd: dict[str, Any], max_chunks: int | None = None) -> list[dict[str, Any]] | None:
    kind = (sd.get("kind") or "").strip().lower()
    budget = max_chunks if max_chunks is not None else chunk_budget_for(kind)
    key = plan_key_for(kind)
    if kind in PREFER_FACTORY_STEM or (key and key in PREFER_FACTORY_STEM):
        from_factory = layout_from_factory(sd, budget)
        if from_factory and len(from_factory) >= 4:
            return from_factory
    kit = load_damage_kit(kind) if kind else None
    if not kit and key:
        kit = load_damage_kit(key)
    if not kit:
        return None
    # PreferFactory kits keep unclipped structural ashlar (server preferFactoryKind).
    prefer = kind in PREFER_FACTORY_STEM or (key is not None and key in PREFER_FACTORY_STEM)
    return _layout_from_source(sd, kit, max_chunks=budget, preserve_names=True)


def layout_from_kit(sd: dict[str, Any], max_chunks: int | None = None) -> list[dict[str, Any]] | None:
    key = plan_key_for(sd.get("kind"))
    if not key:
        return None
    budget = max_chunks if max_chunks is not None else chunk_budget_for(sd.get("kind"))
    kit = load_kit(key)
    if not kit:
        return None
    return _layout_from_source(sd, kit, max_chunks=budget, preserve_names=True)


def layout_from_plan(sd: dict[str, Any], max_chunks: int | None = None) -> list[dict[str, Any]] | None:
    """Mirror server: PreferFactory → DamageKit → KitLayout → Plans."""
    budget = max_chunks if max_chunks is not None else chunk_budget_for(sd.get("kind"))
    from_damage = layout_from_damage_kit(sd, budget)
    if from_damage and len(from_damage) >= 4:
        return from_damage
    from_kit = layout_from_kit(sd, budget)
    if from_kit and len(from_kit) >= 4:
        return from_kit
    key = plan_key_for(sd.get("kind"))
    if not key:
        return None
    plan = load_plan(key)
    if not plan:
        return None
    return _layout_from_source(sd, plan, max_chunks=budget, preserve_names=False)
