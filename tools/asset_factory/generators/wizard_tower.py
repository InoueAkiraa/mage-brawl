"""Composable wizard tower — reuses ashlar wall courses + pillar drums + timber floors/roof."""
from __future__ import annotations
import hashlib
import math
import random
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "art_pipeline"))
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from art_style.load_profile import load as load_profile

GENERATOR_VERSION = 2
SCHEMA = "destruction.manifest.v1"


def plan_tower(
    *,
    seed: int = 99,
    floors: int = 3,
    outer_radius: float = 2.4,
    floor_height: float = 3.0,
    wall_thickness: float = 0.55,
    profile: dict | None = None,
) -> dict:
    profile = profile or load_profile()
    rng = random.Random(seed)
    chunks = []
    cid = 0
    gap = float(profile.get("mortar_gap_m", 0.018))
    bevel = float(profile.get("bevel_m", 0.035))
    segments = 12
    player_clear = 2.1  # interior circulation

    def add(chunk):
        nonlocal cid
        chunk["id"] = f"tower_{seed:08x}_{cid:04d}"
        chunk["name"] = f"Block_Damage_{cid:03d}"
        chunks.append(chunk)
        cid += 1

    # Foundation ring
    for i in range(segments):
        a0 = (i / segments) * math.tau
        a1 = ((i + 1) / segments) * math.tau
        am = (a0 + a1) * 0.5
        r = outer_radius - wall_thickness * 0.5
        cx, cy = math.cos(am) * r, math.sin(am) * r
        chord = 2 * outer_radius * math.sin(math.pi / segments)
        add(
            {
                "role": "foundation",
                "structural": True,
                "material": "CitadelRecess",
                "level": 1,
                "center": [round(cx, 4), round(cy, 4), 0.28],
                "size": [round(chord * 0.92, 4), round(wall_thickness, 4), 0.55],
                "bevel": bevel,
                "strength": 1.45,
                "density": 2200.0,
                "anchored": True,
                "yaw": am,
            }
        )

    # Per floor: wall ring + floor planks + door/window openings (skip some segments)
    for fl in range(floors):
        z0 = 0.55 + fl * floor_height
        door_seg = (fl * 3 + seed) % segments
        win_seg = (door_seg + segments // 2) % segments
        courses = max(4, int(round((floor_height - 0.35) / 0.38)))
        pitch = (floor_height - 0.35) / courses
        for row in range(courses):
            z = z0 + pitch * (row + 0.5)
            for i in range(segments):
                if fl == 0 and row < 3 and i == door_seg:
                    continue  # doorway
                if row in (2, 3) and i == win_seg:
                    continue  # window
                a0 = (i / segments) * math.tau
                am = a0 + math.pi / segments
                r = outer_radius - wall_thickness * 0.5 + rng.uniform(-0.01, 0.01)
                cx, cy = math.cos(am) * r, math.sin(am) * r
                # Slightly oversized chord so neighboring ashlar overlaps and closes the ring.
                chord = 2 * outer_radius * math.sin(math.pi / segments) * 1.12
                role = "structural_wall" if i % 3 != 1 else "infill_wall"
                add(
                    {
                        "role": role,
                        "structural": role == "structural_wall",
                        "material": "CitadelAshlar" if row % 2 == 0 else "CitadelTrim",
                        "level": 3,
                        "center": [round(cx, 4), round(cy, 4), round(z, 4)],
                        # Tangential width, radial thickness, course height — Mesh.block angle orients.
                        "size": [
                            round(max(0.32, chord - gap * 0.35), 4),
                            round(wall_thickness + rng.uniform(-0.015, 0.03), 4),
                            round(pitch - gap, 4),
                        ],
                        "bevel": bevel,
                        "strength": 1.05 if role == "structural_wall" else 0.7,
                        "density": 2200.0,
                        "anchored": False,
                        "yaw": am + math.pi / 2,
                        "floor": fl,
                    }
                )
        # Interior floor (timber) — playable disk with hole margin
        if fl > 0 or True:
            fz = z0 + 0.08
            for ix in range(-2, 3):
                for iy in range(-2, 3):
                    if ix * ix + iy * iy > 5:
                        continue
                    px, py = ix * 0.85, iy * 0.85
                    if math.hypot(px, py) > outer_radius - wall_thickness - 0.15:
                        continue
                    add(
                        {
                            "role": "floor",
                            "structural": True,
                            "material": "Timber",
                            "level": 2,
                            "center": [round(px, 4), round(py, 4), round(fz, 4)],
                            "size": [0.82, 0.82, 0.12],
                            "bevel": 0.015,
                            "strength": 0.9,
                            "density": 650.0,
                            "anchored": False,
                            "floor": fl,
                        }
                    )
        # Central support pillar drums
        for d in range(3):
            add(
                {
                    "role": "pillar",
                    "structural": True,
                    "material": "CitadelRecess",
                    "level": 2,
                    "center": [0.0, 0.0, round(z0 + 0.4 + d * 0.85, 4)],
                    "size": [0.55, 0.55, 0.8],
                    "bevel": 0.04,
                    "strength": 1.2,
                    "density": 2200.0,
                    "anchored": fl == 0 and d == 0,
                    "floor": fl,
                }
            )

    # Roof — conical wedges
    roof_z = 0.55 + floors * floor_height
    for i in range(segments):
        am = (i + 0.5) / segments * math.tau
        r = outer_radius * 0.55
        cx, cy = math.cos(am) * r, math.sin(am) * r
        add(
            {
                "role": "roof",
                "structural": False,
                "material": "CitadelTrim",
                "level": 3,
                "center": [round(cx, 4), round(cy, 4), round(roof_z + 0.6, 4)],
                "size": [0.95, 0.55, 0.9],
                "bevel": 0.03,
                "strength": 0.55,
                "density": 1800.0,
                "anchored": False,
                "yaw": am,
            }
        )

    # Bonds via proximity
    bonds = []
    for i, a in enumerate(chunks):
        for j in range(i + 1, len(chunks)):
            b = chunks[j]
            ax, ay, az = a["center"]
            bx, by, bz = b["center"]
            sx = (a["size"][0] + b["size"][0]) * 0.5 + 0.06
            sy = (a["size"][1] + b["size"][1]) * 0.5 + 0.06
            sz = (a["size"][2] + b["size"][2]) * 0.5 + 0.06
            if abs(ax - bx) <= sx and abs(ay - by) <= sy and abs(az - bz) <= sz:
                area = min(a["size"][0], b["size"][0]) * min(a["size"][1], b["size"][1]) * 0.35
                bonds.append(
                    {
                        "a": a["id"],
                        "b": b["id"],
                        "kind": "contact",
                        "strength": 0.85 * min(a["strength"], b["strength"]),
                        "area": round(max(0.01, area), 4),
                    }
                )

    params = {
        "type": "wizard_tower",
        "seed": seed,
        "floors": floors,
        "outer_radius": outer_radius,
        "floor_height": floor_height,
        "wall_thickness": wall_thickness,
        "interior_clear_m": player_clear,
        "profile": profile.get("id", "citadel"),
    }
    digest = hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16]
    return {
        "schema_version": 1,
        "schema": SCHEMA,
        "generator": "wizard_tower",
        "generator_version": GENERATOR_VERSION,
        "params": params,
        "input_hash": digest,
        "chunks": chunks,
        "bonds": bonds,
        "anchors": [c["id"] for c in chunks if c.get("anchored")],
        "materials": ["CitadelAshlar", "CitadelRecess", "CitadelTrim", "Timber", "BrokenInterior"],
    }


def build_blender(plan: dict, out_fbx: Path, out_manifest: Path):
    import bpy
    from models import Mesh, make_materials
    import json

    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats = make_materials()
    for alias, src in [
        ("CitadelAshlar", "Sandstone"),
        ("CitadelTrim", "StoneLight"),
        ("CitadelRecess", "StoneDark"),
        ("Timber", "Wood"),
        ("BrokenInterior", "StoneDark"),
    ]:
        mats[alias] = mats[src].copy()
        mats[alias].name = alias
    root = bpy.data.objects.new("DestructibleRoot", None)
    bpy.context.collection.objects.link(root)
    module = bpy.data.objects.new("Module_WizardTower", None)
    bpy.context.collection.objects.link(module)
    module.parent = root
    for ch in plan["chunks"]:
        m = Mesh(ch["name"])
        angle = float(ch["yaw"]) if "yaw" in ch else 0.0
        m.block(tuple(ch["center"]), tuple(ch["size"]), ch["material"], ch.get("bevel", 0.03), angle=angle)
        ob = m.obj(mats)
        ob.parent = module
        ob["chunk_id"] = ch["id"]
        ob["role"] = ch["role"]
        ob["floor"] = ch.get("floor", -1)
    out_fbx = Path(out_fbx)
    out_fbx.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(out_fbx),
        object_types={"MESH", "EMPTY"},
        axis_forward="-Z",
        axis_up="Y",
        apply_unit_scale=True,
        add_leaf_bones=False,
        bake_anim=False,
    )
    Path(out_manifest).write_text(json.dumps(plan, indent=2) + "\n", encoding="utf-8")
    return {"fbx": str(out_fbx), "chunks": len(plan["chunks"]), "bonds": len(plan["bonds"])}
