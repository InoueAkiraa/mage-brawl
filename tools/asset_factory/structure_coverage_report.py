#!/usr/bin/env python3
"""Headless coverage of arena structures vs StructureDestructionPolicy defaults.

Reads data/arenas/*.json (authoritative StructureSpec source) and emits
docs/unity/destruction_structure_coverage.json without requiring Unity license.

Policy mirror (StructureDestructionPolicy defaults):
- skip @fixed
- bind trees/crystals/temporary by default
- eligible := not fixed

Fidelity classes (honest — headless ≠ PhysX):
- authored_damage_blocks: ArenaFactory loads damage_* FBX with Damage*/Block_* ashlar.
- factory_prefer_runtime: PreferFactory kinds bind Factory Buildings FBX first (full structural ashlar).
- factory_kit_layout_runtime: hero/mesh kept; DamageKits/KitLayouts after PreferFactory miss.
- factory_plan_runtime: Citadel/biome hero mesh kept; Resources plan supplies Block_Damage_###.
- factory_prefab_available: factory Building FBX exists but not selected as art key.
- runtime_mesh_chunker_fallback: grid proxy only (should be rare after kits/plans).

Runtime binding is expected for every eligible structure when arenas load.
This report proves eligibility inventory + expected fidelity from data, not PhysX.
"""
from __future__ import annotations

import argparse
import json
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ARENAS = ROOT / "data" / "arenas"
OUT = ROOT / "docs" / "unity" / "destruction_structure_coverage.json"
FACTORY = ROOT / "unity/Assets/BrawlArcano/Art/Generated/Buildings"
GEN_MODELS = ROOT / "unity/Assets/BrawlArcano/Generated/Models"
DAMAGE_KITS = ROOT / "unity/Assets/BrawlArcano/Art/Generated/DamageKits"
RUNTIME_PLANS = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Plans"
KIT_LAYOUTS = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/KitLayouts"

# Kinds for which ArenaFactory prefers damage_<kind> or damage_wing_wall / citadel heroes
# that ship discrete Block_* under Damage* layers (see citadel_architecture.py + ArenaFactory).
AUTHORED_DAMAGE_KINDS = {
    "observatory_gate",
    "wing_wall",
    "wall",
    "column",
    "basalt",
    "icepillar",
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
    "obelisk",
}

# Factory generators that map to arena-ish cover kinds (available assets, not yet wired).
FACTORY_KIND_MAP = {
    "wall": ["wall_stone_42.fbx", "wall_wood_07.fbx", "curtain_77.fbx"],
    "column": ["pillar_11.fbx"],
    "tower": ["wizard_tower_99.fbx"],
    "ruin": ["ruins_88.fbx"],
    "arcade": ["gate_33.fbx", "bridge_21.fbx"],
    "parapet": ["curtain_77.fbx", "wall_stone_42.fbx"],
    "shrine": ["house_55.fbx"],
    "reliquary": ["house_55.fbx"],
    "statue": [],  # hero sculptures — chunker unless Block_* present at runtime
    "boulder": [],
    "basalt": ["pillar_11.fbx"],
    "crystal": ["glass_03.fbx"],
    "icepillar": ["pillar_11.fbx", "glass_03.fbx"],
    "tree": [],
    "bigtree": [],
    "house": ["house_55.fbx"],
    "bridge": ["bridge_21.fbx"],
    "curtain": ["curtain_77.fbx"],
    "gate": ["gate_33.fbx"],
}

# Mirrors RuntimeMeshChunker.PreferFactoryOverDamageKit / server PREFER_FACTORY_STEM.
PREFER_FACTORY_STEM = {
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
RESOURCES_FACTORY = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Factory"


def prefer_factory_stem(kind: str) -> str | None:
    k = (kind or "").strip().lower()
    return PREFER_FACTORY_STEM.get(k)


def has_prefer_factory_resources(kind: str) -> bool:
    stem = prefer_factory_stem(kind)
    if not stem:
        return False
    return (RESOURCES_FACTORY / f"{stem}.fbx").is_file() or (
        RESOURCES_FACTORY / f"{stem}.hier.manifest.json"
    ).is_file()


def factory_assets_for(kind: str) -> list[str]:
    names = FACTORY_KIND_MAP.get(kind) or []
    return [n for n in names if (FACTORY / n).is_file()]


def _damage_fbx(name: str) -> bool:
    return (DAMAGE_KITS / name).is_file() or (GEN_MODELS / name).is_file()


def has_damage_model(kind: str) -> bool:
    if kind in ("observatory_gate", "wing_wall", "astral_buttress", "glacier_buttress"):
        return _damage_fbx(f"damage_{kind}.fbx")
    if kind == "wall":
        return _damage_fbx("damage_wing_wall.fbx") or _damage_fbx("damage_wall.fbx")
    return _damage_fbx(f"damage_{kind}.fbx")


def has_runtime_plan(kind: str) -> bool:
    return (RUNTIME_PLANS / f"{kind}.json").is_file()


def kit_layout_key(kind: str) -> str:
    """Mirror RuntimeMeshChunker.PlanKeyFor / server planKeyFor for KitLayouts."""
    k = (kind or "").strip().lower()
    if k in ("wing_wall", "stone"):
        return "wall"
    if k == "curtain":
        return "curtain"
    if k == "bridge":
        return "bridge"
    if k == "observatory_gate":
        return "arcade"
    if k in (
        "astral_buttress",
        "glacier_buttress",
        "glacier_portal",
        "volcano_portal",
        "sanctuary_portal",
        "sky_winch",
        "sanctuary_brazier",
    ):
        return k
    if k == "pillar":
        return "column"
    if k in ("glass",):
        return "crystal"
    if k in ("ice", "icewall"):
        return "icepillar"
    return k


def has_kit_layout(kind: str) -> bool:
    key = kit_layout_key(kind)
    return (KIT_LAYOUTS / f"{key}.json").is_file()


def uses_biome_or_citadel_hero(arena_id: str, kind: str) -> bool:
    """Mirrors ArenaFactory.ResolveStructureArtKey hero-first branches (assume heroes exist in catalog)."""
    kind = (kind or "").strip()
    biome = arena_id or ""
    citadel = biome == "island"
    if kind in ("tree", "bigtree"):
        return True
    if biome == "forest" and kind in ("column", "crystal"):
        return True
    if biome == "sky" and kind in ("column", "crystal", "sky_winch"):
        return True
    if biome == "glacier" and kind in ("glacier_portal", "glacier_buttress", "icepillar"):
        return True
    if biome == "volcano" and kind in ("volcano_portal", "column", "basalt"):
        return True
    if biome == "traps" and kind in ("sanctuary_portal", "column", "sanctuary_brazier", "obelisk"):
        return True
    if citadel and kind in ("tower", "column", "astral_buttress", "statue"):
        return True
    if kind in (
        "statue",
        "sky_winch",
        "sanctuary_brazier",
        "astral_buttress",
        "glacier_portal",
        "glacier_buttress",
        "volcano_portal",
        "sanctuary_portal",
    ):
        return True
    return False


def classify(kind: str, arena_id: str = "") -> dict:
    """Return fidelity classification for an eligible structure kind in an arena."""
    kind = (kind or "").strip()
    factory = factory_assets_for(kind)
    plan_kind = kind
    if kind in ("tree", "bigtree", "statue", "column", "basalt", "icepillar", "crystal", "tower"):
        plan_kind = kind

    # PreferFactory binds Factory Buildings FBX first (even when a Citadel/biome hero mesh stays).
    if has_prefer_factory_resources(kind):
        stem = prefer_factory_stem(kind)
        hero = uses_biome_or_citadel_hero(arena_id, kind)
        return {
            "fidelity": "factory_prefer_runtime",
            "hole_quality": "true_ashlar_factory",
            "art_key_hint": (
                f"hero_mesh+Factory/{stem}" if hero else f"Factory/{stem}"
            ),
            "factory_prefabs_available": factory,
            "runtime_plan": True,
            "kit_layout": has_kit_layout(kind),
            "damage_kit_fbx": has_damage_model(kind) or has_damage_model(plan_kind),
            "prefer_factory": True,
            "notes": (
                "PreferFactory: RuntimeMeshChunker / server layoutFromFactory bind "
                f"{stem} structural ashlar first (DamageKits only on miss)."
            ),
        }

    if uses_biome_or_citadel_hero(arena_id, kind) and has_kit_layout(kind):
        layout_key = kit_layout_key(kind)
        has_fbx = (
            has_damage_model(plan_kind)
            or has_damage_model(kind)
            or has_damage_model(layout_key)
        )
        return {
            "fidelity": "factory_kit_layout_runtime",
            "hole_quality": "true_ashlar_scaled_kit_fbx" if has_fbx else "stage_named_ashlar_aabb",
            "art_key_hint": "hero_mesh+Resources_damage_kit" if has_fbx else "hero_mesh+Resources_kit_layout",
            "factory_prefabs_available": factory,
            "runtime_plan": True,
            "kit_layout": True,
            "damage_kit_fbx": has_fbx,
            "notes": "Citadel/biome hero preserved; RuntimeMeshChunker: PreferFactory miss → DamageKits → KitLayouts.",
        }
    if uses_biome_or_citadel_hero(arena_id, kind) and has_kit_layout("column") and kind in ("column", "basalt"):
        has_fbx = has_damage_model("column") or has_damage_model(kind)
        return {
            "fidelity": "factory_kit_layout_runtime",
            "hole_quality": "true_ashlar_scaled_kit_fbx" if has_fbx else "stage_named_ashlar_aabb",
            "art_key_hint": "hero_mesh+column_damage_kit" if has_fbx else "hero_mesh+column_kit_layout",
            "factory_prefabs_available": factory,
            "runtime_plan": True,
            "kit_layout": True,
            "damage_kit_fbx": has_fbx,
            "notes": "Hero preserved; DamageKits/KitLayouts column drums via PlanKeyFor.",
        }
    if uses_biome_or_citadel_hero(arena_id, kind) and has_runtime_plan(plan_kind):
        return {
            "fidelity": "factory_plan_runtime",
            "hole_quality": "factory_aabb_scaled_blocks",
            "art_key_hint": "hero_mesh+Resources_plan",
            "factory_prefabs_available": factory,
            "runtime_plan": True,
            "notes": "Citadel/biome hero preserved; RuntimeMeshChunker scales plan into bounds.",
        }
    if uses_biome_or_citadel_hero(arena_id, kind) and has_runtime_plan("column") and kind in ("column", "basalt"):
        # glacier/volcano columns without dedicated plan still use column drums
        return {
            "fidelity": "factory_plan_runtime",
            "hole_quality": "factory_aabb_scaled_blocks",
            "art_key_hint": "hero_mesh+column_plan",
            "factory_prefabs_available": factory,
            "runtime_plan": True,
            "notes": "Hero preserved; falls back to column plan key via RuntimeMeshChunker.PlanKeyFor.",
        }
    if kind in AUTHORED_DAMAGE_KINDS and has_damage_model(kind) and not uses_biome_or_citadel_hero(arena_id, kind):
        return {
            "fidelity": "authored_damage_blocks",
            "hole_quality": "true_ashlar_blocks",
            "art_key_hint": f"damage_{kind}" if kind != "wall" else "damage_wing_wall|damage_wall",
            "factory_prefabs_available": factory,
            "runtime_plan": has_runtime_plan(kind),
            "kit_layout": has_kit_layout(kind),
            "notes": "ArenaFactory selects damage_* kit with Damage*/Block_* ashlar.",
        }
    if has_kit_layout(kind):
        has_fbx = has_damage_model(kind)
        return {
            "fidelity": "factory_kit_layout_runtime",
            "hole_quality": "true_ashlar_scaled_kit_fbx" if has_fbx else "stage_named_ashlar_aabb",
            "art_key_hint": "mesh+Resources_damage_kit" if has_fbx else "mesh+Resources_kit_layout",
            "factory_prefabs_available": factory,
            "runtime_plan": True,
            "kit_layout": True,
            "damage_kit_fbx": has_fbx,
            "notes": "RuntimeMeshChunker: DamageKits FBX then KitLayouts into bounds (non-PreferFactory).",
        }
    if has_runtime_plan(kind):
        return {
            "fidelity": "factory_plan_runtime",
            "hole_quality": "factory_aabb_scaled_blocks",
            "art_key_hint": "mesh+Resources_plan",
            "factory_prefabs_available": factory,
            "runtime_plan": True,
            "notes": "RuntimeMeshChunker scales Resources/Destruction/Plans/{kind}.json into bounds.",
        }
    if factory:
        return {
            "fidelity": "factory_prefab_available",
            "hole_quality": "authored_when_prefab_wired",
            "art_key_hint": "legacy_model_or_kind",
            "factory_prefabs_available": factory,
            "runtime_plan": False,
            "notes": "Factory FBX exists but art key does not use it yet.",
        }
    return {
        "fidelity": "runtime_mesh_chunker_fallback",
        "hole_quality": "proxy_cube_cells",
        "art_key_hint": "hero_or_kind_mesh",
        "factory_prefabs_available": [],
        "runtime_plan": False,
        "notes": "Grid proxy fallback — should be rare.",
    }


def should_bind(st: dict, *, bind_trees=True, bind_crystals=True, exclude_kinds=None) -> bool:
    if st.get("fixed"):
        return False
    kind = (st.get("kind") or "").strip()
    exclude = {k.lower() for k in (exclude_kinds or [])}
    if kind.lower() in exclude:
        return False
    if not bind_trees and kind in ("tree", "bigtree"):
        return False
    if not bind_crystals and kind == "crystal":
        return False
    return True


def expand_citadel_layout(arena_id: str, structures: list) -> list:
    """Mirror CitadelLayout.AddObservatoryWings — 12 rim covers + 4 buttresses (Unity-only)."""
    import math

    if arena_id != "island":
        return list(structures)
    pieces = list(structures)
    for direction in range(4):
        for wing in (-1, 0, 1):
            a = direction * math.pi * 0.5 + wing * 0.255
            r = 29.4
            gate = wing == 0
            pieces.append(
                {
                    "id": f"observatory_{direction}_{wing + 1}",
                    "kind": "observatory_gate" if gate else "wing_wall",
                    "shape": "box",
                    "x": math.sin(a) * r,
                    "z": math.cos(a) * r,
                    "ry": a,
                    "w": 6.6 if gate else 6.45,
                    "d": 2.0 if gate else 1.45,
                    "h": 5.5 if gate else 2.75,
                    "hp": 220 if gate else 125,
                    "fixed": False,
                }
            )
    for direction in range(4):
        a = direction * math.pi * 0.5
        r = 4.29
        pieces.append(
            {
                "id": f"citadel_buttress_{direction}",
                "kind": "astral_buttress",
                "shape": "box",
                "x": math.sin(a) * r,
                "z": math.cos(a) * r,
                "ry": a,
                "w": 2.62,
                "d": 2.04,
                "h": 7.05,
                "hp": 185,
                "fixed": False,
            }
        )
    return pieces


def expand_biome_layout(arena_id: str, structures: list) -> list:
    """Mirror BiomeLayout.Add — portals / sky_winch / braziers / glacier buttresses (Unity-only)."""
    import math

    pieces = list(structures)
    if arena_id == "sky":
        for i in range(4):
            a = i * math.pi * 0.5
            vx, vz = math.cos(a), math.sin(a)
            tx, tz = -vz, vx
            w = (vx * 26.6 + tx * 3.64, vz * 26.6 + tz * 3.64)
            pieces.append(
                {
                    "id": f"sky_winch_{i}",
                    "kind": "sky_winch",
                    "shape": "cyl",
                    "x": w[0],
                    "z": w[1],
                    "r": 0.82,
                    "h": 1.95,
                    "hp": 95,
                    "ry": -a + math.pi * 0.5,
                    "fixed": False,
                }
            )
    elif arena_id == "glacier":
        pieces.append(
            {
                "id": "glacier_sanctuary",
                "kind": "glacier_portal",
                "shape": "box",
                "x": -7.1,
                "z": 0,
                "w": 5.3,
                "d": 1.65,
                "h": 7.25,
                "ry": math.pi * 0.5,
                "hp": 360,
                "fixed": False,
            }
        )
        for side, suffix in ((-1, "n"), (1, "s")):
            pieces.append(
                {
                    "id": f"glacier_buttress_{suffix}",
                    "kind": "glacier_buttress",
                    "shape": "box",
                    "x": -7.13,
                    "z": side * 3.52,
                    "w": 1.66,
                    "d": 1.82,
                    "h": 5.2,
                    "ry": math.pi * 0.5,
                    "hp": 165,
                    "fixed": False,
                }
            )
    elif arena_id == "volcano":
        pieces.append(
            {
                "id": "volcano_sanctuary",
                "kind": "volcano_portal",
                "shape": "box",
                "x": 0,
                "z": -20.8,
                "w": 9.9,
                "d": 2.55,
                "h": 12.3,
                "ry": 0,
                "hp": 360,
                "fixed": False,
            }
        )
    elif arena_id == "traps":
        pieces.append(
            {
                "id": "traps_sanctuary",
                "kind": "sanctuary_portal",
                "shape": "box",
                "x": 0,
                "z": -25.2,
                "w": 10.5,
                "d": 2.35,
                "h": 12.8,
                "ry": 0,
                "hp": 360,
                "fixed": False,
            }
        )
        for i in range(4):
            x = -4.8 if i % 2 == 0 else 4.8
            z = -10.8 if i < 2 else 10.8
            pieces.append(
                {
                    "id": f"traps_brazier_{i}",
                    "kind": "sanctuary_brazier",
                    "shape": "cyl",
                    "x": x,
                    "z": z,
                    "r": 0.72,
                    "h": 1.38,
                    "hp": 90,
                    "fixed": False,
                }
            )
    return pieces


def scan_arena(path: Path) -> dict:
    data = json.loads(path.read_text())
    arena_id = data.get("id") or path.stem
    structures = expand_biome_layout(
        arena_id, expand_citadel_layout(arena_id, data.get("structures") or [])
    )
    eligible = []
    skipped = []
    fidelity_counts = {
        "authored_damage_blocks": 0,
        "factory_prefer_runtime": 0,
        "factory_kit_layout_runtime": 0,
        "factory_plan_runtime": 0,
        "factory_prefab_available": 0,
        "runtime_mesh_chunker_fallback": 0,
    }
    for st in structures:
        entry = {
            "id": st.get("id"),
            "kind": st.get("kind"),
            "fixed": bool(st.get("fixed")),
            "hp": st.get("hp"),
        }
        if should_bind(st):
            entry["expected_bind"] = True
            entry["bind_path"] = "StructureDestructibleBootstrap.TryBind / RuntimeMeshChunker|Block_*"
            fid = classify(st.get("kind") or "", arena_id)
            entry.update(fid)
            fidelity_counts[fid["fidelity"]] = fidelity_counts.get(fid["fidelity"], 0) + 1
            eligible.append(entry)
        else:
            entry["expected_bind"] = False
            entry["reason"] = "fixed" if st.get("fixed") else "policy_exclude"
            skipped.append(entry)
    return {
        "arena": arena_id,
        "name": data.get("name"),
        "total": len(structures),
        "eligible": len(eligible),
        "skipped_fixed_or_excluded": len(skipped),
        "fidelity_counts": fidelity_counts,
        "eligible_structures": eligible,
        "skipped_structures": skipped,
        "expected_bound_ratio": (len(eligible) / len(structures)) if structures else 1.0,
    }


def build_report() -> dict:
    arenas = []
    for path in sorted(ARENAS.glob("*.json")):
        # Include traps (sanctuary biome props + authored walls) for full destructibility coverage.
        arenas.append(scan_arena(path))
    total = sum(a["total"] for a in arenas)
    eligible = sum(a["eligible"] for a in arenas)
    skipped = sum(a["skipped_fixed_or_excluded"] for a in arenas)
    fidelity = {
        "authored_damage_blocks": 0,
        "factory_prefer_runtime": 0,
        "factory_kit_layout_runtime": 0,
        "factory_plan_runtime": 0,
        "factory_prefab_available": 0,
        "runtime_mesh_chunker_fallback": 0,
    }
    for a in arenas:
        for k, v in a.get("fidelity_counts", {}).items():
            fidelity[k] = fidelity.get(k, 0) + v
    ashlarish = (
        fidelity["authored_damage_blocks"]
        + fidelity.get("factory_prefer_runtime", 0)
        + fidelity.get("factory_kit_layout_runtime", 0)
        + fidelity["factory_plan_runtime"]
    )
    # True ashlar = authored Damage* bands OR DamageKits FBX Block_* (scaled kit).
    # KitLayouts JSON-only (no FBX) still localize via stage AABBs but are not "true ashlar".
    true_ashlar = 0
    for a in arenas:
        for st in a.get("eligible_structures") or []:
            hq = st.get("hole_quality") or ""
            if hq.startswith("true_ashlar"):
                true_ashlar += 1
    factory_fbx = sorted({p.stem for p in FACTORY.glob("*.fbx")}) if FACTORY.is_dir() else []
    resources_factory = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Factory"
    resources_synced = (
        sorted({p.stem for p in resources_factory.glob("*.fbx")}) if resources_factory.is_dir() else []
    )
    listed_unused = 0
    for a in arenas:
        for st in a.get("eligible_structures") or []:
            prefs = st.get("factory_prefabs_available") or []
            if prefs and st.get("fidelity") != "factory_prefab_available":
                listed_unused += 1
    return {
        "schema": "destruction.structure_coverage.v6",
        "generated_at_utc": datetime.now(timezone.utc).isoformat(),
        "source": "data/arenas/*.json + ArenaFactory + KitLayouts/Plans + Resources/Factory",
        "policy": {
            "bind_temporary": True,
            "bind_trees": True,
            "bind_crystals": True,
            "exclude_kinds": [],
            "skip_fixed": True,
            "notes": "Mirrors StructureDestructionPolicy defaults; temporary icewall cover is runtime-only (not in arena JSON). Runtime bind verified in Unity when licensed.",
        },
        "fidelity_legend": {
            "authored_damage_blocks": "True localized ashlar holes via Damage*/Block_* FBX",
            "factory_prefer_runtime": "PreferFactory Factory Buildings FBX first (full structural ashlar ids)",
            "factory_kit_layout_runtime": "DamageKits FBX / KitLayouts after PreferFactory miss",
            "factory_plan_runtime": "Factory AABB plan scaled into bounds (Resources) — localized holes without ArtCatalog rebuild",
            "factory_prefab_available": "Factory asset ready; not yet used as art key (rare when kits exist)",
            "runtime_mesh_chunker_fallback": "Grid proxy cells (trees/statues)",
        },
        "summary": {
            "arenas": len(arenas),
            "total_structures": total,
            "eligible": eligible,
            "skipped": skipped,
            "all_eligible_expected_destructible": True,
            "runtime_physx_verified": False,
            "fidelity": fidelity,
            # v6: authored Damage* OR DamageKits FBX (hole_quality true_ashlar_*). Was undercounted as authored-only in v5.
            "true_ashlar_eligible_ratio": (true_ashlar / eligible) if eligible else 0.0,
            "true_ashlar_eligible_count": true_ashlar,
            "authored_ashlar_ratio": (fidelity["authored_damage_blocks"] / eligible) if eligible else 0.0,
            "prefer_factory_ratio": (fidelity.get("factory_prefer_runtime", 0) / eligible) if eligible else 0.0,
            "dense_ashlar_ratio": (
                (fidelity["authored_damage_blocks"] + fidelity.get("factory_prefer_runtime", 0)) / eligible
            )
            if eligible
            else 0.0,
            "localized_plan_or_ashlar_ratio": (ashlarish / eligible) if eligible else 0.0,
            "chunker_fallback_ratio": (fidelity["runtime_mesh_chunker_fallback"] / eligible) if eligible else 0.0,
            "factory_buildings_generated": len(factory_fbx),
            "factory_resources_synced": len(resources_synced),
            # Count of eligible structures that *list* a Factory stem in metadata while already
            # classified as authored_damage_blocks or factory_prefer_runtime — NOT 259 missing FBX
            # to wire. factory_prefab_available fidelity class stays 0 by design when PreferFactory binds.
            "factory_assets_listed_unused": listed_unused,
            "note_factory_assets_listed_unused": (
                "Metadata dual-path count only (hero art + Factory ashlar already bound). "
                "Do not treat this as unwired Factory FBX inventory."
            ),
            "note_factory_prefab_available_zero": (
                "PreferFactory kinds classify as factory_prefer_runtime when Resources/Factory stem exists; "
                "other kits stay factory_kit_layout_runtime. Citadel/biome heroes keep art keys while ashlar binds Factory."
            ),
        },
        "arenas": arenas,
    }


def main(argv=None) -> int:
    p = argparse.ArgumentParser()
    p.add_argument("--out", type=Path, default=OUT)
    args = p.parse_args(argv)
    report = build_report()
    args.out.parent.mkdir(parents=True, exist_ok=True)
    args.out.write_text(json.dumps(report, indent=2) + "\n")
    print(
        json.dumps(
            {
                "ok": True,
                "out": str(args.out),
                "arenas": report["summary"]["arenas"],
                "eligible": report["summary"]["eligible"],
                "total": report["summary"]["total_structures"],
                "fidelity": report["summary"]["fidelity"],
            }
        )
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
