"""Stone stair flight — stacked treads/risers with side stringers (navigable + destructible)."""
from __future__ import annotations
import hashlib
import random
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "art_pipeline"))
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from art_style.load_profile import load as load_profile

GENERATOR_VERSION = 1
SCHEMA = "destruction.manifest.v1"


def plan_stairs(
    *,
    seed: int = 14,
    steps: int = 10,
    tread: float = 0.32,
    rise: float = 0.18,
    width: float = 1.4,
    profile: dict | None = None,
) -> dict:
    profile = profile or load_profile()
    rng = random.Random(seed)
    chunks = []
    cid = 0
    bevel = float(profile.get("bevel_m", 0.03))

    def add(**kw):
        nonlocal cid
        kw["id"] = f"stairs_{seed:08x}_{cid:04d}"
        kw["name"] = f"Block_Damage_{cid:03d}"
        chunks.append(kw)
        cid += 1

    for i in range(steps):
        z = rise * (i + 0.5)
        x = tread * (i + 0.5)
        add(
            role="foundation" if i == 0 else "floor",
            structural=True,
            material="CitadelAshlar" if i % 2 == 0 else "CitadelTrim",
            level=3,
            center=[round(x, 4), 0.0, round(z, 4)],
            size=[round(tread - 0.02 + rng.uniform(-0.01, 0.01), 4), round(width, 4), round(rise - 0.01, 4)],
            bevel=bevel,
            strength=1.05,
            density=2200.0,
            anchored=i == 0,
        )

    # Stringers
    length = steps * tread
    height = steps * rise
    for side in (-1, 1):
        add(
            role="beam_primary",
            structural=True,
            material="CitadelRecess",
            level=2,
            center=[round(length * 0.5, 4), round(side * (width * 0.5 + 0.08), 4), round(height * 0.45, 4)],
            size=[round(length, 4), 0.14, round(height * 0.9, 4)],
            bevel=0.02,
            strength=1.2,
            density=2200.0,
            anchored=True,
        )

    bonds = []
    for i, a in enumerate(chunks):
        for j in range(i + 1, len(chunks)):
            b = chunks[j]
            ax, ay, az = a["center"]
            bx, by, bz = b["center"]
            sx = (a["size"][0] + b["size"][0]) * 0.5 + 0.05
            sy = (a["size"][1] + b["size"][1]) * 0.5 + 0.05
            sz = (a["size"][2] + b["size"][2]) * 0.5 + 0.05
            if abs(ax - bx) <= sx and abs(ay - by) <= sy and abs(az - bz) <= sz:
                bonds.append(
                    {
                        "a": a["id"],
                        "b": b["id"],
                        "kind": "contact",
                        "strength": 0.9 * min(a["strength"], b["strength"]),
                        "area": 0.06,
                    }
                )

    params = {
        "type": "stairs",
        "seed": seed,
        "steps": steps,
        "tread": tread,
        "rise": rise,
        "width": width,
        "profile": profile.get("id", "citadel"),
    }
    digest = hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16]
    return {
        "schema_version": 1,
        "schema": SCHEMA,
        "generator": "stairs",
        "generator_version": GENERATOR_VERSION,
        "params": params,
        "input_hash": digest,
        "chunks": chunks,
        "bonds": bonds,
        "anchors": [c["id"] for c in chunks if c.get("anchored")],
        "materials": ["CitadelAshlar", "CitadelTrim", "CitadelRecess", "BrokenInterior"],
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
    module = bpy.data.objects.new("Module_Stairs", None)
    bpy.context.collection.objects.link(module)
    module.parent = root
    for ch in plan["chunks"]:
        m = Mesh(ch["name"])
        m.block(tuple(ch["center"]), tuple(ch["size"]), ch["material"], ch.get("bevel", 0.03))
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
