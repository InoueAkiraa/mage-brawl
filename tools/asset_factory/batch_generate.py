#!/usr/bin/env python3
"""Batch factory generation with incremental cache (skip unchanged input_hash).

Examples:
  python3 tools/asset_factory/batch_generate.py --plan-only --out-dir art-review/asset-factory/batch
  blender --background --factory-startup --python tools/asset_factory/batch_generate.py -- \\
    --out-dir unity/Assets/BrawlArcano/Art/Generated/Buildings
"""
from __future__ import annotations
import argparse
import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).resolve().parent))

DEFAULT_JOBS = [
    {"type": "stone_wall", "seed": 42},
    {"type": "wood_wall", "seed": 7},
    {"type": "pillar", "seed": 11},
    {"type": "wizard_tower", "seed": 99, "floors": 3},
    {"type": "bridge", "seed": 21},
    {"type": "glass_panel", "seed": 3},
    {"type": "medieval_house", "seed": 55},
    {"type": "curtain_wall", "seed": 77},
    {"type": "ruins", "seed": 88},
    {"type": "gate", "seed": 33},
    {"type": "stairs", "seed": 14},
    {"type": "door", "seed": 5},
    {"type": "window", "seed": 8},
    {"type": "foundation", "seed": 2},
    {"type": "beam", "seed": 17},
    {"type": "roof", "seed": 19},
    {"type": "floor", "seed": 27},
]

# Lab / Studio stems (match DestructionLabBuilder + existing FBX names).
STEM_PREFIX = {
    "stone_wall": "wall_stone",
    "wood_wall": "wall_wood",
    "glass_panel": "glass",
    "medieval_house": "house",
    "curtain_wall": "curtain",
}


def stem_for(job_type: str, seed: int) -> str:
    prefix = STEM_PREFIX.get(job_type, job_type)
    return f"{prefix}_{seed:02d}"


def plan_for(job: dict) -> dict:
    t = job["type"]
    seed = int(job.get("seed", 42))
    if t == "stone_wall":
        from generators.stone_wall import plan_wall as plan
        return plan(seed=seed)
    if t == "wood_wall":
        from generators.wood_wall import plan_wall as plan
        return plan(seed=seed)
    if t == "pillar":
        from generators.pillar import plan_pillar as plan
        return plan(seed=seed)
    if t == "wizard_tower":
        from generators.wizard_tower import plan_tower as plan
        return plan(seed=seed, floors=int(job.get("floors", 3)))
    if t == "bridge":
        from generators.bridge import plan_bridge as plan
        return plan(seed=seed)
    if t == "glass_panel":
        from generators.glass_panel import plan_panel as plan
        return plan(seed=seed)
    if t == "medieval_house":
        from generators.medieval_house import plan_house as plan
        return plan(seed=seed)
    if t == "curtain_wall":
        from generators.curtain_wall import plan_wall as plan
        return plan(seed=seed)
    if t == "ruins":
        from generators.ruins import plan_ruins as plan
        return plan(seed=seed)
    if t == "gate":
        from generators.gate import plan_gate as plan
        return plan(seed=seed)
    if t == "stairs":
        from generators.stairs import plan_stairs as plan
        return plan(seed=seed)
    if t == "door":
        from generators.door import plan_door as plan
        return plan(seed=seed)
    if t == "window":
        from generators.window import plan_window as plan
        return plan(seed=seed)
    if t == "foundation":
        from generators.foundation import plan_foundation as plan
        return plan(seed=seed)
    if t == "beam":
        from generators.beam import plan_beam as plan
        return plan(seed=seed)
    if t == "roof":
        from generators.roof import plan_roof as plan
        return plan(seed=seed)
    if t == "floor":
        from generators.floor import plan_floor as plan
        return plan(seed=seed)
    raise SystemExit(f"unknown type {t}")


def bake_hierarchy_for(man: Path, *, max_chunks: int = 12) -> dict | None:
    if not man.exists():
        return None
    from bake_hierarchy import expand

    plan = json.loads(man.read_text())
    roles = {
        "structural_wall",
        "infill_wall",
        "pillar",
        "foundation",
        "beam",
        "floor",
        "coping",
    }
    expanded = expand(plan, roles=roles, max_chunks=max_chunks, seed=int(plan.get("params", {}).get("seed", 0) or 0), max_level=3)
    out = Path(str(man).replace(".manifest.json", ".hier.manifest.json"))
    out.write_text(json.dumps(expanded, indent=2) + "\n")
    return {
        "hier": str(out),
        "expanded_parents": len(expanded.get("hierarchy_bake", {}).get("expanded_parents", [])),
        "chunks": len(expanded.get("chunks", [])),
    }


def main(argv=None):
    p = argparse.ArgumentParser()
    p.add_argument("--out-dir", type=Path, required=True)
    p.add_argument("--plan-only", action="store_true")
    p.add_argument("--force", action="store_true", help="Ignore cache")
    p.add_argument("--with-hierarchy", action="store_true", help="Also write *.hier.manifest.json per asset")
    p.add_argument("--hierarchy-max-chunks", type=int, default=12)
    p.add_argument("--jobs", type=Path, default=None, help="Optional JSON list of jobs")
    args = p.parse_args(argv)
    jobs = json.loads(args.jobs.read_text()) if args.jobs else DEFAULT_JOBS
    args.out_dir.mkdir(parents=True, exist_ok=True)
    cache_path = args.out_dir / "factory_cache.json"
    cache = json.loads(cache_path.read_text()) if cache_path.exists() else {}
    report = []
    for job in jobs:
        t, seed = job["type"], int(job.get("seed", 42))
        stem = args.out_dir / stem_for(t, seed)
        plan = plan_for(job)
        key = f"{t}:{seed}:v{plan.get('generator_version', 1)}"
        prev = cache.get(key, {})
        man = Path(str(stem) + ".manifest.json")
        hash_same = (not args.force) and prev.get("input_hash") == plan["input_hash"]
        if args.plan_only:
            if hash_same and man.exists():
                row = {"type": t, "seed": seed, "status": "cache_hit", "hash": plan["input_hash"]}
            else:
                man.write_text(json.dumps(plan, indent=2) + "\n")
                cache[key] = {"input_hash": plan["input_hash"], "manifest": str(man)}
                row = {"type": t, "seed": seed, "status": "plan", "chunks": len(plan["chunks"]), "hash": plan["input_hash"]}
            if args.with_hierarchy:
                hier = bake_hierarchy_for(man, max_chunks=args.hierarchy_max_chunks)
                if hier:
                    row["hierarchy"] = hier
            report.append(row)
            continue
        cached = hash_same and stem.with_suffix(".fbx").exists()
        if cached:
            row = {"type": t, "seed": seed, "status": "cache_hit", "hash": plan["input_hash"]}
            if args.with_hierarchy:
                hier = bake_hierarchy_for(man if man.exists() else Path(str(stem) + ".manifest.json"), max_chunks=args.hierarchy_max_chunks)
                if hier:
                    row["hierarchy"] = hier
            report.append(row)
            continue
        man.write_text(json.dumps(plan, indent=2) + "\n")
        # Invoke generate_asset under blender when bpy missing
        try:
            import bpy  # noqa: F401
            from generate_asset import main as gen_main

            gen_main(["--type", t, "--seed", str(seed), "--out", str(stem)])
        except ImportError:
            cmd = [
                "blender",
                "--background",
                "--factory-startup",
                "--python",
                str(ROOT / "tools/asset_factory/generate_asset.py"),
                "--",
                "--type",
                t,
                "--seed",
                str(seed),
                "--out",
                str(stem),
            ]
            if "floors" in job:
                cmd.extend(["--floors", str(job["floors"])])
            subprocess.check_call(cmd, cwd=str(ROOT))
        cache[key] = {"input_hash": plan["input_hash"], "fbx": str(stem.with_suffix(".fbx"))}
        row = {"type": t, "seed": seed, "status": "generated", "chunks": len(plan["chunks"]), "hash": plan["input_hash"]}
        if args.with_hierarchy:
            hier = bake_hierarchy_for(man, max_chunks=args.hierarchy_max_chunks)
            if hier:
                row["hierarchy"] = hier
        report.append(row)
    cache_path.write_text(json.dumps(cache, indent=2) + "\n")
    summary = {"ok": True, "jobs": len(jobs), "results": report}
    (args.out_dir / "batch_report.json").write_text(json.dumps(summary, indent=2) + "\n")
    print(json.dumps(summary))
    return 0


if __name__ == "__main__":
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = argv[1:]
    raise SystemExit(main(argv))
