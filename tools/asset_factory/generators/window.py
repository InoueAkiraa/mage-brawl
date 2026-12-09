"""Stone window frame with optional glass panes (uses glass_panel chunk logic)."""
from __future__ import annotations
import hashlib
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from generators.glass_panel import plan_panel

GENERATOR_VERSION = 2


def plan_window(*, seed: int = 8, width: float = 1.2, height: float = 1.5, thickness: float = 0.08, profile: dict | None = None) -> dict:
    # Inherits denser glass_panel v2 panes; mark as window for Studio/Lab stems.
    plan = plan_panel(seed=seed, width=width, height=height, thickness=thickness, profile=profile)
    plan["generator"] = "window"
    plan["generator_version"] = GENERATOR_VERSION
    plan["params"]["type"] = "window"
    # rehash
    plan["input_hash"] = hashlib.sha256(repr(sorted(plan["params"].items())).encode()).hexdigest()[:16]
    return plan


def build_blender(plan: dict, out_fbx: Path, out_manifest: Path):
    from generators.glass_panel import build_blender as build_glass

    return build_glass(plan, out_fbx, out_manifest)
