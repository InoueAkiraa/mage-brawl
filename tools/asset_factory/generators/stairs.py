"""Stone stair flight — stacked treads/risers with side stringers (navigable + destructible)."""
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


def plan_stairs(
    *,
    seed: int = 14,
    steps: int = 12,
    tread: float = 0.3,
    rise: float = 0.16,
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
        z_base = rise * i
        x = tread * (i + 0.5)
        # riser face
        add(
            role="foundation" if i == 0 else "wall",
            structural=True,
            material="CitadelRecess" if i % 2 else "CitadelTrim",
            level=3,
            center=[round(x - tread * 0.42, 4), 0.0, round(z_base + rise * 0.45, 4)],
            size=[round(0.08 + rng.uniform(-0.01, 0.01), 4), round(width * 0.98, 4), round(rise * 0.9, 4)],
            bevel=bevel * 0.5,
            strength=1.1,
            density=2200.0,
            anchored=i == 0,
        )
        # tread plate (split into 2 width-wise for localized holes)
        for half in (-1.0, 1.0):
            add(
                role="floor",
                structural=True,
                material="CitadelAshlar" if i % 2 == 0 else "CitadelTrim",
                level=3,
                center=[
                    round(x, 4),
                    round(half * width * 0.25, 4),
                    round(z_base + rise - 0.03, 4),
                ],
                size=[
                    round(tread - 0.02 + rng.uniform(-0.008, 0.008), 4),
                    round(width * 0.48, 4),
                    0.06,
                ],
                bevel=bevel * 0.4,
                strength=1.0,
                density=2100.0,
                anchored=False,
            )

    # Segmented stringers (3 pieces per side)
    length = steps * tread
    height = steps * rise
    segs = 3
    for side in (-1.0, 1.0):
        for s in range(segs):
            t0 = s / segs
            t1 = (s + 1) / segs
            cx = length * (t0 + t1) * 0.5
            cz = height * (t0 + t1) * 0.45
            add(
                role="beam_primary",
                structural=True,
                material="CitadelRecess",
                level=2,
                center=[round(cx, 4), round(side * (width * 0.5 + 0.08), 4), round(cz, 4)],
                size=[round(length / segs * 1.02, 4), 0.12, round(height * 0.55 / segs + height * 0.2, 4)],
                bevel=0.015,
                strength=1.25,
                density=2200.0,
                anchored=s == 0,
            )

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
                bonds.append(
                    {
                        "a": a["id"],
                        "b": b["id"],
                        "kind": "contact",
                        "strength": 0.9 * min(a["strength"], b["strength"]),
                        "area": 0.05,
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
