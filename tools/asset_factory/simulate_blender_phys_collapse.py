#!/usr/bin/env python3
"""Blender Bullet rigid-body collapse evidence (factory plans → real physics).

Runs inside Blender 4.3 headless. Builds ashlar boxes from a factory plan, removes
supports (D/E/F), steps the rigid-body world, and reports COM drop / tip.

This is stronger physical-collapse evidence than the pure-Python kinematic proxy,
but still NOT a substitute for Unity PhysX PlayMode (`destruction_physx_gate.py`).

  blender --background --factory-startup --python tools/asset_factory/simulate_blender_phys_collapse.py -- \\
    --type wizard_tower --seed 99 --scenario E \\
    --out docs/unity/destruction_blender_phys_collapse.json
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).resolve().parent))


def _parse_args(argv: list[str] | None = None) -> argparse.Namespace:
    argv = list(argv if argv is not None else sys.argv)
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        # When executed outside Blender for --help / dry checks.
        argv = argv[1:]
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--type", default="wizard_tower")
    p.add_argument("--seed", type=int, default=99)
    p.add_argument("--floors", type=int, default=3)
    p.add_argument("--scenario", choices=["D", "E", "F"], default="E")
    p.add_argument("--frames", type=int, default=48)
    p.add_argument("--out", type=Path, default=ROOT / "docs/unity/destruction_blender_phys_collapse.json")
    p.add_argument(
        "--render-dir",
        type=Path,
        default=None,
        help="If set, write before/after PNG stills (EEVEE) into this directory.",
    )
    p.add_argument("--render-size", type=int, default=768)
    return p.parse_args(argv)


def load_plan(type_: str, seed: int, floors: int) -> dict:
    from batch_generate import plan_for

    job = {"type": type_, "seed": seed}
    if type_ == "wizard_tower":
        job["floors"] = floors
    return plan_for(job)


def _is_blender() -> bool:
    try:
        import bpy  # noqa: F401

        return True
    except ImportError:
        return False


def _center_mass(objs) -> list[float] | None:
    import bpy

    total = 0.0
    acc = [0.0, 0.0, 0.0]
    for ob in objs:
        if ob is None or ob.name.startswith("Ground"):
            continue
        # Prefer rigid-body mass when present.
        m = 1.0
        if ob.rigid_body:
            m = max(0.05, float(ob.rigid_body.mass))
        else:
            dims = ob.dimensions
            m = max(0.05, float(dims.x * dims.y * dims.z))
        acc[0] += ob.matrix_world.translation.x * m
        acc[1] += ob.matrix_world.translation.y * m
        acc[2] += ob.matrix_world.translation.z * m
        total += m
    if total <= 0:
        return None
    return [acc[0] / total, acc[1] / total, acc[2] / total]


def _add_contact_bonds(
    body_by_id: dict[str, object],
    centers: dict[str, tuple[float, float, float]],
    half: dict[str, tuple[float, float, float]],
    pad: float = 0.12,
) -> int:
    """Join AABB-touching ACTIVE chunks with FIXED bonds (coherent tip, not welded to passive bases)."""
    import bpy

    ids = [
        i
        for i, ob in body_by_id.items()
        if getattr(ob, "rigid_body", None) and ob.rigid_body.type == "ACTIVE"
    ]
    n = 0
    for i in range(len(ids)):
        a = ids[i]
        ca, ha = centers[a], half[a]
        for j in range(i + 1, len(ids)):
            b = ids[j]
            cb, hb = centers[b], half[b]
            if abs(ca[0] - cb[0]) > ha[0] + hb[0] + pad:
                continue
            if abs(ca[1] - cb[1]) > ha[1] + hb[1] + pad:
                continue
            if abs(ca[2] - cb[2]) > ha[2] + hb[2] + pad:
                continue
            empty = bpy.data.objects.new(f"bond_{a}_{b}", None)
            bpy.context.collection.objects.link(empty)
            empty.location = (
                (ca[0] + cb[0]) * 0.5,
                (ca[1] + cb[1]) * 0.5,
                (ca[2] + cb[2]) * 0.5,
            )
            bpy.context.view_layer.objects.active = empty
            bpy.ops.rigidbody.constraint_add(type="FIXED")
            con = empty.rigid_body_constraint
            con.object1 = body_by_id[a]
            con.object2 = body_by_id[b]
            con.disable_collisions = True
            n += 1
    return n


def _build_scene(plan: dict, scenario: str) -> dict:
    import bpy
    from mathutils import Vector

    bpy.ops.wm.read_factory_settings(use_empty=True)
    # Ground plane (passive)
    bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, 0))
    ground = bpy.context.active_object
    ground.name = "Ground"
    bpy.ops.rigidbody.object_add()
    ground.rigid_body.type = "PASSIVE"
    ground.rigid_body.friction = 0.85

    chunks = plan.get("chunks") or []
    # Factory plans are Z-up (Blender). Keep Z vertical.
    anchors = set(plan.get("anchors") or [])
    foundations = [c for c in chunks if c.get("role") == "foundation" or c.get("anchored") or c["id"] in anchors]
    kill_ids: set[str] = set()
    if scenario == "E":
        kill_ids = {c["id"] for c in foundations} | set(anchors)
    elif scenario == "D":
        if len(foundations) >= 2:
            xs = [c["center"][0] for c in foundations]
            mid = (min(xs) + max(xs)) * 0.5
            kill_ids = {c["id"] for c in foundations if c["center"][0] <= mid}
        else:
            kill_ids = {foundations[0]["id"]} if foundations else set()
    elif scenario == "F":
        piers = [c for c in chunks if c.get("role") in ("foundation", "pier", "pillar") or c.get("anchored")]
        if len(piers) >= 2:
            xs = [c["center"][0] for c in piers]
            mid = (min(xs) + max(xs)) * 0.5
            kill_ids = {c["id"] for c in piers if c["center"][0] <= mid}
        elif piers:
            kill_ids = {piers[0]["id"]}

    bodies = []
    body_by_id: dict[str, object] = {}
    centers_xy: dict[str, tuple[float, float, float]] = {}
    half_ext: dict[str, tuple[float, float, float]] = {}
    for c in chunks:
        if c.get("structural") is False:
            continue
        if c["id"] in kill_ids:
            continue
        cx, cy, cz = c["center"]
        sx, sy, sz = c["size"]
        # Blender cube scale is half-extents via scale on unit cube? primitive_cube_add size=2 → [-1,1]
        bpy.ops.mesh.primitive_cube_add(size=1, location=(cx, cy, cz))
        ob = bpy.context.active_object
        ob.name = c.get("name") or c["id"]
        ob.scale = (max(0.05, sx), max(0.05, sy), max(0.05, sz))
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        bpy.ops.rigidbody.object_add()
        # Remaining low foundations / anchors stay passive so upper mass can tip about them.
        is_anchor = c.get("anchored") or c.get("role") == "foundation" or c["id"] in anchors
        if is_anchor and c["id"] not in kill_ids and scenario != "E":
            ob.rigid_body.type = "PASSIVE"
        else:
            ob.rigid_body.type = "ACTIVE"
            dens = float(c.get("density") or 2200)
            vol = max(0.01, float(sx) * float(sy) * float(sz))
            ob.rigid_body.mass = max(0.08, vol * (dens / 2200.0) * 1.2)
            ob.rigid_body.friction = 0.7
            ob.rigid_body.restitution = 0.05
            ob.rigid_body.linear_damping = 0.04
            ob.rigid_body.angular_damping = 0.08
        bodies.append(ob)
        body_by_id[c["id"]] = ob
        centers_xy[c["id"]] = (float(cx), float(cy), float(cz))
        half_ext[c["id"]] = (max(0.05, float(sx) * 0.5), max(0.05, float(sy) * 0.5), max(0.05, float(sz) * 0.5))

    # Contact bonds (FIXED constraints) so D tips as masonry instead of sand-pile tip≈0.
    bond_count = _add_contact_bonds(body_by_id, centers_xy, half_ext, pad=0.12)

    # World settings
    scene = bpy.context.scene
    if not scene.rigidbody_world:
        bpy.ops.rigidbody.world_add()
    scene.rigidbody_world.point_cache.frame_start = 1
    return {
        "bodies": bodies,
        "kill_ids": sorted(kill_ids),
        "ground": ground,
        "bonds": bond_count,
    }


def _step(frames: int) -> None:
    import bpy

    scene = bpy.context.scene
    scene.frame_start = 1
    scene.frame_end = frames
    scene.rigidbody_world.point_cache.frame_start = 1
    scene.rigidbody_world.point_cache.frame_end = frames
    # Bake via frame stepping (works headless).
    for f in range(1, frames + 1):
        scene.frame_set(f)
        bpy.context.view_layer.update()


def _setup_camera_lights(bodies) -> None:
    import bpy
    from mathutils import Vector

    if bpy.context.scene.world is None:
        bpy.context.scene.world = bpy.data.worlds.new("World")
    world = bpy.context.scene.world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.14, 0.13, 0.12, 1)
        bg.inputs[1].default_value = 0.55

    min_c = [1e9, 1e9, 1e9]
    max_c = [-1e9, -1e9, -1e9]
    for ob in bodies:
        for corner in ob.bound_box:
            w = ob.matrix_world @ Vector(corner)
            for i in range(3):
                min_c[i] = min(min_c[i], float(w[i]))
                max_c[i] = max(max_c[i], float(w[i]))
    cx = (min_c[0] + max_c[0]) * 0.5
    cy = (min_c[1] + max_c[1]) * 0.5
    cz = (min_c[2] + max_c[2]) * 0.5
    extent = max(max_c[0] - min_c[0], max_c[1] - min_c[1], max_c[2] - min_c[2], 1.0)

    key = bpy.data.lights.new("Key", "SUN")
    key.energy = 2.4
    key.color = (1.0, 0.94, 0.82)
    key_ob = bpy.data.objects.new("Key", key)
    bpy.context.collection.objects.link(key_ob)
    key_ob.rotation_euler = (math.radians(48), math.radians(12), math.radians(28))

    cam_data = bpy.data.cameras.new("CollapseCam")
    cam = bpy.data.objects.new("CollapseCam", cam_data)
    bpy.context.collection.objects.link(cam)
    dist = extent * 2.35
    cam.location = (cx + dist * 0.72, cy - dist * 0.55, cz + dist * 0.78)
    direction = Vector((cx, cy, cz)) - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = cam


def _render_still(path: Path, size: int) -> None:
    import bpy

    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except Exception:
        scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x = size
    scene.render.resolution_y = size
    scene.render.filepath = str(path)
    path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.render.render(write_still=True)


def run_in_blender(args: argparse.Namespace) -> dict:
    import bpy

    plan = load_plan(args.type, args.seed, args.floors)
    built = _build_scene(plan, args.scenario)
    bodies = built["bodies"]
    renders: dict[str, str] = {}
    if args.render_dir and bodies:
        _setup_camera_lights(bodies)
        before = Path(args.render_dir) / f"{args.type}_{args.seed}_{args.scenario}_before.png"
        _render_still(before, args.render_size)
        renders["before"] = str(before.relative_to(ROOT)) if before.is_relative_to(ROOT) else str(before)
    com0 = _center_mass(bodies)
    _step(args.frames)
    com1 = _center_mass(bodies)
    if args.render_dir and bodies:
        after = Path(args.render_dir) / f"{args.type}_{args.seed}_{args.scenario}_after.png"
        _render_still(after, args.render_size)
        renders["after"] = str(after.relative_to(ROOT)) if after.is_relative_to(ROOT) else str(after)

    drop = 0.0
    tip = 0.0
    lever = 0.0
    if com0 and com1:
        # Z-up: drop is decrease in Z.
        drop = max(0.0, com0[2] - com1[2])
        dx = com1[0] - com0[0]
        dy = com1[1] - com0[1]
        lever = math.hypot(dx, dy)
        # Tip angle approx from horizontal travel vs original height above ground.
        h0 = max(0.05, com0[2])
        tip = math.degrees(math.atan2(lever, h0))

    # Active bodies that fell below a threshold count as collapsed mass.
    fallen = 0
    active = 0
    for ob in bodies:
        if not ob.rigid_body or ob.rigid_body.type != "ACTIVE":
            continue
        active += 1
        if ob.matrix_world.translation.z < 0.35:
            fallen += 1

    if args.scenario == "E":
        ok = drop >= 0.45 or (active > 0 and fallen / active >= 0.45) or tip >= 20
    elif args.scenario == "F":
        ok = drop >= 0.2 or tip >= 8 or lever >= 0.25
    else:  # D — tip/lever from bonded masonry, or strong COM drop
        ok = tip >= 8 or lever >= 0.35 or drop >= 0.8

    report = {
        "ok": bool(ok),
        "method": "blender_bullet_rigidbody",
        "type": args.type,
        "seed": args.seed,
        "scenario": args.scenario,
        "frames": args.frames,
        "killed_supports": built["kill_ids"],
        "bodies": len(bodies),
        "active": active,
        "fallen": fallen,
        "bonds": int(built.get("bonds") or 0),
        "com_before": [round(v, 4) for v in com0] if com0 else None,
        "com_after": [round(v, 4) for v in com1] if com1 else None,
        "com_drop_m": round(drop, 4),
        "tip_deg_approx": round(tip, 2),
        "lever_m": round(lever, 4),
        "note": "Blender Bullet evidence — Unity PhysX PlayMode still required for destruction_physx_gate.py",
        "blender": bpy.app.version_string,
        "renders": renders or None,
    }
    args.out.parent.mkdir(parents=True, exist_ok=True)
    args.out.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("WROTE", args.out)
    print(json.dumps(report, indent=2))
    return report


def main() -> int:
    args = _parse_args()
    if not _is_blender():
        print(
            "Run inside Blender:\n"
            "  blender --background --factory-startup --python "
            "tools/asset_factory/simulate_blender_phys_collapse.py -- "
            f"--type {args.type} --seed {args.seed} --scenario {args.scenario} --out {args.out}",
            file=sys.stderr,
        )
        return 2
    report = run_in_blender(args)
    return 0 if report.get("ok") else 1


if __name__ == "__main__":
    raise SystemExit(main())
