"""Fragile glass panel — thin volume with radial-ready chunk grid for Test G."""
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


def plan_panel(*, seed: int = 3, width: float = 1.4, height: float = 1.8, thickness: float = 0.06, profile: dict | None = None) -> dict:
    """Dense pane grid + frame — Lab G thunder/fire can shear localized glass facets."""
    profile = profile or load_profile()
    rng = random.Random(seed)
    chunks = []
    cols, rows = 6, 7
    cw, ch = width / cols, height / rows
    cid = 0
    for row in range(rows):
        for col in range(cols):
            # Slight radial bias from center for glass-like break pattern
            cx = -width * 0.5 + (col + 0.5) * cw + rng.uniform(-0.008, 0.008)
            cz = (row + 0.5) * ch
            dist = math.hypot(cx, cz - height * 0.5)
            # Panes are structural-but-fragile so graphs/cascade see them (Lab G).
            chunks.append(
                {
                    "id": f"glass_{seed:08x}_{cid:04d}",
                    "name": f"Block_Damage_{cid:03d}",
                    "role": "window",
                    "structural": True,
                    "material": "Crystal",
                    "level": 3,
                    "center": [round(cx, 4), 0.0, round(cz, 4)],
                    "size": [round(cw * 0.94, 4), thickness, round(ch * 0.94, 4)],
                    "bevel": 0.004,
                    "strength": 0.18 + dist * 0.04,
                    "density": 2500.0,
                    "anchored": row == 0 and col in (0, cols - 1),
                }
            )
            cid += 1
    # Frame (stronger than panes)
    for role, center, size in (
        ("beam_primary", [0, 0, height + 0.04], [width + 0.12, 0.1, 0.08]),
        ("foundation", [0, 0, -0.04], [width + 0.12, 0.1, 0.08]),
        ("pillar", [-width * 0.5 - 0.04, 0, height * 0.5], [0.08, 0.1, height]),
        ("pillar", [width * 0.5 + 0.04, 0, height * 0.5], [0.08, 0.1, height]),
    ):
        chunks.append(
            {
                "id": f"glass_{seed:08x}_{cid:04d}",
                "name": f"Block_Damage_{cid:03d}",
                "role": role,
                "structural": True,
                "material": "CitadelTrim",
                "level": 2,
                "center": [round(center[0], 4), round(center[1], 4), round(center[2], 4)],
                "size": size,
                "bevel": 0.01,
                "strength": 0.95,
                "density": 1800.0,
                "anchored": role == "foundation",
            }
        )
        cid += 1
    bonds = []
    for i, a in enumerate(chunks):
        for j in range(i + 1, len(chunks)):
            b = chunks[j]
            ax, ay, az = a["center"]
            bx, by, bz = b["center"]
            sx = (a["size"][0] + b["size"][0]) * 0.5 + 0.03
            sy = (a["size"][1] + b["size"][1]) * 0.5 + 0.03
            sz = (a["size"][2] + b["size"][2]) * 0.5 + 0.03
            if abs(ax - bx) <= sx and abs(ay - by) <= sy and abs(az - bz) <= sz:
                glassish = a["role"] == "window" or b["role"] == "window"
                bonds.append(
                    {
                        "a": a["id"],
                        "b": b["id"],
                        "kind": "glass" if glassish else "frame",
                        "strength": 0.22 if glassish else 0.85,
                        "area": 0.02,
                    }
                )
    params = {"type": "glass_panel", "seed": seed, "width": width, "height": height, "thickness": thickness, "profile": profile.get("id", "citadel")}
    digest = hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16]
    return {
        "schema_version": 1,
        "schema": SCHEMA,
        "generator": "glass_panel",
        "generator_version": GENERATOR_VERSION,
        "params": params,
        "input_hash": digest,
        "chunks": chunks,
        "bonds": bonds,
        "anchors": [c["id"] for c in chunks if c.get("anchored")],
        "materials": ["Crystal", "CitadelTrim", "BrokenInterior"],
    }


def build_blender(plan: dict, out_fbx: Path, out_manifest: Path):
    import bpy
    from models import Mesh, make_materials
    import json

    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats = make_materials()
    for alias, src in [("CitadelTrim", "StoneLight"), ("BrokenInterior", "StoneDark")]:
        mats[alias] = mats[src].copy()
        mats[alias].name = alias
    root = bpy.data.objects.new("DestructibleRoot", None)
    bpy.context.collection.objects.link(root)
    module = bpy.data.objects.new("Module_Glass", None)
    bpy.context.collection.objects.link(module)
    module.parent = root
    for ch in plan["chunks"]:
        m = Mesh(ch["name"])
        mat = ch["material"] if ch["material"] in mats else "Crystal"
        m.block(tuple(ch["center"]), tuple(ch["size"]), mat, ch.get("bevel", 0.004))
        ob = m.obj(mats)
        ob.parent = module
        ob["chunk_id"] = ch["id"]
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
