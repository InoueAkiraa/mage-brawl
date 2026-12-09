"""Timber door leaf + stone frame — weakly hinged, non-structural leaf."""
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

    # Threshold / sill courses (anchored)
    sill_h = 0.1
    for i, z in enumerate((sill_h * 0.5, sill_h * 1.5)):
        add(
            role="foundation",
            structural=True,
            material="CitadelTrim",
            level=1,
            center=[0.0, 0.0, round(z, 4)],
            size=[round(width + 0.28, 4), 0.2, sill_h * 0.95],
            bevel=0.012,
            strength=1.15,
            density=2000.0,
            anchored=True,
        )

    # Segmented jambs (stacked ashlar) + lintel stack
    jamb_w = 0.16
    jamb_seg = 5
    seg_h = height / jamb_seg
    for side in (-1.0, 1.0):
        x = side * (width * 0.5 + jamb_w * 0.55)
        for i in range(jamb_seg):
            z = sill_h * 2 + seg_h * (i + 0.5)
            add(
                role="pillar",
                structural=True,
                material="CitadelTrim" if i % 2 == 0 else "CitadelAshlar",
                level=2,
                center=[round(x, 4), 0.0, round(z, 4)],
                size=[jamb_w, 0.2, round(seg_h * 0.96, 4)],
                bevel=0.012,
                strength=1.05,
                density=1800.0,
                anchored=i == 0,
            )

    lintel_courses = 2
    for i in range(lintel_courses):
        z = sill_h * 2 + height + 0.07 * (i + 0.5)
        add(
            role="beam_primary",
            structural=True,
            material="CitadelTrim",
            level=2,
            center=[0.0, 0.0, round(z, 4)],
            size=[round(width + 0.36, 4), 0.2, 0.08],
            bevel=0.012,
            strength=1.0,
            density=1800.0,
            anchored=False,
        )

    # Door leaf: vertical planks × horizontal rails (non-structural)
    leaf_h = height - 0.12
    leaf_z0 = sill_h * 2 + 0.06
    plank_w = 0.14
    x = -width * 0.5 + 0.06
    plank_ids = []
    while x < width * 0.5 - 0.05:
        w = min(plank_w, width * 0.5 - x - 0.02)
        # split each plank into 3 vertical panels for localized hits
        for row, (z_off, h_frac) in enumerate(((0.18, 0.32), (0.5, 0.36), (0.82, 0.32))):
            h = leaf_h * h_frac
            z = leaf_z0 + leaf_h * z_off
            add(
                role="door",
                structural=False,
                material="Timber",
                level=3,
                center=[round(x + w * 0.5, 4), round(-thickness * 0.1, 4), round(z, 4)],
                size=[round(w - 0.01, 4), thickness, round(h - 0.01, 4)],
                bevel=0.008,
                strength=0.35 + rng.uniform(0, 0.12),
                density=650.0,
                anchored=False,
                fiber="vertical",
            )
            plank_ids.append(chunks[-1]["id"])
        x += w

    # Horizontal rails across leaf
    for z_frac in (0.12, 0.5, 0.88):
        add(
            role="door",
            structural=False,
            material="Timber",
            level=3,
            center=[0.0, round(-thickness * 0.05, 4), round(leaf_z0 + leaf_h * z_frac, 4)],
            size=[round(width * 0.88, 4), thickness * 0.7, 0.06],
            bevel=0.006,
            strength=0.45,
            density=700.0,
            anchored=False,
            fiber="horizontal",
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
                hinge = "door" in (a["role"], b["role"]) and (
                    a["role"] != b["role"] or a["material"] != b["material"]
                )
                leaf_pair = a["role"] == "door" and b["role"] == "door"
                bonds.append(
                    {
                        "a": a["id"],
                        "b": b["id"],
                        "kind": "hinge" if hinge and not leaf_pair else ("timber" if leaf_pair else "contact"),
                        "strength": 0.28 if hinge and not leaf_pair else (0.55 if leaf_pair else 0.9),
                        "area": round(max(0.02, min(a["size"][0], b["size"][0]) * 0.04), 4),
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
        "materials": ["Timber", "CitadelTrim", "CitadelAshlar", "BrokenInterior"],
    }


def build_blender(plan: dict, out_fbx: Path, out_manifest: Path):
    import bpy
    from models import Mesh, make_materials
    import json

    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats = make_materials()
    for alias, src in [
        ("Timber", "Wood"),
        ("CitadelTrim", "StoneLight"),
        ("CitadelAshlar", "Sandstone"),
        ("BrokenInterior", "Bark"),
    ]:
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
