"""Fortified gate — twin pillars, lintel beam, door leaves, arch stones."""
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


def plan_gate(*, seed: int = 33, opening: float = 2.4, height: float = 3.6, thickness: float = 0.7, profile: dict | None = None) -> dict:
    """Twin wedge piers + tiled lintel/arch — LabGate localized holes (opening stays clear)."""
    import math

    profile = profile or load_profile()
    rng = random.Random(seed)
    chunks = []
    cid = 0
    bevel = float(profile.get("bevel_m", 0.035))

    def add(**kw):
        nonlocal cid
        kw["id"] = f"gate_{seed:08x}_{cid:04d}"
        kw["name"] = f"Block_Damage_{cid:03d}"
        chunks.append(kw)
        cid += 1

    # Twin pillars — wedge drums for true localized pier punch-outs.
    drums = 8
    wedges = 4
    for side in (-1, 1):
        px = side * (opening * 0.5 + thickness * 0.55)
        add(
            role="foundation",
            structural=True,
            material="CitadelRecess",
            level=2,
            center=[round(px, 4), 0.0, 0.12],
            size=[thickness * 1.15, thickness * 1.05, 0.22],
            bevel=bevel,
            strength=1.4,
            density=2200.0,
            anchored=True,
        )
        for i in range(drums):
            z = 0.35 + i * (height / drums)
            r = thickness * 0.48 * (1.0 + rng.uniform(-0.02, 0.02))
            for wi in range(wedges):
                if wi % 2 == 1 and i % 2 == 1:
                    continue
                ang = (wi + 0.5) * (2.0 * math.pi / wedges) + rng.uniform(-0.02, 0.02)
                ox = r * 0.4 * math.cos(ang)
                oy = r * 0.4 * math.sin(ang)
                add(
                    role="foundation" if i == 0 else "pillar",
                    structural=True,
                    material="CitadelRecess" if i == 0 else "CitadelAshlar",
                    level=2,
                    center=[round(px + ox, 4), round(oy, 4), round(z, 4)],
                    size=[r * 1.05, r * 0.9, height / drums - 0.03],
                    bevel=bevel,
                    strength=1.3 if i == 0 else 1.12,
                    density=2200.0,
                    anchored=i == 0,
                )

    # Lintel tiles (beam_primary split for localized break)
    for j in range(5):
        x = -opening * 0.4 + j * (opening * 0.8 / 4)
        add(
            role="beam_primary",
            structural=True,
            material="Timber",
            level=2,
            center=[round(x, 4), 0.0, height - 0.15],
            size=[opening * 0.2, thickness * 0.7, 0.26],
            bevel=0.02,
            strength=1.05,
            density=700.0,
            anchored=False,
        )

    # Arch voussoirs above lintel
    for i in range(7):
        t = (i - 3) / 3.0
        add(
            role="ornament",
            structural=True,
            material="CitadelTrim",
            level=3,
            center=[round(t * opening * 0.38, 4), 0.0, round(height + 0.22 - abs(t) * 0.12, 4)],
            size=[0.38, thickness * 0.55, 0.3],
            bevel=0.02,
            strength=0.8,
            density=2000.0,
            anchored=False,
        )

    # Door leaves (wood) — detachable without dropping pillars
    for side in (-1, 1):
        add(
            role="door",
            structural=False,
            material="Timber",
            level=3,
            center=[round(side * opening * 0.25, 4), round(-thickness * 0.15, 4), height * 0.42],
            size=[opening * 0.48, 0.12, height * 0.75],
            bevel=0.015,
            strength=0.45,
            density=650.0,
            anchored=False,
        )

    # Side wall stubs connecting to muralha
    for side in (-1, 1):
        for row in range(6):
            add(
                role="structural_wall",
                structural=True,
                material="CitadelAshlar",
                level=3,
                center=[round(side * (opening * 0.5 + thickness * 1.4), 4), 0.0, round(0.35 + row * 0.42, 4)],
                size=[0.8, thickness, 0.4],
                bevel=bevel,
                strength=1.0,
                density=2200.0,
                anchored=row == 0,
            )

    bonds = []
    for i, a in enumerate(chunks):
        for j in range(i + 1, len(chunks)):
            b = chunks[j]
            ax, ay, az = a["center"]
            bx, by, bz = b["center"]
            sx = (a["size"][0] + b["size"][0]) * 0.5 + 0.07
            sy = (a["size"][1] + b["size"][1]) * 0.5 + 0.07
            sz = (a["size"][2] + b["size"][2]) * 0.5 + 0.07
            if abs(ax - bx) <= sx and abs(ay - by) <= sy and abs(az - bz) <= sz:
                # doors bond weakly to pillars
                strength = 0.35 if "door" in (a["role"], b["role"]) else 0.95 * min(a["strength"], b["strength"])
                bonds.append(
                    {
                        "a": a["id"],
                        "b": b["id"],
                        "kind": "hinge" if "door" in (a["role"], b["role"]) else "contact",
                        "strength": round(strength, 4),
                        "area": 0.08,
                    }
                )

    params = {
        "type": "gate",
        "seed": seed,
        "opening": opening,
        "height": height,
        "thickness": thickness,
        "profile": profile.get("id", "citadel"),
    }
    digest = hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16]
    return {
        "schema_version": 1,
        "schema": SCHEMA,
        "generator": "gate",
        "generator_version": GENERATOR_VERSION,
        "params": params,
        "input_hash": digest,
        "chunks": chunks,
        "bonds": bonds,
        "anchors": [c["id"] for c in chunks if c.get("anchored")],
        "materials": ["CitadelAshlar", "CitadelRecess", "CitadelTrim", "Timber", "BrokenInterior"],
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
        ("Timber", "Wood"),
        ("BrokenInterior", "StoneDark"),
    ]:
        mats[alias] = mats[src].copy()
        mats[alias].name = alias
    root = bpy.data.objects.new("DestructibleRoot", None)
    bpy.context.collection.objects.link(root)
    module = bpy.data.objects.new("Module_Gate", None)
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
