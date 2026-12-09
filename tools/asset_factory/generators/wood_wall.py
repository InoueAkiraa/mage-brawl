"""Procedural thick timber wall — elongated fiber-aligned chunks (ART_BIBLE wood)."""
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
    seed: int = 7,
    width: float = 3.6,
    height: float = 2.6,
    thickness: float = 0.28,
    profile: dict | None = None,
) -> dict:
    """Stacked timber courses — Lab G fire can burn a localized board hole (not whole studs)."""
    profile = profile or load_profile()
    rng = random.Random(seed)
    gap = 0.012
    chunks = []
    cid = 0
    board_w = 0.26
    courses = 5
    pitch = (height - 0.2) / courses
    # Bottom sill
    chunks.append(
        {
            "id": f"wood_{seed:08x}_{cid:04d}",
            "name": f"Block_Damage_{cid:03d}",
            "role": "foundation",
            "structural": True,
            "material": "Bark",
            "level": 2,
            "center": [0.0, 0.0, 0.06],
            "size": [round(width - 0.04, 4), round(thickness + 0.04, 4), 0.12],
            "bevel": 0.015,
            "strength": 1.1,
            "density": 700.0,
            "anchored": True,
            "fiber": "horizontal",
        }
    )
    cid += 1
    for course in range(courses):
        z = 0.18 + pitch * (course + 0.5)
        x = -width * 0.5
        col = 0
        while x < width * 0.5 - 0.05:
            remaining = width * 0.5 - x
            w = min(remaining, board_w + rng.uniform(-0.03, 0.05))
            if remaining - w < 0.14:
                w = remaining
            cx = x + w * 0.5
            structural = col % 4 != 2
            chunks.append(
                {
                    "id": f"wood_{seed:08x}_{cid:04d}",
                    "name": f"Block_Damage_{cid:03d}",
                    "role": "structural_wall" if structural else "infill_wall",
                    "structural": structural,
                    "material": "Timber",
                    "level": 3,
                    "center": [round(cx, 4), 0.0, round(z, 4)],
                    "size": [round(w - gap, 4), round(thickness, 4), round(pitch - 0.03, 4)],
                    "bevel": 0.018,
                    "strength": 0.82 if structural else 0.55,
                    "density": 650.0,
                    "anchored": False,
                    "fiber": "vertical",
                }
            )
            cid += 1
            col += 1
            x += w
    # Top plate
    chunks.append(
        {
            "id": f"wood_{seed:08x}_{cid:04d}",
            "name": f"Block_Damage_{cid:03d}",
            "role": "beam_primary",
            "structural": True,
            "material": "Bark",
            "level": 2,
            "center": [0.0, 0.0, height - 0.08],
            "size": [round(width - 0.04, 4), round(thickness + 0.04, 4), 0.12],
            "bevel": 0.015,
            "strength": 0.95,
            "density": 700.0,
            "anchored": False,
            "fiber": "horizontal",
        }
    )
    cid += 1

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
                area = min(a["size"][0], b["size"][0]) * min(a["size"][1], b["size"][1]) * 0.5
                bonds.append(
                    {
                        "a": a["id"],
                        "b": b["id"],
                        "kind": "timber",
                        "strength": 0.7 * min(a["strength"], b["strength"]),
                        "area": round(max(0.01, area), 4),
                    }
                )

    params = {
        "type": "wood_wall",
        "seed": seed,
        "width": width,
        "height": height,
        "thickness": thickness,
        "profile": profile.get("id", "citadel"),
    }
    digest = hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16]
    return {
        "schema_version": 1,
        "schema": SCHEMA,
        "generator": "wood_wall",
        "generator_version": GENERATOR_VERSION,
        "params": params,
        "input_hash": digest,
        "chunks": chunks,
        "bonds": bonds,
        "anchors": [c["id"] for c in chunks if c.get("anchored")],
        "materials": ["Timber", "Bark", "BrokenInterior"],
    }


def build_blender(plan: dict, out_fbx: Path, out_manifest: Path):
    import bpy
    from models import Mesh, make_materials
    import json

    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats = make_materials()
    for alias, src in [("Timber", "Wood"), ("BrokenInterior", "Bark")]:
        if alias not in mats:
            mats[alias] = mats[src].copy()
            mats[alias].name = alias
    root = bpy.data.objects.new("DestructibleRoot", None)
    bpy.context.collection.objects.link(root)
    module = bpy.data.objects.new("Module_WoodWall", None)
    bpy.context.collection.objects.link(module)
    module.parent = root
    for ch in plan["chunks"]:
        m = Mesh(ch["name"])
        mat = ch["material"] if ch["material"] in mats else "Wood"
        m.block(tuple(ch["center"]), tuple(ch["size"]), mat, ch.get("bevel", 0.02))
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
