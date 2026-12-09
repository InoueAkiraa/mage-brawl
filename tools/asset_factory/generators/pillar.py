"""Stone pillar — stacked drums for progressive base failure / toppling demos."""
from __future__ import annotations
import hashlib
import random
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "art_pipeline"))
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from art_style.load_profile import load as load_profile

GENERATOR_VERSION = 3
SCHEMA = "destruction.manifest.v1"


def plan_pillar(
    *,
    seed: int = 11,
    height: float = 4.2,
    radius: float = 0.38,
    drums: int = 10,
    wedges: int = 6,
    profile: dict | None = None,
) -> dict:
    """Wedge ashlar drums — Lab C/E can punch localized pier holes (not whole-drum vaporize)."""
    import math

    profile = profile or load_profile()
    rng = random.Random(seed)
    chunks = []
    cid = 0
    pitch = height / drums
    # Anchored plinth pad + corner feet for asymmetric tip (suite D).
    chunks.append(
        {
            "id": f"pillar_{seed:08x}_{cid:04d}",
            "name": f"Block_Damage_{cid:03d}",
            "role": "foundation",
            "structural": True,
            "material": "CitadelRecess",
            "level": 2,
            "center": [0.0, 0.0, 0.1],
            "size": [round(radius * 2.6, 4), round(radius * 2.6, 4), 0.2],
            "bevel": 0.04,
            "strength": 1.45,
            "density": 2200.0,
            "anchored": True,
        }
    )
    cid += 1
    for sx, sy in ((-1.0, -1.0), (-1.0, 1.0), (1.0, -1.0), (1.0, 1.0)):
        chunks.append(
            {
                "id": f"pillar_{seed:08x}_{cid:04d}",
                "name": f"Block_Damage_{cid:03d}",
                "role": "foundation",
                "structural": True,
                "material": "CitadelRecess",
                "level": 2,
                "center": [round(sx * radius * 0.95, 4), round(sy * radius * 0.95, 4), 0.1],
                "size": [round(radius * 0.7, 4), round(radius * 0.7, 4), 0.16],
                "bevel": 0.03,
                "strength": 1.4,
                "density": 2200.0,
                "anchored": True,
            }
        )
        cid += 1
    for i in range(drums):
        z = pitch * (i + 0.5)
        r = radius * (1.0 + rng.uniform(-0.03, 0.03))
        if i == 0:
            role, strength, anchored = "foundation", 1.35, True
            r *= 1.12
        elif i == drums - 1:
            role, strength, anchored = "capital", 0.85, False
            r *= 1.08
        else:
            role, strength, anchored = "pillar", 1.05, False
        for wi in range(wedges):
            ang = (wi + 0.5) * (2.0 * math.pi / wedges) + rng.uniform(-0.03, 0.03)
            ox = r * 0.5 * math.cos(ang)
            oy = r * 0.5 * math.sin(ang)
            chunks.append(
                {
                    "id": f"pillar_{seed:08x}_{cid:04d}",
                    "name": f"Block_Damage_{cid:03d}",
                    "role": role,
                    "structural": True,
                    "material": "CitadelAshlar" if (i + wi) % 2 == 0 else "CitadelRecess",
                    "level": 2,
                    "center": [round(ox, 4), round(oy, 4), round(z, 4)],
                    "size": [round(r * 0.95, 4), round(r * 0.78, 4), round(pitch - 0.02, 4)],
                    "bevel": 0.03,
                    "strength": strength,
                    "density": 2200.0,
                    "anchored": anchored,
                }
            )
            cid += 1
    # Capital ring shards for successive hits.
    for wi in range(wedges):
        ang = (wi + 0.5) * (2.0 * math.pi / wedges)
        chunks.append(
            {
                "id": f"pillar_{seed:08x}_{cid:04d}",
                "name": f"Block_Damage_{cid:03d}",
                "role": "capital",
                "structural": True,
                "material": "CitadelAshlar",
                "level": 2,
                "center": [
                    round(radius * 0.85 * math.cos(ang), 4),
                    round(radius * 0.85 * math.sin(ang), 4),
                    round(height + 0.08, 4),
                ],
                "size": [round(radius * 0.55, 4), round(radius * 0.45, 4), 0.14],
                "bevel": 0.025,
                "strength": 0.75,
                "density": 2100.0,
                "anchored": False,
            }
        )
        cid += 1
    bonds = []
    for i, a in enumerate(chunks):
        for j in range(i + 1, len(chunks)):
            b = chunks[j]
            ax, ay, az = a["center"]
            bx, by, bz = b["center"]
            sx = (a["size"][0] + b["size"][0]) * 0.5 + 0.08
            sy = (a["size"][1] + b["size"][1]) * 0.5 + 0.08
            sz = (a["size"][2] + b["size"][2]) * 0.5 + 0.08
            if abs(ax - bx) <= sx and abs(ay - by) <= sy and abs(az - bz) <= sz:
                area = min(a["size"][0], b["size"][0]) * min(a["size"][1], b["size"][1]) * 0.25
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
        "type": "pillar",
        "seed": seed,
        "height": height,
        "radius": radius,
        "drums": drums,
        "wedges": wedges,
        "profile": profile.get("id", "citadel"),
    }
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
