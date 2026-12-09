"""Partial ruins — broken walls, fallen blocks, still-anchored stubs for exploration cover."""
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


def plan_ruins(*, seed: int = 88, width: float = 6.0, depth: float = 5.0, height: float = 2.4, profile: dict | None = None) -> dict:
    profile = profile or load_profile()
    rng = random.Random(seed)
    chunks = []
    cid = 0
    bevel = float(profile.get("bevel_m", 0.035))

    def add(**kw):
        nonlocal cid
        kw["id"] = f"ruins_{seed:08x}_{cid:04d}"
        kw["name"] = f"Block_Damage_{cid:03d}"
        chunks.append(kw)
        cid += 1

    # Broken perimeter stubs (missing sections intentionally)
    for side, axis, sign, length in (
        ("n", "z", -1, width),
        ("s", "z", 1, width * 0.55),  # partial
        ("w", "x", -1, depth),
        ("e", "x", 1, depth * 0.4),  # ruined
    ):
        rows = rng.randint(2, 4)
        for row in range(rows):
            pos = 0.0
            while pos < length - 0.1:
                w = min(length - pos, rng.uniform(0.4, 0.8))
                mid = pos + w * 0.5 - length * 0.5
                if axis == "z":
                    cx, cy = mid, sign * (depth * 0.5 - 0.25)
                    sx, sy = w - 0.02, 0.5
                else:
                    cx, cy = sign * (width * 0.5 - 0.25), mid
                    sx, sy = 0.5, w - 0.02
                add(
                    role="foundation" if row == 0 else "structural_wall",
                    structural=True,
                    material="CitadelRecess" if row == 0 else "CitadelAshlar",
                    level=3,
                    center=[round(cx, 4), round(cy, 4), round(0.35 + row * 0.4, 4)],
                    size=[round(sx, 4), round(sy, 4), 0.38],
                    bevel=bevel,
                    strength=1.1 if row == 0 else 0.75,
                    density=2200.0,
                    anchored=row == 0,
                )
                pos += w

    # Collapsed rubble pile (decorative but physical)
    for _ in range(14):
        add(
            role="ornament",
            structural=False,
            material="CitadelTrim",
            level=4,
            center=[
                round(rng.uniform(-1.2, 1.2), 4),
                round(rng.uniform(-1.0, 1.0), 4),
                round(rng.uniform(0.15, 0.55), 4),
            ],
            size=[round(rng.uniform(0.25, 0.55), 4), round(rng.uniform(0.2, 0.45), 4), round(rng.uniform(0.15, 0.35), 4)],
            bevel=0.02,
            strength=0.35,
            density=2000.0,
            anchored=True,
        )

    # Lone pillar stump
    for i in range(3):
        add(
            role="pillar",
            structural=True,
            material="CitadelAshlar",
            level=2,
            center=[1.6, -1.4, round(0.35 + i * 0.55, 4)],
            size=[0.55, 0.55, 0.5],
            bevel=bevel,
            strength=1.0,
            density=2200.0,
            anchored=i == 0,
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
                        "strength": 0.7 * min(a["strength"], b["strength"]),
                        "area": 0.05,
                    }
                )

    params = {"type": "ruins", "seed": seed, "width": width, "depth": depth, "height": height, "profile": profile.get("id", "citadel")}
    digest = hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16]
    return {
        "schema_version": 1,
        "schema": SCHEMA,
        "generator": "ruins",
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
    module = bpy.data.objects.new("Module_Ruins", None)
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
