#!/usr/bin/env python3
"""Destructible Asset Factory CLI (Blender headless or plan-only).

Examples:
  blender --background --factory-startup --python tools/asset_factory/generate_asset.py -- \\
    --type stone_wall --seed 42 --out art-review/asset-factory/wall_42

  python3 tools/asset_factory/generate_asset.py --type stone_wall --seed 42 --plan-only \\
    --out art-review/asset-factory/wall_42
"""
from __future__ import annotations
import argparse
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools" / "art_pipeline"))
sys.path.insert(0, str(Path(__file__).resolve().parent))


def main(argv=None):
    p = argparse.ArgumentParser(description="Destructible Asset Factory")
    p.add_argument(
        "--type",
        default="stone_wall",
        choices=[
            "stone_wall",
            "wood_wall",
            "pillar",
            "wizard_tower",
            "bridge",
            "glass_panel",
            "medieval_house",
            "curtain_wall",
            "ruins",
            "gate",
            "stairs",
            "door",
            "window",
            "foundation",
            "beam",
            "roof",
            "floor",
        ],
    )
    p.add_argument("--seed", type=int, default=42)
    p.add_argument("--width", type=float, default=4.0)
    p.add_argument("--height", type=float, default=2.8)
    p.add_argument("--thickness", type=float, default=0.55)
    p.add_argument("--radius", type=float, default=0.38)
    p.add_argument("--floors", type=int, default=3)
    p.add_argument("--out", type=Path, required=True, help="Output stem path (no extension)")
    p.add_argument("--plan-only", action="store_true", help="Write manifest without Blender")
    p.add_argument("--profile", type=Path, default=None)
    args = p.parse_args(argv)

    from art_style.load_profile import load as load_profile

    profile = load_profile(args.profile)
    out = args.out
    out.parent.mkdir(parents=True, exist_ok=True)
    fbx = out.with_suffix(".fbx")
    manifest = Path(str(out) + ".manifest.json")

    if args.type == "stone_wall":
        from generators.stone_wall import plan_wall, build_blender

        plan = plan_wall(
            seed=args.seed,
            width=args.width,
            height=args.height,
            thickness=args.thickness,
            profile=profile,
        )
    elif args.type == "wood_wall":
        from generators.wood_wall import plan_wall, build_blender

        plan = plan_wall(
            seed=args.seed,
            width=args.width,
            height=args.height,
            thickness=min(args.thickness, 0.32),
            profile=profile,
        )
    elif args.type == "pillar":
        from generators.pillar import plan_pillar as plan_wall, build_blender

        plan = plan_wall(seed=args.seed, height=args.height, radius=args.radius, profile=profile)
    elif args.type == "wizard_tower":
        from generators.wizard_tower import plan_tower as plan_wall, build_blender

        plan = plan_wall(
            seed=args.seed,
            floors=max(1, args.floors),
            outer_radius=max(1.8, args.width * 0.55),
            floor_height=max(2.6, args.height / max(1, args.floors)),
            wall_thickness=args.thickness,
            profile=profile,
        )
    elif args.type == "bridge":
        from generators.bridge import plan_bridge as plan_wall, build_blender

        plan = plan_wall(
            seed=args.seed,
            length=max(4.0, args.width * 2.0),
            width=max(1.6, args.thickness * 3.5),
            deck_z=max(1.4, args.height * 0.7),
            profile=profile,
        )
    elif args.type == "glass_panel":
        from generators.glass_panel import plan_panel as plan_wall, build_blender

        plan = plan_wall(
            seed=args.seed,
            width=max(1.0, args.width * 0.35),
            height=max(1.2, args.height * 0.65),
            thickness=0.06,
            profile=profile,
        )
    elif args.type == "medieval_house":
        from generators.medieval_house import plan_house as plan_wall, build_blender

        # CLI --width/--height map to house footprint; keep generator defaults when unchanged.
        house_w = 5.0 if args.width == 4.0 else args.width
        house_h = 2.8 if args.height == 2.8 else args.height
        plan = plan_wall(
            seed=args.seed,
            width=house_w,
            depth=max(3.5, house_w * 0.84),
            wall_h=house_h,
            thickness=args.thickness if args.thickness != 0.55 else 0.5,
            profile=profile,
        )
    elif args.type == "curtain_wall":
        from generators.curtain_wall import plan_wall, build_blender

        length = 10.0 if args.width == 4.0 else max(6.0, args.width)
        height = 4.5 if args.height == 2.8 else max(3.5, args.height)
        thickness = 0.9 if args.thickness == 0.55 else max(0.7, args.thickness)
        plan = plan_wall(seed=args.seed, length=length, height=height, thickness=thickness, profile=profile)
    elif args.type == "ruins":
        from generators.ruins import plan_ruins as plan_wall, build_blender

        plan = plan_wall(
            seed=args.seed,
            width=6.0 if args.width == 4.0 else args.width,
            depth=5.0,
            height=args.height,
            profile=profile,
        )
    elif args.type == "gate":
        from generators.gate import plan_gate as plan_wall, build_blender

        plan = plan_wall(
            seed=args.seed,
            opening=2.4 if args.width == 4.0 else max(1.6, args.width * 0.6),
            height=3.6 if args.height == 2.8 else args.height,
            thickness=0.7 if args.thickness == 0.55 else args.thickness,
            profile=profile,
        )
    elif args.type == "stairs":
        from generators.stairs import plan_stairs as plan_wall, build_blender

        plan = plan_wall(
            seed=args.seed,
            steps=12 if args.width == 4.0 else max(8, int(args.width * 2)),
            width=1.4 if args.thickness == 0.55 else max(1.0, args.thickness * 2),
            profile=profile,
        )
    elif args.type == "door":
        from generators.door import plan_door as plan_wall, build_blender

        plan = plan_wall(
            seed=args.seed,
            width=1.1 if args.width == 4.0 else args.width,
            height=2.2 if args.height == 2.8 else args.height,
            thickness=0.12,
            profile=profile,
        )
    elif args.type == "window":
        from generators.window import plan_window as plan_wall, build_blender

        plan = plan_wall(
            seed=args.seed,
            width=1.2 if args.width == 4.0 else max(0.8, args.width * 0.3),
            height=1.5 if args.height == 2.8 else max(1.0, args.height * 0.55),
            thickness=0.08,
            profile=profile,
        )
    elif args.type == "foundation":
        from generators.foundation import plan_foundation as plan_wall, build_blender

        plan = plan_wall(
            seed=args.seed,
            width=args.width,
            height=0.55 if args.height == 2.8 else min(1.2, args.height),
            thickness=max(args.thickness, args.width),
            profile=profile,
        )
    elif args.type == "beam":
        from generators.beam import plan_beam as plan_wall, build_blender

        plan = plan_wall(
            seed=args.seed,
            length=max(2.0, args.width),
            width=0.22,
            height=0.28 if args.height == 2.8 else min(0.4, args.height),
            profile=profile,
        )
    elif args.type == "roof":
        from generators.roof import plan_roof as plan_wall, build_blender

        plan = plan_wall(
            seed=args.seed,
            width=5.0 if args.width == 4.0 else args.width,
            depth=4.0,
            pitch=0.55,
            profile=profile,
        )
    elif args.type == "floor":
        from generators.floor import plan_floor as plan_wall, build_blender

        plan = plan_wall(
            seed=args.seed,
            width=5.0 if args.width == 4.0 else args.width,
            depth=5.0,
            thickness=0.28,
            profile=profile,
        )
    else:
        raise SystemExit(f"Unknown type {args.type}")

    if args.plan_only:
        manifest.write_text(json.dumps(plan, indent=2) + "\n", encoding="utf-8")
        print(json.dumps({"ok": True, "mode": "plan", "manifest": str(manifest), "chunks": len(plan["chunks"])}))
        return 0

    try:
        import bpy  # noqa: F401
    except ImportError:
        raise SystemExit("bpy not available; run under Blender or pass --plan-only")

    result = build_blender(plan, fbx, manifest)
    report = {
        "ok": True,
        "mode": "blender",
        "fbx": result["fbx"],
        "manifest": str(manifest),
        "chunks": result["chunks"],
        "bonds": result["bonds"],
        "seed": args.seed,
        "type": args.type,
    }
    Path(str(out) + ".report.json").write_text(json.dumps(report, indent=2) + "\n")
    print(json.dumps(report))
    return 0


if __name__ == "__main__":
    # When launched via Blender, strip argv before/after --
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = argv[1:]
    raise SystemExit(main(argv))
