"""Stone bridge — piers, deck slabs, side rails (structural span for collapse tests)."""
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


def plan_bridge(
    *,
    seed: int = 21,
    length: float = 8.0,
    width: float = 2.2,
    deck_z: float = 2.0,
    profile: dict | None = None,
) -> dict:
    """Dense pier wedges + fine deck ashlar for true localized holes / chain collapse."""
    import math

    profile = profile or load_profile()
    rng = random.Random(seed)
    chunks = []
    cid = 0
    bevel = float(profile.get("bevel_m", 0.035))

    def add(**kw):
        nonlocal cid
        kw["id"] = f"bridge_{seed:08x}_{cid:04d}"
        kw["name"] = f"Block_Damage_{cid:03d}"
        chunks.append(kw)
        cid += 1

    # Two piers — stacked courses with radial wedges (localized pier punch-outs).
    pier_tiers = (
        (0, 0.28, 0.42, 1.45, True),
        (1, 0.72, 0.4, 1.32, True),
        (2, 1.15, 0.38, 1.22, False),
        (3, 1.52, 0.34, 1.12, False),
        (4, 1.82, 0.28, 1.05, False),
    )
    wedges = 4
    for _side, px in (("pier_a", -length * 0.35), ("pier_b", length * 0.35)):
        for tier, z, h, s, anchored in pier_tiers:
            r = 0.48 - tier * 0.02
            for wi in range(wedges):
                ang = (wi + 0.5) * (2.0 * math.pi / wedges) + rng.uniform(-0.02, 0.02)
                ox = r * 0.4 * math.cos(ang)
                oy = r * 0.4 * math.sin(ang)
                add(
                    role="foundation" if anchored else "pillar",
                    structural=True,
                    material="CitadelRecess" if anchored else "CitadelAshlar",
                    level=2,
                    center=[round(px + ox, 4), round(oy, 4), round(z, 4)],
                    size=[round(r * 1.05, 4), round(r * 0.9, 4), h],
                    bevel=bevel,
                    strength=s,
                    density=2200.0,
                    anchored=anchored,
                )

    # Deck slabs — finer ashlar along X, split into left/right strips.
    slab = 0.55
    x = -length * 0.5
    while x < length * 0.5 - 0.04:
        w = min(slab, length * 0.5 - x)
        for yoff in (-width * 0.22, width * 0.22):
            add(
                role="floor",
                structural=True,
                material="CitadelTrim",
                level=2,
                center=[round(x + w * 0.5, 4), round(yoff, 4), round(deck_z, 4)],
                size=[round(w - 0.03, 4), round(width * 0.48, 4), 0.2],
                bevel=0.02,
                strength=1.0,
                density=2000.0,
                anchored=False,
            )
        x += w

    # Rails (non-structural ornament — PreferFactory uplift filters structural=True).
    for y in (-width * 0.5 + 0.08, width * 0.5 - 0.08):
        x = -length * 0.45
        while x < length * 0.45:
            w = 0.55 + rng.uniform(-0.04, 0.04)
            add(
                role="ornament",
                structural=False,
                material="CitadelAshlar",
                level=3,
                center=[round(x + w * 0.5, 4), round(y, 4), round(deck_z + 0.35, 4)],
                size=[round(w, 4), 0.14, 0.55],
                bevel=0.015,
                strength=0.45,
                density=1800.0,
                anchored=False,
            )
            x += w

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
                area = min(a["size"][0], b["size"][0]) * min(a["size"][1], b["size"][1]) * 0.4
                bonds.append(
                    {
                        "a": a["id"],
                        "b": b["id"],
                        "kind": "contact",
                        "strength": 0.9 * min(a["strength"], b["strength"]),
                        "area": round(max(0.01, area), 4),
                    }
                )

    params = {
        "type": "bridge",
        "seed": seed,
        "length": length,
        "width": width,
        "deck_z": deck_z,
        "profile": profile.get("id", "citadel"),
    }
    digest = hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16]
    return {
        "schema_version": 1,
        "schema": SCHEMA,
        "generator": "bridge",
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
    module = bpy.data.objects.new("Module_Bridge", None)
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
