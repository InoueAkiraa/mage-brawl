#!/usr/bin/env python3
"""Convert an existing mesh (OBJ/FBX) into a destruction.manifest.v1 plan for review.

Does NOT invent structural roles blindly. Emits a validation report; ready=false unless
geometry checks pass and roles are provided via --roles-json or heuristics tagged OK.

Usage:
  blender --background --factory-startup --python tools/asset_factory/convert_external.py -- \\
    --input path/to/model.fbx --out unity/Assets/BrawlArcano/Art/Generated/External/foo --seed 1
"""
from __future__ import annotations
import argparse
import hashlib
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools" / "art_pipeline"))
sys.path.insert(0, str(Path(__file__).resolve().parent))


def validate_mesh_object(ob) -> list[str]:
    issues = []
    me = ob.data
    if me is None:
        return ["no_mesh_data"]
    if len(me.polygons) == 0:
        issues.append("empty_mesh")
    # Non-manifold edges
    import bmesh

    bm = bmesh.new()
    bm.from_mesh(me)
    bm.edges.ensure_lookup_table()
    non_manifold = sum(1 for e in bm.edges if not e.is_manifold)
    if non_manifold > 0:
        issues.append(f"non_manifold_edges:{non_manifold}")
    # Thin volume heuristic via bbox
    dims = ob.dimensions
    if min(dims) < 0.02:
        issues.append("too_thin_for_destruction")
    bm.free()
    return issues


def heuristic_role(name: str, center_z: float, size) -> str:
    """Conservative name/size heuristics — never claim production-ready without --roles-json."""
    n = (name or "").lower()
    sx, sy, sz = size
    if any(k in n for k in ("found", "plinth", "base", "footing", "slab")) or center_z < 0.35:
        return "foundation"
    if any(k in n for k in ("column", "pillar", "pilaster", "colon")):
        return "column"
    if any(k in n for k in ("beam", "lintel", "joist", "arch")):
        return "beam"
    if any(k in n for k in ("roof", "eave", "gable", "tile")):
        return "roof"
    if any(k in n for k in ("ornament", "trim", "cornice", "mould", "mold", "relief")):
        return "ornament"
    if any(k in n for k in ("door", "gate")):
        return "door"
    if any(k in n for k in ("window", "glazing", "pane")):
        return "window"
    # Flat wide short → floor plate; tall thin → wall
    if sz < 0.35 and sx > 1.2 and sy > 1.2:
        return "floor"
    if sz > 1.2 and min(sx, sy) < 0.55:
        return "infill_wall"
    return "infill_wall"


def main(argv=None):
    p = argparse.ArgumentParser()
    p.add_argument("--input", type=Path, required=True)
    p.add_argument("--out", type=Path, required=True)
    p.add_argument("--seed", type=int, default=1)
    p.add_argument("--roles-json", type=Path, default=None, help="Optional map {object_name: role}")
    p.add_argument("--plan-only", action="store_true")
    args = p.parse_args(argv)

    roles = {}
    if args.roles_json and args.roles_json.exists():
        roles = json.loads(args.roles_json.read_text())

    try:
        import bpy
    except ImportError:
        raise SystemExit("convert_external requires Blender bpy")

    bpy.ops.wm.read_factory_settings(use_empty=True)
    src = args.input
    if not src.exists():
        raise SystemExit(f"missing input {src}")
    if src.suffix.lower() == ".fbx":
        bpy.ops.import_scene.fbx(filepath=str(src))
    elif src.suffix.lower() == ".obj":
        bpy.ops.wm.obj_import(filepath=str(src))
    else:
        raise SystemExit("supported: .fbx .obj")

    chunks = []
    report_issues = []
    cid = 0
    for ob in list(bpy.context.scene.objects):
        if ob.type != "MESH":
            continue
        issues = validate_mesh_object(ob)
        report_issues.extend(f"{ob.name}:{i}" for i in issues)
        bb = [ob.matrix_world @ v.co for v in ob.data.vertices] if ob.data.vertices else []
        if not bb:
            continue
        xs, ys, zs = zip(*[(v.x, v.y, v.z) for v in bb])
        cx, cy, cz = (min(xs) + max(xs)) * 0.5, (min(ys) + max(ys)) * 0.5, (min(zs) + max(zs)) * 0.5
        sx, sy, sz = max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs)
        size = (max(0.05, sx), max(0.05, sy), max(0.05, sz))
        role = roles.get(ob.name) if roles else None
        if not role:
            role = heuristic_role(ob.name, cz, size)
        structural = role not in ("ornament", "door", "window")
        anchored = role == "foundation" or cz < 0.4
        chunk_id = f"ext_{args.seed:08x}_{cid:04d}"
        chunks.append(
            {
                "id": chunk_id,
                "name": ob.name if ob.name.startswith("Block_") else f"Block_Damage_{cid:03d}",
                "role": role,
                "structural": structural,
                "material": "CitadelAshlar",
                "level": 3,
                "center": [round(cx, 4), round(cy, 4), round(cz, 4)],
                "size": [round(size[0], 4), round(size[1], 4), round(size[2], 4)],
                "bevel": 0.02,
                "strength": 1.0 if structural else 0.4,
                "density": 2200.0,
                "anchored": anchored,
                "source_object": ob.name,
                "role_source": "roles_json" if ob.name in roles else "heuristic",
            }
        )
        # rename for Unity convention
        if not ob.name.startswith("Block_"):
            ob.name = chunks[-1]["name"]
        ob["chunk_id"] = chunk_id
        ob["role"] = role
        cid += 1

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
                bonds.append({"a": a["id"], "b": b["id"], "kind": "contact", "strength": 0.8, "area": 0.05})

    ready = len(chunks) > 0 and not any("too_thin" in i or "empty_mesh" in i for i in report_issues)
    if not roles:
        report_issues.append(
            "roles_heuristic_only:provide --roles-json to confirm structural roles for production readiness"
        )
        ready = False
    elif any(c.get("role_source") == "heuristic" for c in chunks):
        report_issues.append("partial_roles:some objects missing from --roles-json used heuristics")
        ready = False

    params = {"type": "external", "seed": args.seed, "source": str(src)}
    digest = hashlib.sha256(repr(sorted(params.items())).encode()).hexdigest()[:16]
    plan = {
        "schema_version": 1,
        "schema": "destruction.manifest.v1",
        "generator": "external_convert",
        "generator_version": 1,
        "params": params,
        "input_hash": digest,
        "chunks": chunks,
        "bonds": bonds,
        "anchors": [c["id"] for c in chunks if c.get("anchored")],
        "materials": ["CitadelAshlar", "BrokenInterior"],
        "validation": {"ready": ready, "issues": report_issues},
    }

    out = args.out
    out.parent.mkdir(parents=True, exist_ok=True)
    manifest = Path(str(out) + ".manifest.json")
    report = Path(str(out) + ".validation.json")
    report.write_text(json.dumps(plan["validation"], indent=2) + "\n")
    if args.plan_only:
        manifest.write_text(json.dumps(plan, indent=2) + "\n")
        print(json.dumps({"ok": True, "ready": ready, "chunks": len(chunks), "manifest": str(manifest)}))
        return 0 if ready else 2

    fbx = out.with_suffix(".fbx")
    bpy.ops.export_scene.fbx(
        filepath=str(fbx),
        object_types={"MESH", "EMPTY"},
        axis_forward="-Z",
        axis_up="Y",
        apply_unit_scale=True,
        add_leaf_bones=False,
        bake_anim=False,
    )
    manifest.write_text(json.dumps(plan, indent=2) + "\n")
    print(json.dumps({"ok": True, "ready": ready, "fbx": str(fbx), "chunks": len(chunks), "issues": report_issues}))
    return 0 if ready else 2


if __name__ == "__main__":
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = argv[1:]
    raise SystemExit(main(argv))
