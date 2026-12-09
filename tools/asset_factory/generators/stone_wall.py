"""Procedural thick stone wall as discrete ashlar chunks (ART_BIBLE citadel).

Wall has real thickness so localized destruction can open a playable hole.
Each Block_* is a closed mesh chunk with stable id for the Destruction Engine.
"""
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


def _seeded(seed: int) -> random.Random:
    return random.Random(seed)


def plan_wall(
    *,
    seed: int = 42,
    width: float = 4.0,
    height: float = 2.8,
    thickness: float = 0.55,
    course_h: float = 0.38,
    profile: dict | None = None,
) -> dict:
    """Return chunk plan (no Blender) — reproducible from seed."""
    profile = profile or load_profile()
    rng = _seeded(seed)
    gap = float(profile.get("mortar_gap_m", 0.018))
    irr = float(profile.get("ashlar_irregularity", 0.014))
    bevel = float(profile.get("bevel_m", 0.035))
    wear = profile.get("wear") or {}
    height_jitter = float(wear.get("height_jitter_m", 0.0))
    chip_p = float(wear.get("edge_chip_probability", 0.0))
    rows = max(3, int(round(height / course_h)))
    pitch = height / rows
    chunks = []
    cid = 0
    for row in range(rows):
        z0 = pitch * row
        z1 = pitch * (row + 1) - gap
        # Running bond: odd courses start half-brick in so seams don't stack.
        stagger = (row % 2) * rng.uniform(0.28, 0.42)
        x = -width * 0.5 + stagger
        col = 0
        while x < width * 0.5 - 0.05:
            remaining = width * 0.5 - x
            w = min(remaining, rng.uniform(0.38, 0.86))
            if remaining - w < 0.28:
                w = remaining
            cx = x + w * 0.5 + rng.uniform(-irr, irr) * 0.55
            cy = rng.uniform(-irr * 1.4, irr * 1.4)
            cz = (z0 + z1) * 0.5 + rng.uniform(-irr * 0.45, irr * 0.45)
            if height_jitter:
                cz += rng.uniform(-height_jitter, height_jitter)
            block_bevel = bevel * (0.7 if rng.random() < chip_p else 1.0)
            # Semantic role by height
            if row == 0:
                role = "foundation"
                structural = True
                strength = 1.35
            elif row >= rows - 1:
                role = "coping"
                structural = True
                strength = 0.85
            else:
                role = "structural_wall" if col % 3 != 1 else "infill_wall"
                structural = role == "structural_wall"
                strength = 1.0 if structural else 0.72
            mat = "CitadelRecess" if role == "foundation" else ("CitadelTrim" if role == "coping" else "CitadelAshlar")
            chunk_id = f"wall_{seed:08x}_{cid:04d}"
            chunks.append(
                {
                    "id": chunk_id,
                    "name": f"Block_Damage_{cid:03d}",
                    "role": role,
                    "structural": structural,
                    "material": mat,
                    "level": 3,
                    "center": [round(cx, 4), round(cy, 4), round(cz, 4)],
                    "size": [
                        round(max(0.2, w - gap), 4),
                        round(thickness + rng.uniform(-0.02, 0.02), 4),
                        round(max(0.12, z1 - z0), 4),
                    ],
                    "bevel": round(block_bevel, 4),
                    "strength": strength,
                    "density": 2200.0,
                    "anchored": role == "foundation",
                }
            )
            cid += 1
            col += 1
            x += w
    # Bonds: neighbors sharing a face within tolerance
    bonds = []
    for i, a in enumerate(chunks):
        for j in range(i + 1, len(chunks)):
            b = chunks[j]
            ax, ay, az = a["center"]
            bx, by, bz = b["center"]
            sx = (a["size"][0] + b["size"][0]) * 0.5 + 0.04
            sy = (a["size"][1] + b["size"][1]) * 0.5 + 0.04
            sz = (a["size"][2] + b["size"][2]) * 0.5 + 0.04
            dx, dy, dz = abs(ax - bx), abs(ay - by), abs(az - bz)
            contact = None
            if dx <= sx and dy <= sy and dz <= sz:
                if dz < sz * 0.55 and dx < sx * 0.95:
                    contact = "vertical"  # stacked
                    area = min(a["size"][0], b["size"][0]) * min(a["size"][1], b["size"][1])
                elif dx < sx * 0.55:
                    contact = "lateral"
                    area = min(a["size"][1], b["size"][1]) * min(a["size"][2], b["size"][2])
                else:
                    continue
                bonds.append(
                    {
                        "a": a["id"],
                        "b": b["id"],
                        "kind": contact,
                        "strength": 0.9 * min(a["strength"], b["strength"]),
                        "area": round(area, 4),
                    }
                )
    anchors = [c["id"] for c in chunks if c.get("anchored")]
    params = {
        "type": "stone_wall",
        "seed": seed,
        "width": width,
        "height": height,
        "thickness": thickness,
        "course_h": course_h,
        "profile": profile.get("id", "citadel"),
        "generator_version": GENERATOR_VERSION,
        "wear_edge_chip_p": float(wear.get("edge_chip_probability", 0.0)),
        "wear_height_jitter": float(wear.get("height_jitter_m", 0.0)),
        "mortar_gap": float(profile.get("mortar_gap_m", 0.018)),
    }
    digest = hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16]
    return {
        "schema_version": 1,
        "schema": SCHEMA,
        "generator": "stone_wall",
        "generator_version": GENERATOR_VERSION,
        "params": params,
        "input_hash": digest,
        "chunks": chunks,
        "bonds": bonds,
        "anchors": anchors,
        "materials": ["CitadelAshlar", "CitadelRecess", "CitadelTrim", "BrokenInterior"],
    }


def build_blender(plan: dict, out_fbx: Path, out_manifest: Path):
    """Create Blender scene from plan and export FBX + JSON manifest."""
    import bpy
    from models import Mesh, make_materials

    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats = make_materials()
    # Aliases for ART_BIBLE names
    for alias, src in [
        ("CitadelAshlar", "Sandstone"),
        ("CitadelTrim", "StoneLight"),
        ("CitadelRecess", "StoneDark"),
        ("BrokenInterior", "StoneDark"),
        ("Timber", "Wood"),
    ]:
        mats[alias] = mats[src].copy()
        mats[alias].name = alias

    root = bpy.data.objects.new("DestructibleRoot", None)
    bpy.context.collection.objects.link(root)
    # Intact visual group (all chunks parented)
    module = bpy.data.objects.new("Module_Wall", None)
    bpy.context.collection.objects.link(module)
    module.parent = root

    wear = (plan.get("params") or {})
    chip_p = float(wear.get("wear_edge_chip_p", 0.14))
    rng = _seeded(int((plan.get("params") or {}).get("seed", 1)))

    for ch in plan["chunks"]:
        m = Mesh(ch["name"])
        m.block(tuple(ch["center"]), tuple(ch["size"]), ch["material"], ch.get("bevel", 0.03))
        # Interior face hint: thin darker slab inset on -Y for broken look when exposed
        # (kept as same chunk solid — interior material applied at fracture bake later)
        ob = m.obj(mats)
        ob.parent = module
        ob["chunk_id"] = ch["id"]
        ob["role"] = ch["role"]
        ob["structural"] = ch["structural"]
        ob["strength"] = ch["strength"]
        # Citadel wear chips: cosmetic-only children (Wear_*) — ignored by BindChunks / RuntimeMeshChunker.
        if rng.random() < chip_p:
            cx, cy, cz = ch["center"]
            sx, sy, sz = ch["size"]
            chip = Mesh(f"Wear_Chip_{ch['name']}")
            chip.block(
                (cx + rng.uniform(-sx * 0.35, sx * 0.35), cy + sy * 0.52, cz + rng.uniform(-sz * 0.25, sz * 0.25)),
                (rng.uniform(0.04, 0.09), rng.uniform(0.03, 0.06), rng.uniform(0.04, 0.08)),
                "BrokenInterior",
                0.01,
            )
            chip_ob = chip.obj(mats)
            chip_ob.parent = ob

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
    import json

    Path(out_manifest).write_text(json.dumps(plan, indent=2) + "\n", encoding="utf-8")
    return {"fbx": str(out_fbx), "chunks": len(plan["chunks"]), "bonds": len(plan["bonds"])}


if __name__ == "__main__":
    # Allow: blender --background --python stone_wall.py -- out.fbx out.json seed
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    out = Path(argv[0]) if argv else Path("art-review/asset-factory/stone_wall.fbx")
    man = Path(argv[1]) if len(argv) > 1 else out.with_suffix(".manifest.json")
    seed = int(argv[2]) if len(argv) > 2 else 42
    plan = plan_wall(seed=seed)
    if "bpy" in sys.modules or True:
        try:
            import bpy  # noqa: F401

            print(build_blender(plan, out, man))
        except ImportError:
            man.parent.mkdir(parents=True, exist_ok=True)
            import json

            man.write_text(json.dumps(plan, indent=2) + "\n")
            print({"plan_only": True, "chunks": len(plan["chunks"]), "manifest": str(man)})
