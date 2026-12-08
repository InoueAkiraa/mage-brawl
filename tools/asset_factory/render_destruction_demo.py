#!/usr/bin/env python3
"""Headless visual proof of localized destruction (no Unity/PhysX).

Loads a factory FBX + manifest, removes chunks near an impact sphere (same
criteria as simulate_destruction), and renders before/after previews.

Example:
  blender --background --factory-startup --python tools/asset_factory/render_destruction_demo.py -- \\
    --fbx unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42.fbx \\
    --manifest unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42.manifest.json \\
    --out-dir docs/unity/media
"""
from __future__ import annotations
import argparse
import json
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def load_manifest(path: Path) -> dict:
    return json.loads(path.read_text())


def impact_broken_ids(plan: dict, point, radius: float, intensity: float) -> set[str]:
    broken = set()
    for c in plan.get("chunks") or []:
        cx, cy, cz = c["center"]
        dx, dy, dz = cx - point[0], cy - point[1], cz - point[2]
        dist = math.sqrt(dx * dx + dy * dy + dz * dz)
        if dist > radius:
            continue
        falloff = 1.0 - min(1.0, dist / max(1e-6, radius))
        need = float(c.get("strength", 1.0)) * 0.55
        if intensity * falloff >= need * 0.35:
            broken.add(c["id"])
    return broken


def setup_scene(bpy, fbx: Path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if bpy.context.scene.world is None:
        bpy.context.scene.world = bpy.data.worlds.new("World")
    world = bpy.context.scene.world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.12, 0.11, 0.1, 1)
        bg.inputs[1].default_value = 0.6
    bpy.ops.import_scene.fbx(filepath=str(fbx))
    return [o for o in bpy.context.scene.objects if o.type == "MESH"]


def frame_camera(bpy, meshes):
    min_c = [1e9, 1e9, 1e9]
    max_c = [-1e9, -1e9, -1e9]
    Vector = __import__("mathutils").Vector
    for o in meshes:
        if o.name.startswith("Wear_"):
            continue
        for corner in o.bound_box:
            w = o.matrix_world @ Vector(corner)
            for i in range(3):
                min_c[i] = min(min_c[i], w[i])
                max_c[i] = max(max_c[i], w[i])
    cx = (min_c[0] + max_c[0]) * 0.5
    cy = (min_c[1] + max_c[1]) * 0.5
    cz = (min_c[2] + max_c[2]) * 0.5
    extent = max(max_c[0] - min_c[0], max_c[1] - min_c[1], max_c[2] - min_c[2], 1.0)

    key = bpy.data.lights.new("Key", "SUN")
    key.energy = 2.2
    key.color = (1.0, 0.92, 0.78)
    key_ob = bpy.data.objects.new("Key", key)
    bpy.context.collection.objects.link(key_ob)
    key_ob.rotation_euler = (math.radians(45), math.radians(15), math.radians(35))

    cam_data = bpy.data.cameras.new("DemoCam")
    cam = bpy.data.objects.new("DemoCam", cam_data)
    bpy.context.collection.objects.link(cam)
    dist = extent * 2.4
    cam.location = (cx + dist * 0.7, cy + dist * 0.45, cz + dist * 0.85)
    direction = Vector((cx, cy, cz)) - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = cam
    return extent, (cx, cy, cz)


def render(bpy, out: Path, size: int):
    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except Exception:
        scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x = size
    scene.render.resolution_y = size
    scene.render.filepath = str(out)
    out.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.render.render(write_still=True)


def main(argv=None):
    p = argparse.ArgumentParser()
    p.add_argument("--fbx", type=Path, required=True)
    p.add_argument("--manifest", type=Path, default=None)
    p.add_argument("--out-dir", type=Path, default=ROOT / "docs/unity/media")
    p.add_argument("--size", type=int, default=768)
    p.add_argument("--radius", type=float, default=0.75)
    p.add_argument("--intensity", type=float, default=36.0)
    args = p.parse_args(argv)

    try:
        import bpy
    except ImportError:
        raise SystemExit("bpy required — run under Blender")

    fbx = args.fbx
    man = args.manifest or fbx.with_suffix(".manifest.json")
    if not fbx.exists() or not man.exists():
        raise SystemExit(f"missing fbx/manifest: {fbx} {man}")

    plan = load_manifest(man)
    # Impact near wall center (Blender Z-up in plan centers: x,y,z with y thickness)
    chunks = plan.get("chunks") or []
    if not chunks:
        raise SystemExit("empty manifest")
    cx = sum(c["center"][0] for c in chunks) / len(chunks)
    cy = sum(c["center"][1] for c in chunks) / len(chunks)
    cz = sum(c["center"][2] for c in chunks) / len(chunks)
    point = (cx, cy, cz)
    broken = impact_broken_ids(plan, point, args.radius, args.intensity)
    if not broken:
        # Fall back to nearest chunk only
        nearest = min(chunks, key=lambda c: sum((c["center"][i] - point[i]) ** 2 for i in range(3)))
        broken = {nearest["id"]}

    meshes = setup_scene(bpy, fbx)
    frame_camera(bpy, meshes)
    stem = fbx.stem
    before = args.out_dir / f"{stem}_destruction_before.png"
    after = args.out_dir / f"{stem}_destruction_after.png"
    render(bpy, before, args.size)

    # Delete meshes whose chunk_id is broken (or name match Block_*)
    id_to_name = {c["id"]: c["name"] for c in chunks}
    kill_names = {id_to_name[i] for i in broken if i in id_to_name}
    removed = 0
    for o in list(bpy.context.scene.objects):
        if o.type != "MESH":
            continue
        cid = o.get("chunk_id")
        if (cid and cid in broken) or o.name in kill_names:
            bpy.data.objects.remove(o, do_unlink=True)
            removed += 1

    render(bpy, after, args.size)
    report = {
        "ok": True,
        "fbx": str(fbx),
        "broken_chunks": len(broken),
        "removed_meshes": removed,
        "before": str(before),
        "after": str(after),
        "impact": {"point": list(point), "radius": args.radius, "intensity": args.intensity},
        "localized": len(broken) < max(3, len(chunks) // 2),
    }
    report_path = args.out_dir / f"{stem}_destruction_demo.json"
    report_path.write_text(json.dumps(report, indent=2) + "\n")
    print(json.dumps(report))
    return 0 if report["localized"] and removed > 0 else 2


if __name__ == "__main__":
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = argv[1:]
    raise SystemExit(main(argv))
