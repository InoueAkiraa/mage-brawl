#!/usr/bin/env python3
"""Headless visual proof of localized destruction / structural collapse (no Unity/PhysX).

Loads a factory FBX + manifest, applies the same A–H graph rules as
simulate_destruction (plus material-contrast G / doorway H), and renders before/after.

Examples:
  blender --background --factory-startup --python tools/asset_factory/render_destruction_demo.py -- \\
    --fbx unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42.fbx --scenario A

  blender --background --factory-startup --python tools/asset_factory/render_destruction_demo.py -- \\
    --fbx unity/Assets/BrawlArcano/Art/Generated/Buildings/bridge_21.fbx --scenario F
"""
from __future__ import annotations
import argparse
import json
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).resolve().parent))


def load_manifest(path: Path) -> dict:
    return json.loads(path.read_text())


def broken_for_scenario(plan: dict, scenario: str, radius: float, intensity: float) -> tuple[set[str], dict]:
    """Return chunk ids to remove + metadata, mirroring simulate_destruction."""
    from simulate_destruction import Sim

    chunks = plan.get("chunks") or []
    meta: dict = {"scenario": scenario}
    if scenario == "A":
        xs = [c["center"][0] for c in chunks]
        ys = [c["center"][1] for c in chunks]
        zs = [c["center"][2] for c in chunks]
        point = [(min(xs) + max(xs)) * 0.5, (min(ys) + max(ys)) * 0.5, (min(zs) + max(zs)) * 0.5]
        sim = Sim(plan)
        # Direct hits only — cascade collapse is scenario C/E; A must stay a localized hole.
        broken = set(sim.apply_impact(point, radius=radius, intensity=intensity))
        if not broken:
            nearest = min(chunks, key=lambda c: sum((c["center"][i] - point[i]) ** 2 for i in range(3)))
            point = list(nearest["center"])
            broken = set(sim.apply_impact(point, radius=radius, intensity=intensity))
        meta.update({"point": point, "radius": radius, "intensity": intensity, "localized": True})
        return broken, meta

    if scenario == "B":
        # Successive localized hits (Test B) — two impacts, keep survivors.
        xs = [c["center"][0] for c in chunks]
        ys = [c["center"][1] for c in chunks]
        zs = [c["center"][2] for c in chunks]
        spans = sorted(max(c["size"][0], c["size"][2]) for c in chunks)
        r = max(0.65, spans[len(spans) // 2] * 0.8)
        p1 = [(min(xs) + max(xs)) * 0.5, (min(ys) + max(ys)) * 0.5, (min(zs) + max(zs)) * 0.5]
        sim = Sim(plan)
        b1 = set(sim.apply_impact(p1, radius=r, intensity=28))
        if not b1:
            nearest = min(chunks, key=lambda c: sum((c["center"][i] - p1[i]) ** 2 for i in range(3)))
            p1 = list(nearest["center"])
            b1 = set(sim.apply_impact(p1, radius=r, intensity=28))
        alive = [c for c in sim.chunks.values() if c["alive"]]
        p2 = [p1[0] + r * 1.15, p1[1], p1[2]]
        if alive:
            nearest2 = min(alive, key=lambda c: sum((c["center"][i] - p2[i]) ** 2 for i in range(3)))
            p2 = list(nearest2["center"])
        b2 = set(sim.apply_impact(p2, radius=r, intensity=28))
        broken = {cid for cid, c in sim.chunks.items() if not c["alive"]}
        meta.update({"point": p2, "radius": r, "hit1": len(b1), "hit2": len(b2), "successive": True})
        return broken, meta

    if scenario == "G":
        # Material contrast probe: mid-face impact (wood vs glass compared across FBX stems).
        xs = [c["center"][0] for c in chunks]
        ys = [c["center"][1] for c in chunks]
        zs = [c["center"][2] for c in chunks]
        point = [(min(xs) + max(xs)) * 0.5, (min(ys) + max(ys)) * 0.5, (min(zs) + max(zs)) * 0.5]
        sim = Sim(plan)
        broken = set(sim.apply_impact(point, radius=max(0.55, radius * 0.85), intensity=22))
        if not broken:
            nearest = min(chunks, key=lambda c: sum((c["center"][i] - point[i]) ** 2 for i in range(3)))
            point = list(nearest["center"])
            broken = set(sim.apply_impact(point, radius=0.7, intensity=22))
        meta.update({"point": point, "radius": 0.7, "intensity": 22, "material_contrast": True})
        return broken, meta

    if scenario == "H":
        # Doorway / passage: clear a frontal mid-band cavity (house / gate).
        xs = [c["center"][0] for c in chunks]
        ys = [c["center"][1] for c in chunks]
        zs = [c["center"][2] for c in chunks]
        mid_x = (min(xs) + max(xs)) * 0.5
        mid_y = (min(ys) + max(ys)) * 0.5
        span_x = max(0.35, (max(xs) - min(xs)) * 0.18)
        span_z = max(0.4, (max(zs) - min(zs)) * 0.45)
        z_lo = min(zs) + (max(zs) - min(zs)) * 0.08
        door = []
        for c in chunks:
            cx, cy, cz = c["center"]
            if abs(cx - mid_x) <= span_x and abs(cy - mid_y) <= span_x * 1.4 and z_lo <= cz <= z_lo + span_z:
                door.append(c["id"])
        if len(door) < 2:
            # Fallback: lowest front row nearest mid_x.
            ordered = sorted(chunks, key=lambda c: (c["center"][2], abs(c["center"][0] - mid_x)))
            door = [c["id"] for c in ordered[: max(3, len(ordered) // 8)]]
        sim = Sim(plan)
        for cid in door:
            sim.kill(cid)
        broken = {cid for cid, c in sim.chunks.items() if not c["alive"]}
        meta.update({"door_ids": door, "doorway": True})
        return broken, meta

    sim = Sim(plan)
    if scenario == "C":
        foundations = [c["id"] for c in chunks if c.get("role") == "foundation" or c.get("anchored")]
        for fid in foundations[: max(1, len(foundations) // 2)]:
            sim.kill(fid)
        meta["killed_foundations"] = foundations[: max(1, len(foundations) // 2)]
    elif scenario == "D":
        foundations = [c for c in chunks if c.get("role") == "foundation" or c.get("anchored")]
        if len(foundations) < 2:
            # Fall back to lowest half of chunks by height (Z)
            ordered = sorted(chunks, key=lambda c: c["center"][2])
            foundations = ordered[: max(1, len(ordered) // 4)]
        xs = [c["center"][0] for c in foundations]
        mid = (min(xs) + max(xs)) * 0.5
        killed = []
        for c in foundations:
            if c["center"][0] <= mid:
                sim.kill(c["id"])
                killed.append(c["id"])
        meta["killed_base"] = killed
    elif scenario == "E":
        for fid in list(sim.anchors):
            sim.kill(fid)
        meta["killed_anchors"] = list(sim.anchors) if hasattr(sim, "anchors") else []
    elif scenario == "F":
        # Bridge / cantilever: kill one side of piers/foundations (unsupported span).
        piers = [c for c in chunks if c.get("role") in ("foundation", "pier", "pillar") or c.get("anchored")]
        if len(piers) < 2:
            ordered = sorted(chunks, key=lambda c: c["center"][2])
            piers = ordered[: max(1, len(ordered) // 3)]
        xs = [c["center"][0] for c in piers]
        mid = (min(xs) + max(xs)) * 0.5
        killed = []
        for c in piers:
            if c["center"][0] <= mid:
                sim.kill(c["id"])
                killed.append(c["id"])
        meta["killed_piers"] = killed
    else:
        raise SystemExit(f"unknown scenario {scenario}")

    broken = {cid for cid, c in sim.chunks.items() if not c["alive"]}
    meta["collapse"] = True
    return broken, meta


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
    p.add_argument("--scenario", choices=["A", "B", "C", "D", "E", "F", "G", "H"], default="A")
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
    chunks = plan.get("chunks") or []
    if not chunks:
        raise SystemExit("empty manifest")

    broken, meta = broken_for_scenario(plan, args.scenario, args.radius, args.intensity)
    if not broken:
        raise SystemExit(f"scenario {args.scenario} removed nothing")

    meshes = setup_scene(bpy, fbx)
    frame_camera(bpy, meshes)
    stem = fbx.stem
    tag = args.scenario.lower()
    before = args.out_dir / f"{stem}_destruction_{tag}_before.png"
    after = args.out_dir / f"{stem}_destruction_{tag}_after.png"
    # Keep legacy names for scenario A
    if args.scenario == "A":
        before = args.out_dir / f"{stem}_destruction_before.png"
        after = args.out_dir / f"{stem}_destruction_after.png"

    render(bpy, before, args.size)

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
    ok = removed > 0 and (
        (args.scenario == "A" and len(broken) < max(3, len(chunks) // 2))
        or (args.scenario != "A" and len(broken) >= 1)
    )
    report = {
        "ok": ok,
        "scenario": args.scenario,
        "fbx": str(fbx),
        "broken_chunks": len(broken),
        "removed_meshes": removed,
        "total_chunks": len(chunks),
        "before": str(before),
        "after": str(after),
        "meta": meta,
        "localized": args.scenario in ("A", "G", "H") and len(broken) < max(3, len(chunks) // 2),
        "collapse": args.scenario in ("C", "D", "E", "F"),
        "proxy": True,
        "note": "Headless Blender mesh-removal demo — not PhysX PlayMode proof",
    }
    report_path = args.out_dir / f"{stem}_destruction_{tag}_demo.json"
    if args.scenario == "A":
        report_path = args.out_dir / f"{stem}_destruction_demo.json"
    report_path.write_text(json.dumps(report, indent=2) + "\n")
    print(json.dumps(report))
    return 0 if ok else 2


if __name__ == "__main__":
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = argv[1:]
    raise SystemExit(main(argv))
