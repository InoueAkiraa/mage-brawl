"""Fortified curtain wall / muralha — thick ashlar courses with buttresses and walkway."""
from __future__ import annotations
import hashlib
import random
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "art_pipeline"))
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from art_style.load_profile import load as load_profile

GENERATOR_VERSION = 2
SCHEMA = "destruction.manifest.v1"


def plan_wall(
    *,
    seed: int = 77,
    length: float = 10.0,
    height: float = 4.5,
    thickness: float = 0.9,
    profile: dict | None = None,
) -> dict:
    profile = profile or load_profile()
    rng = random.Random(seed)
    chunks = []
    cid = 0
    gap = float(profile.get("mortar_gap_m", 0.018))
    bevel = float(profile.get("bevel_m", 0.04))
    course = 0.42
    rows = max(5, int(round(height / course)))
    pitch = height / rows

    def add(**kw):
        nonlocal cid
        kw["id"] = f"curtain_{seed:08x}_{cid:04d}"
        kw["name"] = f"Block_Damage_{cid:03d}"
        chunks.append(kw)
        cid += 1

    irr = float(profile.get("ashlar_irregularity", 0.02))
    for row in range(rows):
        stagger = (row % 2) * rng.uniform(0.28, 0.42)
        x = -length * 0.5 + stagger
        while x < length * 0.5 - 0.05:
            rem = length * 0.5 - x
            w = min(rem, rng.uniform(0.5, 1.05))
            if rem - w < 0.35:
                w = rem
            role = "foundation" if row == 0 else ("coping" if row >= rows - 1 else "structural_wall")
            add(
                role=role,
                structural=True,
                material="CitadelRecess" if row == 0 else ("CitadelTrim" if role == "coping" else "CitadelAshlar"),
                level=2 if row == 0 else 3,
                center=[
                    round(x + w * 0.5 + rng.uniform(-irr, irr), 4),
                    round(rng.uniform(-irr, irr), 4),
                    round(pitch * (row + 0.5) + rng.uniform(-irr * 0.5, irr * 0.5), 4),
                ],
                size=[round(w - gap, 4), round(thickness + rng.uniform(-0.04, 0.04), 4), round(pitch - gap, 4)],
                bevel=bevel * (0.7 if rng.random() < 0.1 else 1.0),
                strength=1.4 if row == 0 else 1.1,
                density=2200.0,
                anchored=row == 0,
            )
            x += w

    # Buttresses every ~2.5m
    bx = -length * 0.4
    while bx < length * 0.4:
        for tier in range(3):
            add(
                role="pillar",
                structural=True,
                material="CitadelRecess",
                level=2,
                center=[round(bx, 4), round(thickness * 0.55, 4), round(0.7 + tier * 1.1, 4)],
                size=[0.7, 0.55, 1.0],
                bevel=bevel,
                strength=1.25,
                density=2200.0,
                anchored=tier == 0,
            )
        bx += 2.5

    # Walkway slabs on top inside
    wx = -length * 0.45
    while wx < length * 0.45:
        add(
            role="floor",
            structural=True,
            material="CitadelTrim",
            level=2,
            center=[round(wx + 0.4, 4), round(-thickness * 0.15, 4), round(height - 0.15, 4)],
            size=[0.75, thickness * 0.55, 0.14],
            bevel=0.02,
            strength=0.9,
            density=2000.0,
            anchored=False,
        )
        wx += 0.8

    bonds = []
    for i, a in enumerate(chunks):
        for j in range(i + 1, len(chunks)):
            b = chunks[j]
            ax, ay, az = a["center"]
            bx_, by, bz = b["center"]
            sx = (a["size"][0] + b["size"][0]) * 0.5 + 0.06
            sy = (a["size"][1] + b["size"][1]) * 0.5 + 0.06
            sz = (a["size"][2] + b["size"][2]) * 0.5 + 0.06
            if abs(ax - bx_) <= sx and abs(ay - by) <= sy and abs(az - bz) <= sz:
                area = min(a["size"][0], b["size"][0]) * min(a["size"][1], b["size"][1]) * 0.4
                bonds.append(
                    {
                        "a": a["id"],
                        "b": b["id"],
                        "kind": "contact",
                        "strength": 0.95 * min(a["strength"], b["strength"]),
                        "area": round(max(0.01, area), 4),
                    }
                )

    params = {
        "type": "curtain_wall",
        "seed": seed,
        "length": length,
        "height": height,
        "thickness": thickness,
        "profile": profile.get("id", "citadel"),
    }
    digest = hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16]
    return {
        "schema_version": 1,
        "schema": SCHEMA,
        "generator": "curtain_wall",
        "generator_version": GENERATOR_VERSION,
        "params": params,
        "input_hash": digest,
        "chunks": chunks,
        "bonds": bonds,
        "anchors": [c["id"] for c in chunks if c.get("anchored")],
        "materials": ["CitadelAshlar", "CitadelRecess", "CitadelTrim", "BrokenInterior"],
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
        ("BrokenInterior", "StoneDark"),
    ]:
        mats[alias] = mats[src].copy()
        mats[alias].name = alias
    root = bpy.data.objects.new("DestructibleRoot", None)
    bpy.context.collection.objects.link(root)
    module = bpy.data.objects.new("Module_CurtainWall", None)
    bpy.context.collection.objects.link(module)
    module.parent = root
    for ch in plan["chunks"]:
        m = Mesh(ch["name"])
        m.block(tuple(ch["center"]), tuple(ch["size"]), ch["material"], ch.get("bevel", 0.04))
        ob = m.obj(mats)
        ob.parent = module
        ob["chunk_id"] = ch["id"]
        ob["role"] = ch["role"]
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
