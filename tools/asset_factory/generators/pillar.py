"""Stone pillar — stacked drums for progressive base failure / toppling demos."""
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


def plan_pillar(
    *,
    seed: int = 11,
    height: float = 4.2,
    radius: float = 0.38,
    drums: int = 7,
    profile: dict | None = None,
) -> dict:
    profile = profile or load_profile()
    rng = random.Random(seed)
    chunks = []
    pitch = height / drums
    for i in range(drums):
        z = pitch * (i + 0.5)
        r = radius * (1.0 + rng.uniform(-0.03, 0.03))
        if i == 0:
            role, strength, anchored = "foundation", 1.4, True
            r *= 1.15
        elif i == drums - 1:
            role, strength, anchored = "capital", 0.85, False
            r *= 1.08
        else:
            role, strength, anchored = "pillar", 1.05, False
        chunks.append(
            {
                "id": f"pillar_{seed:08x}_{i:04d}",
                "name": f"Block_Damage_{i:03d}",
                "role": role,
                "structural": True,
                "material": "CitadelAshlar" if i % 2 == 0 else "CitadelRecess",
                "level": 2,
                "center": [0.0, 0.0, round(z, 4)],
                "size": [round(r * 2, 4), round(r * 2, 4), round(pitch - 0.02, 4)],
                "bevel": 0.04,
                "strength": strength,
                "density": 2200.0,
                "anchored": anchored,
            }
        )
    bonds = []
    for i in range(len(chunks) - 1):
        a, b = chunks[i], chunks[i + 1]
        area = min(a["size"][0], b["size"][0]) * min(a["size"][1], b["size"][1]) * 0.25
        bonds.append(
            {
                "a": a["id"],
                "b": b["id"],
                "kind": "vertical",
                "strength": 0.95 * min(a["strength"], b["strength"]),
                "area": round(area, 4),
            }
        )
    params = {"type": "pillar", "seed": seed, "height": height, "radius": radius, "drums": drums, "profile": profile.get("id", "citadel")}
    digest = hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16]
    return {
        "schema_version": 1,
        "schema": SCHEMA,
        "generator": "pillar",
        "generator_version": GENERATOR_VERSION,
        "params": params,
        "input_hash": digest,
        "chunks": chunks,
        "bonds": bonds,
        "anchors": [c["id"] for c in chunks if c.get("anchored")],
        "materials": ["CitadelAshlar", "CitadelRecess", "BrokenInterior"],
    }


def build_blender(plan: dict, out_fbx: Path, out_manifest: Path):
    import bpy
    from models import Mesh, make_materials
    import json

    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats = make_materials()
    for alias, src in [("CitadelAshlar", "Sandstone"), ("CitadelRecess", "StoneDark"), ("BrokenInterior", "StoneDark")]:
        mats[alias] = mats[src].copy()
        mats[alias].name = alias
    root = bpy.data.objects.new("DestructibleRoot", None)
    bpy.context.collection.objects.link(root)
    module = bpy.data.objects.new("Module_Pillar", None)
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
