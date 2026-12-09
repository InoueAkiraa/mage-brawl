#!/usr/bin/env python3
"""Headless Blender preview render for a factory FBX (production pipeline only).

Example:
  blender --background --factory-startup --python tools/asset_factory/render_preview.py -- \\
    --fbx unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42.fbx \\
    --out unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42_preview.png
"""
from __future__ import annotations
import argparse
import math
import sys
from pathlib import Path


def main(argv=None):
    p = argparse.ArgumentParser()
    p.add_argument("--fbx", type=Path, required=True)
    p.add_argument("--out", type=Path, required=True)
    p.add_argument("--size", type=int, default=768)
    args = p.parse_args(argv)

    try:
        import bpy
    except ImportError:
        raise SystemExit("bpy required — run under Blender")

    bpy.ops.wm.read_factory_settings(use_empty=True)
    if bpy.context.scene.world is None:
        bpy.context.scene.world = bpy.data.worlds.new("World")
    world = bpy.context.scene.world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.12, 0.11, 0.1, 1)
        bg.inputs[1].default_value = 0.6

    fbx = Path(args.fbx)
    if not fbx.exists():
        raise SystemExit(f"missing fbx {fbx}")
    bpy.ops.import_scene.fbx(filepath=str(fbx))

    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    if not meshes:
        raise SystemExit("no meshes after import")

    # Bounds
    min_c = [1e9, 1e9, 1e9]
    max_c = [-1e9, -1e9, -1e9]
    for o in meshes:
        for corner in o.bound_box:
            w = o.matrix_world @ __import__("mathutils").Vector(corner)
            for i in range(3):
                min_c[i] = min(min_c[i], w[i])
                max_c[i] = max(max_c[i], w[i])
    cx = (min_c[0] + max_c[0]) * 0.5
    cy = (min_c[1] + max_c[1]) * 0.5
    cz = (min_c[2] + max_c[2]) * 0.5
    extent = max(max_c[0] - min_c[0], max_c[1] - min_c[1], max_c[2] - min_c[2], 1.0)

    # Warm key light (Citadel golden-hour feel) + cool fill
    key = bpy.data.lights.new("Key", "SUN")
    key.energy = 2.2
    key.color = (1.0, 0.92, 0.78)
    key_ob = bpy.data.objects.new("Key", key)
    bpy.context.collection.objects.link(key_ob)
    key_ob.rotation_euler = (math.radians(45), math.radians(15), math.radians(35))

    fill = bpy.data.lights.new("Fill", "AREA")
    fill.energy = 40
    fill.color = (0.55, 0.65, 0.85)
    fill.size = extent
    fill_ob = bpy.data.objects.new("Fill", fill)
    bpy.context.collection.objects.link(fill_ob)
    fill_ob.location = (cx - extent, cy + extent * 0.5, cz + extent)

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    bpy.context.collection.objects.link(cam)
    dist = extent * 2.4
    cam.location = (cx + dist * 0.7, cy + dist * 0.45, cz + dist * 0.85)
    direction = __import__("mathutils").Vector((cx, cy, cz)) - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = cam

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT" if hasattr(bpy.types, "EEVEE") or True else "BLENDER_WORKBENCH"
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except Exception:
        scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x = args.size
    scene.render.resolution_y = args.size
    scene.render.filepath = str(args.out)
    args.out.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.render.render(write_still=True)
    print({"ok": True, "preview": str(args.out), "meshes": len(meshes), "extent": round(extent, 3)})
    return 0


if __name__ == "__main__":
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = argv[1:]
    raise SystemExit(main(argv))
