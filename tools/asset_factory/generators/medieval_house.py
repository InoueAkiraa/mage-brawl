"""Small medieval house — thick walls, door, windows, timber floor, pitched roof, interior space."""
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


def plan_house(
    *,
    seed: int = 55,
    width: float = 5.0,
    depth: float = 4.2,
    wall_h: float = 2.8,
    thickness: float = 0.5,
    profile: dict | None = None,
) -> dict:
    profile = profile or load_profile()
    rng = random.Random(seed)
    chunks = []
    cid = 0
    gap = float(profile.get("mortar_gap_m", 0.018))
    bevel = float(profile.get("bevel_m", 0.035))
    irr = float(profile.get("ashlar_irregularity", 0.02))
    course = 0.38
    # Player capsule clearance (~1.8m) — door and interior height must remain walkable.
    door_clear_h = 2.05
    door_clear_w = 1.1

    def add(**kw):
        nonlocal cid
        kw["id"] = f"house_{seed:08x}_{cid:04d}"
        kw["name"] = f"Block_Damage_{cid:03d}"
        chunks.append(kw)
        cid += 1

    def wall_face(axis: str, sign: int, length: float, open_door=False, window=False):
        # axis 'x' means wall spans Z (depth); 'z' spans X (width)
        rows = max(4, int(round(wall_h / course)))
        pitch = wall_h / rows
        for row in range(rows):
            z0 = pitch * row
            stagger = (row % 2) * rng.uniform(0.22, 0.38)
            pos = stagger
            while pos < length - 0.05:
                rem = length - pos
                w = min(rem, rng.uniform(0.4, 0.82))
                if rem - w < 0.28:
                    w = rem
                mid = pos + w * 0.5 - length * 0.5
                # openings sized for familiar circulation
                if open_door and z0 < door_clear_h and abs(mid) < door_clear_w * 0.5:
                    pos += w
                    continue
                if window and row in (2, 3) and abs(mid - length * 0.22) < 0.48:
                    pos += w
                    continue
                if axis == "x":
                    cx = sign * (width * 0.5 - thickness * 0.5) + rng.uniform(-irr, irr)
                    cy = mid + rng.uniform(-irr * 0.5, irr * 0.5)
                    sx, sy = thickness + rng.uniform(-0.02, 0.02), w - gap
                else:
                    cx = mid + rng.uniform(-irr * 0.5, irr * 0.5)
                    cy = sign * (depth * 0.5 - thickness * 0.5) + rng.uniform(-irr, irr)
                    sx, sy = w - gap, thickness + rng.uniform(-0.02, 0.02)
                role = "foundation" if row == 0 else ("structural_wall" if int(pos / max(w, 0.01)) % 3 else "infill_wall")
                add(
                    role=role,
                    structural=role != "infill_wall",
                    material="CitadelRecess" if row == 0 else "CitadelAshlar",
                    level=3 if role != "foundation" else 1,
                    center=[round(cx, 4), round(cy, 4), round(z0 + pitch * 0.5, 4)],
                    size=[round(sx, 4), round(sy, 4), round(pitch - gap, 4)],
                    bevel=bevel * (0.75 if rng.random() < 0.12 else 1.0),
                    strength=1.2 if row == 0 else (1.0 if role == "structural_wall" else 0.7),
                    density=2200.0,
                    anchored=row == 0,
                )
                pos += w

    wall_face("z", -1, width, open_door=True)
    wall_face("z", 1, width, window=True)
    wall_face("x", -1, depth, window=True)
    wall_face("x", 1, depth)

    # Door posts (structural) — readable opening frame
    for side in (-1, 1):
        add(
            role="pillar",
            structural=True,
            material="CitadelTrim",
            level=2,
            center=[side * door_clear_w * 0.52, -(depth * 0.5 - thickness * 0.5), door_clear_h * 0.45],
            size=[0.22, thickness * 0.9, door_clear_h * 0.9],
            bevel=bevel,
            strength=1.15,
            density=2200.0,
            anchored=True,
        )

    # Floor planks — interior circulation pad
    for ix in range(-2, 3):
        for iy in range(-2, 3):
            px, py = ix * 0.9, iy * 0.75
            if abs(px) > width * 0.5 - thickness - 0.2 or abs(py) > depth * 0.5 - thickness - 0.2:
                continue
            add(
                role="floor",
                structural=True,
                material="Timber",
                level=2,
                center=[round(px, 4), round(py, 4), 0.08],
                size=[0.85, 0.7, 0.12],
                bevel=0.012,
                strength=0.85,
                density=650.0,
                anchored=True,
            )

    # Interior cross-beams under roof (playable volume below ~wall_h)
    for y in (-depth * 0.22, depth * 0.22):
        add(
            role="beam_secondary",
            structural=True,
            material="Timber",
            level=2,
            center=[0.0, round(y, 4), wall_h - 0.25],
            size=[width * 0.72, 0.14, 0.16],
            bevel=0.015,
            strength=0.9,
            density=700.0,
            anchored=False,
        )

    # Pitched roof slabs seated on wall plates (two slopes meeting at ridge).
    ridge = wall_h + 0.95
    eaves = wall_h + 0.12
    for side in (-1, 1):
        for i in range(5):
            t = i / 4.0  # 0 at -X eaves → 1 at +X eaves; ridge at 0.5
            x = (t - 0.5) * (width + 0.2)
            # Height rises toward center ridge
            z = eaves + (1.0 - abs(t - 0.5) * 2.0) * (ridge - eaves)
            y = side * (depth * 0.5 - thickness * 0.2) * 0.55
            add(
                role="roof",
                structural=False,
                material="CitadelTrim",
                level=4,
                center=[round(x, 4), round(y, 4), round(z, 4)],
                size=[width / 4.2, depth * 0.48, 0.12],
                bevel=0.018,
                strength=0.5,
                density=1600.0,
                anchored=False,
            )
    # Ridge beam seated at ridge height
    add(
        role="beam_primary",
        structural=True,
        material="Timber",
        level=2,
        center=[0.0, 0.0, ridge - 0.08],
        size=[width * 0.88, 0.18, 0.16],
        bevel=0.02,
        strength=0.95,
        density=700.0,
        anchored=False,
    )

    bonds = []
    bond_keys = set()

    def try_bond(a, b, slop=0.05, kind="contact", strength_scale=0.85):
        ax, ay, az = a["center"]
        bx, by, bz = b["center"]
        sx = (a["size"][0] + b["size"][0]) * 0.5 + slop
        sy = (a["size"][1] + b["size"][1]) * 0.5 + slop
        sz = (a["size"][2] + b["size"][2]) * 0.5 + slop
        if abs(ax - bx) > sx or abs(ay - by) > sy or abs(az - bz) > sz:
            return
        key = tuple(sorted((a["id"], b["id"])))
        if key in bond_keys:
            return
        bond_keys.add(key)
        area = min(a["size"][0], b["size"][0]) * min(a["size"][1], b["size"][1]) * 0.35
        bonds.append(
            {
                "a": a["id"],
                "b": b["id"],
                "kind": kind,
                "strength": strength_scale * min(a["strength"], b["strength"]),
                "area": round(max(0.01, area), 4),
            }
        )

    for i, a in enumerate(chunks):
        for j in range(i + 1, len(chunks)):
            try_bond(chunks[i], chunks[j])

    # Beams sit above walls — force support links to nearest wall/floor (skip AABB; seat by proximity).
    beams = [c for c in chunks if str(c.get("role", "")).startswith("beam")]
    supports = [c for c in chunks if c.get("role") in ("structural_wall", "foundation", "pillar", "floor")]
    for beam in beams:
        nearest = sorted(
            supports,
            key=lambda s: (beam["center"][0] - s["center"][0]) ** 2
            + (beam["center"][1] - s["center"][1]) ** 2
            + (beam["center"][2] - s["center"][2]) ** 2,
        )[:4]
        for s in nearest:
            key = tuple(sorted((beam["id"], s["id"])))
            if key in bond_keys:
                continue
            bond_keys.add(key)
            bonds.append(
                {
                    "a": beam["id"],
                    "b": s["id"],
                    "kind": "beam_seat",
                    "strength": 1.0 * min(beam["strength"], s["strength"]),
                    "area": 0.08,
                }
            )

    params = {
        "type": "medieval_house",
        "seed": seed,
        "width": width,
        "depth": depth,
        "wall_h": wall_h,
        "thickness": thickness,
        "profile": profile.get("id", "citadel"),
    }
    digest = hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16]
    return {
        "schema_version": 1,
        "schema": SCHEMA,
        "generator": "medieval_house",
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
    module = bpy.data.objects.new("Module_House", None)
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
