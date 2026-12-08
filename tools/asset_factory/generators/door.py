"""Timber door leaf + stone frame — weakly hinged, non-structural leaf."""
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


def plan_door(*, seed: int = 5, width: float = 1.1, height: float = 2.2, thickness: float = 0.12, profile: dict | None = None) -> dict:
    profile = profile or load_profile()
    rng = random.Random(seed)
    chunks = []
    cid = 0

    def add(**kw):
        nonlocal cid
        kw["id"] = f"door_{seed:08x}_{cid:04d}"
        kw["name"] = f"Block_Damage_{cid:03d}"
        chunks.append(kw)
        cid += 1

    # Frame
    for role, center, size, anchored in (
        ("foundation", [0, 0, 0.06], [width + 0.24, 0.18, 0.12], True),
        ("beam_primary", [0, 0, height + 0.06], [width + 0.24, 0.18, 0.12], False),
        ("pillar", [-(width * 0.5 + 0.08), 0, height * 0.5], [0.16, 0.18, height], True),
        ("pillar", [width * 0.5 + 0.08, 0, height * 0.5], [0.16, 0.18, height], True),
    ):
        add(
            role=role,
            structural=True,
            material="CitadelTrim",
            level=2,
            center=[round(c, 4) for c in center],
            size=size,
            bevel=0.015,
            strength=1.0,
            density=1800.0,
            anchored=anchored,
        )

    # Door leaf panels (vertical planks)
    x = -width * 0.5 + 0.08
    while x < width * 0.5 - 0.05:
        w = min(0.22, width * 0.5 - x)
        add(
            role="door",
            structural=False,
            material="Timber",
            level=3,
            center=[round(x + w * 0.5, 4), round(-thickness * 0.1, 4), round(height * 0.5, 4)],
            size=[round(w - 0.01, 4), thickness, round(height - 0.2, 4)],
            bevel=0.01,
            strength=0.4 + rng.uniform(0, 0.1),
            density=650.0,
            anchored=False,
            fiber="vertical",
        )
        x += w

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
                hinge = "door" in (a["role"], b["role"])
                bonds.append(
                    {
                        "a": a["id"],
                        "b": b["id"],
                        "kind": "hinge" if hinge else "contact",
                        "strength": 0.3 if hinge else 0.9,
                        "area": 0.04,
                    }
                )

    params = {"type": "door", "seed": seed, "width": width, "height": height, "thickness": thickness, "profile": profile.get("id", "citadel")}
    digest = hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16]
    return {
        "schema_version": 1,
        "schema": SCHEMA,
        "generator": "door",
        "generator_version": GENERATOR_VERSION,
        "params": params,
        "input_hash": digest,
        "chunks": chunks,
        "bonds": bonds,
        "anchors": [c["id"] for c in chunks if c.get("anchored")],
        "materials": ["Timber", "CitadelTrim", "BrokenInterior"],
    }


def build_blender(plan: dict, out_fbx: Path, out_manifest: Path):
    import bpy
    from models import Mesh, make_materials
    import json

    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats = make_materials()
    for alias, src in [("Timber", "Wood"), ("CitadelTrim", "StoneLight"), ("BrokenInterior", "Bark")]:
        mats[alias] = mats[src].copy()
        mats[alias].name = alias
    root = bpy.data.objects.new("DestructibleRoot", None)
    bpy.context.collection.objects.link(root)
    module = bpy.data.objects.new("Module_Door", None)
    bpy.context.collection.objects.link(module)
    module.parent = root
    for ch in plan["chunks"]:
        m = Mesh(ch["name"])
        m.block(tuple(ch["center"]), tuple(ch["size"]), ch["material"], ch.get("bevel", 0.01))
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
