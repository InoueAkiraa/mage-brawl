#!/usr/bin/env python3
"""Blender: export damage_<kind>.fbx with Damage*/Block_* for arena StructureSpec kinds.

Run:
  blender --background --factory-startup --python tools/asset_factory/export_arena_damage_kits.py -- \\
    unity/Assets/BrawlArcano/Generated/Models docs/unity/destruction_arena_damage_kits.json

ArtCatalog picks these up on the next ProjectBuilder pass (licensed Editor).
Until then, RuntimeMeshChunker uses Resources/Destruction/Plans/{kind}.json.
"""
from __future__ import annotations

import json
import math
import random
import sys
from pathlib import Path

# Blender injects -- script args after --
ARGS = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
# Tracked path (unity/Generated/ is gitignored). ProjectBuilder also merges these into ArtCatalog.
OUT = Path(ARGS[0]) if ARGS else Path("unity/Assets/BrawlArcano/Art/Generated/DamageKits")
REPORT = Path(ARGS[1]) if len(ARGS) > 1 else Path("docs/unity/destruction_arena_damage_kits.json")

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/unity_pipeline"))
sys.path.insert(0, str(ROOT / "tools/art_pipeline"))
from staged_blocks import StagedMasonry, export_staged  # noqa: E402


def stage_for(z: float, height: float) -> str:
    t = z / max(0.01, height)
    if t < 0.12:
        return "RuinBase"
    if t < 0.42:
        return "DamageLower"
    if t < 0.78:
        return "DamageMiddle"
    return "DamageTop"


def kit_column(*, seed: int = 11, height: float = 4.0, radius: float = 0.42, drums: int = 10) -> StagedMasonry:
    """Multi-wedge pillar — matches kit_layout.kit_column + pillar_11 plinth feet."""
    import math

    rng = random.Random(seed)
    staged = StagedMasonry()
    wedges = 6
    courses = max(7, drums)
    pitch = height / courses
    staged.block("RuinBase", (0, 0, 0.12), (radius * 2.5, radius * 2.5, 0.22), "StoneDark", 0.05)
    for sx, sy in ((-1.0, -1.0), (-1.0, 1.0), (1.0, -1.0), (1.0, 1.0)):
        staged.block(
            "RuinBase",
            (sx * radius * 0.95, sy * radius * 0.95, 0.1),
            (radius * 0.7, radius * 0.7, 0.16),
            "StoneDark",
            0.04,
        )
    for i in range(courses):
        z = pitch * (i + 0.5)
        stage = "DamageLower" if i == 0 else stage_for(z, height)
        if stage == "RuinBase":
            stage = "DamageLower"
        r = radius * (1.0 + rng.uniform(-0.03, 0.03))
        if i == 0:
            r *= 1.12
        if i == courses - 1:
            r *= 1.08
        mat = "Sandstone" if i % 2 == 0 else "StoneLight"
        for wi in range(wedges):
            ang = (wi + 0.5) * (2.0 * math.pi / wedges) + rng.uniform(-0.03, 0.03)
            ox = r * 0.52 * math.cos(ang)
            oy = r * 0.52 * math.sin(ang)
            staged.block(stage, (ox, oy, z), (r * 0.95, r * 0.78, pitch - 0.03), mat, 0.04)
    return staged


def kit_wall(*, seed: int = 42, width: float = 4.0, height: float = 2.8, depth: float = 0.55) -> StagedMasonry:
    rng = random.Random(seed)
    staged = StagedMasonry()
    rows = max(4, int(height / 0.32))
    pitch = height / rows
    cols = max(5, int(width / 0.45))
    staged.block("RuinBase", (0, 0, 0.1), (width + 0.2, depth + 0.25, 0.18), "StoneDark", 0.04)
    for i in range(rows):
        z = pitch * (i + 0.5)
        stage = stage_for(z, height)
        count = cols + (1 if i % 2 else 0)
        for j in range(count):
            x = -width / 2 + width * (j + 0.5) / count
            w = width / count - 0.04
            staged.block(
                stage,
                (x, rng.uniform(-0.012, 0.012), z),
                (w, depth, pitch - 0.03),
                rng.choice(["Sandstone", "StoneLight", "StoneDark"]),
                0.03,
            )
    return staged


def kit_boulder(*, seed: int = 2) -> StagedMasonry:
    """Stacked rubble facets — matches denser kit_layout.kit_boulder."""
    import math

    rng = random.Random(seed)
    staged = StagedMasonry()
    height = 1.85
    staged.block("RuinBase", (0, 0, 0.12), (1.7, 1.5, 0.24), "StoneDark", 0.06)
    for wi in range(8):
        ang = (wi + 0.5) * (2.0 * math.pi / 8) + rng.uniform(-0.05, 0.05)
        r = 0.58 + rng.uniform(-0.05, 0.08)
        staged.block(
            "RuinBase",
            (r * math.cos(ang), r * math.sin(ang), 0.18),
            (0.36, 0.32, 0.18),
            "StoneDark",
            0.05,
        )
    layers = 7
    facets = 7
    pitch = height / layers
    for i in range(layers):
        z = 0.3 + pitch * (i + 0.4)
        stage = "DamageLower" if i == 0 else stage_for(z, height)
        if stage == "RuinBase":
            stage = "DamageLower"
        for fi in range(facets):
            ang = (fi + 0.2 * (i % 2)) * (2.0 * math.pi / facets) + rng.uniform(-0.04, 0.04)
            rad = 0.52 - i * 0.045 + rng.uniform(-0.03, 0.03)
            staged.block(
                stage,
                (rad * 0.55 * math.cos(ang), rad * 0.55 * math.sin(ang), z),
                (rad * 0.82, rad * 0.68, pitch - 0.035),
                rng.choice(["Sandstone", "StoneDark"]),
                0.04,
            )
    staged.block("DamageTop", (0, 0, height + 0.02), (0.5, 0.44, 0.26), "StoneLight", 0.04)
    staged.block("DamageTop", (0.12, -0.08, height + 0.22), (0.32, 0.28, 0.2), "Sandstone", 0.035)
    staged.block("DamageTop", (-0.1, 0.1, height + 0.18), (0.28, 0.24, 0.16), "Sandstone", 0.03)
    return staged


def kit_crystal(*, seed: int = 3) -> StagedMasonry:
    """Faceted crystal rings — matches denser kit_layout.kit_crystal."""
    import math

    rng = random.Random(seed)
    staged = StagedMasonry()
    staged.block("RuinBase", (0, 0, 0.08), (0.95, 0.95, 0.12), "StoneDark", 0.02)
    for wi in range(4):
        ang = wi * (math.pi * 0.5) + 0.2
        staged.block(
            "RuinBase",
            (0.42 * math.cos(ang), 0.42 * math.sin(ang), 0.1),
            (0.22, 0.22, 0.12),
            "Crystal",
            0.02,
        )
    facets = 6
    rings = 8
    height = 2.25
    pitch = height / rings
    for i in range(rings):
        z = 0.2 + pitch * (i + 0.45)
        stage = "DamageLower" if i == 0 else stage_for(z, height)
        if stage == "RuinBase":
            stage = "DamageLower"
        s = 0.62 - i * 0.048
        for fi in range(facets):
            ang = (fi + 0.5) * (2.0 * math.pi / facets) + rng.uniform(-0.04, 0.04)
            ox = s * 0.45 * math.cos(ang)
            oy = s * 0.45 * math.sin(ang)
            staged.block(stage, (ox, oy, z), (s * 0.88, s * 0.65, pitch - 0.035), "Crystal", 0.02)
    staged.block("DamageTop", (0, 0, height + 0.05), (0.28, 0.22, 0.22), "Crystal", 0.02)
    staged.block("DamageTop", (0.08, 0.05, height + 0.22), (0.16, 0.14, 0.18), "Crystal", 0.015)
    staged.block("DamageTop", (-0.06, -0.04, height + 0.2), (0.14, 0.12, 0.16), "Crystal", 0.015)
    return staged


def kit_parapet(*, seed: int = 77) -> StagedMasonry:
    """Dense low parapet courses — matches kit_layout parapet branch."""
    rng = random.Random(seed)
    staged = StagedMasonry()
    width, height, depth = 3.5, 1.6, 0.45
    staged.block("RuinBase", (0, 0, 0.08), (width + 0.2, depth + 0.22, 0.16), "StoneDark", 0.05)
    for sx in (-1.0, 1.0):
        staged.block("RuinBase", (sx * width * 0.42, 0, 0.1), (0.28, depth + 0.08, 0.18), "StoneDark", 0.04)
    rows, cols = 7, 10
    pitch = height / rows
    for i in range(rows):
        z = pitch * (i + 0.5)
        stage = stage_for(z, height)
        count = cols + (1 if i % 2 else 0)
        for j in range(count):
            x = -width / 2 + width * (j + 0.5) / count
            staged.block(
                stage,
                (x, rng.uniform(-0.01, 0.01), z),
                (width / count - 0.03, depth, pitch - 0.025),
                rng.choice(["Sandstone", "StoneLight"]),
                0.03,
            )
    for j in range(0, cols, 2):
        x = -width / 2 + width * (j + 0.5) / cols
        staged.block("DamageTop", (x, 0, height + 0.08), (width / cols * 0.7, depth * 0.85, 0.16), "StoneLight", 0.03)
    return staged


def kit_tree(*, seed: int = 201, height: float = 4.5, radius: float = 0.34, drums: int = 8) -> StagedMasonry:
    """Multi-wedge trunk ashlar — matches kit_layout.kit_tree (localized sector holes)."""
    import math

    rng = random.Random(seed)
    staged = StagedMasonry()
    wedges = 6
    courses = max(7, drums - 1)
    pitch = height / courses
    wood_mat = "Sandstone"  # staged palette; runtime tints Wood via kit_layout material
    for wi in range(wedges):
        ang = (wi + 0.5) * (2.0 * math.pi / wedges) + rng.uniform(-0.05, 0.05)
        rx = radius * 1.55 * (1.0 if wi % 2 == 0 else 0.92)
        staged.block(
            "RuinBase",
            (rx * math.cos(ang), rx * math.sin(ang), 0.09),
            (radius * 1.25, radius * 1.25, 0.16),
            "StoneDark",
            0.04,
        )
    for i in range(courses):
        z = pitch * (i + 0.5)
        stage = "DamageLower" if i == 0 else stage_for(z, height)
        if stage == "RuinBase":
            stage = "DamageLower"
        r = radius * (1.08 if i == 0 else 1.0) * (1.0 + rng.uniform(-0.03, 0.03))
        for wi in range(wedges):
            ang = (wi + 0.5) * (2.0 * math.pi / wedges) + rng.uniform(-0.04, 0.04)
            ox = r * 0.55 * math.cos(ang)
            oy = r * 0.55 * math.sin(ang)
            staged.block(
                stage,
                (ox, oy, z),
                (r * 0.95, r * 0.78, pitch - 0.025),
                wood_mat,
                0.035,
            )
    crown_z = height - pitch * 0.35
    forks = 3 if drums <= 11 else 4
    for wi in range(forks):
        ang = wi * (2.0 * math.pi / forks) + 0.25
        staged.block(
            "DamageTop",
            (radius * 0.95 * math.cos(ang), radius * 0.95 * math.sin(ang), crown_z),
            (radius * 1.0, radius * 0.65, pitch * 0.5),
            wood_mat,
            0.03,
        )
        staged.block(
            "DamageTop",
            (
                radius * 1.25 * math.cos(ang + 0.2),
                radius * 1.25 * math.sin(ang + 0.2),
                crown_z + pitch * 0.35,
            ),
            (radius * 0.7, radius * 0.5, pitch * 0.35),
            wood_mat,
            0.025,
        )
    return staged


def kit_statue(*, seed: int = 303) -> StagedMasonry:
    """Pedestal + torso wedges + head — matches kit_layout.kit_statue."""
    import math

    rng = random.Random(seed)
    staged = StagedMasonry()
    height = 3.1
    staged.block("RuinBase", (0, 0, 0.12), (1.25, 1.05, 0.22), "StoneDark", 0.05)
    for sx, sy in ((-1, -1), (-1, 1), (1, -1), (1, 1)):
        staged.block("RuinBase", (sx * 0.48, sy * 0.4, 0.1), (0.32, 0.28, 0.16), "StoneDark", 0.04)
    for i in range(4):
        z = 0.32 + i * 0.28
        stage = "DamageLower" if i < 2 else "DamageMiddle"
        r = 0.55 - i * 0.035
        for wi in range(6):
            ang = (wi + 0.5) * (2.0 * math.pi / 6) + rng.uniform(-0.03, 0.03)
            staged.block(
                stage,
                (r * 0.5 * math.cos(ang), r * 0.5 * math.sin(ang), z),
                (r * 0.85, r * 0.68, 0.24),
                rng.choice(["Sandstone", "StoneLight"]),
                0.04,
            )
    for i in range(4):
        z = 1.35 + i * 0.32
        stage = stage_for(z, height)
        if stage == "RuinBase":
            stage = "DamageMiddle"
        w = 0.62 - i * 0.04
        for wi in range(6):
            ang = (wi + 0.25) * (2.0 * math.pi / 6)
            staged.block(
                stage,
                (w * 0.4 * math.cos(ang), w * 0.35 * math.sin(ang), z),
                (w * 0.75, w * 0.58, 0.28),
                rng.choice(["Sandstone", "StoneLight"]),
                0.035,
            )
    for side in (-1, 1):
        staged.block("DamageMiddle", (side * 0.55, 0.05, 1.85), (0.28, 0.22, 0.55), "StoneLight", 0.035)
        staged.block("DamageMiddle", (side * 0.68, 0.02, 2.05), (0.2, 0.16, 0.35), "StoneLight", 0.03)
        staged.block("DamageTop", (side * 0.72, 0.0, 2.25), (0.22, 0.18, 0.4), "Sandstone", 0.03)
        staged.block("DamageTop", (side * 0.85, -0.02, 2.45), (0.16, 0.14, 0.28), "Sandstone", 0.025)
    staged.block("DamageTop", (0, 0, 2.85), (0.38, 0.34, 0.36), "StoneLight", 0.03)
    staged.block("DamageTop", (0, 0, 3.05), (0.28, 0.24, 0.18), "StoneLight", 0.025)
    return staged


def kit_arcade(*, seed: int = 33) -> StagedMasonry:
    """Pier + lintel with wedge pier rings — opening empty (playable gate)."""
    rng = random.Random(seed)
    staged = StagedMasonry()
    opening, height, depth = 2.4, 3.4, 0.7
    ashlar = ["Sandstone", "StoneLight", "StoneDark"]
    staged.block("RuinBase", (0, 0, 0.12), (opening + 2.2, depth + 0.4, 0.22), "StoneDark", 0.05)
    staged.block("RuinBase", (-opening * 0.5 - 0.35, 0, 0.12), (0.7, depth + 0.25, 0.2), "StoneDark", 0.05)
    staged.block("RuinBase", (opening * 0.5 + 0.35, 0, 0.12), (0.7, depth + 0.25, 0.2), "StoneDark", 0.05)
    pier_r = 0.32
    for side in (-1, 1):
        x = side * (opening * 0.5 + 0.35)
        for i in range(8):
            z = 0.38 + i * 0.36
            stage = stage_for(z, height)
            for wi, ang in enumerate((0.0, 1.57, 3.14, 4.71)):
                if wi > 0 and i % 2 == 1 and wi % 2 == 1:
                    continue
                ox = math.cos(ang) * pier_r * 0.35
                oy = math.sin(ang) * pier_r * 0.35
                staged.block(
                    stage,
                    (x + ox + rng.uniform(-0.01, 0.01), oy + rng.uniform(-0.01, 0.01), z),
                    (0.42, depth * 0.72, 0.34),
                    rng.choice(ashlar),
                    0.035,
                )
        staged.block("DamageLower", (side * (opening * 0.5 + 0.85), 0, 0.85), (0.28, depth * 0.55, 0.9), "StoneLight", 0.04)
        staged.block("DamageMiddle", (side * (opening * 0.5 + 0.9), 0, 1.85), (0.24, depth * 0.5, 0.7), "Sandstone", 0.035)
    for j in range(7):
        x = -opening * 0.42 + j * (opening * 0.84 / 6)
        staged.block("DamageTop", (x, 0, height - 0.22), (opening * 0.16, depth + 0.12, 0.32), "StoneLight", 0.035)
        staged.block("DamageTop", (x, 0, height - 0.55), (opening * 0.14, depth + 0.05, 0.28), "Sandstone", 0.03)
    return staged


def kit_shrine(*, seed: int = 55) -> StagedMasonry:
    """Plinth + niche walls + roof — matches denser kit_layout.kit_shrine."""
    rng = random.Random(seed)
    staged = StagedMasonry()
    w, d, h = 2.8, 2.2, 2.4
    ashlar = ["Sandstone", "StoneLight", "StoneDark"]
    staged.block("RuinBase", (0, 0, 0.12), (w + 0.35, d + 0.35, 0.24), "StoneDark", 0.05)
    for side in (-1, 1):
        x = side * (w * 0.42)
        for i in range(6):
            z = 0.32 + i * 0.34
            stage = stage_for(z, h)
            deep = d * (0.42 if i in (2, 3) else 0.82)
            for strip, yoff in ((0.55, -d * 0.18), (0.55, d * 0.18)):
                staged.block(
                    stage,
                    (x + rng.uniform(-0.01, 0.01), yoff + rng.uniform(-0.01, 0.01), z),
                    (0.34, deep * strip, 0.32),
                    rng.choice(ashlar),
                    0.035,
                )
    for i in range(6):
        z = 0.32 + i * 0.34
        stage = stage_for(z, h)
        for sx in (-1, 1):
            staged.block(stage, (sx * w * 0.28, d * 0.38, z), (w * 0.38, 0.32, 0.32), "Sandstone", 0.035)
    for side in (-1, 1):
        for i in range(5):
            z = 0.4 + i * 0.36
            stage = stage_for(z, h)
            for wi, ang in enumerate((0.0, 1.57, 3.14, 4.71)):
                if wi % 2 == 1 and i % 2 == 1:
                    continue
                ox = math.cos(ang) * 0.12
                oy = math.sin(ang) * 0.12
                staged.block(
                    stage,
                    (side * w * 0.4 + ox, -d * 0.35 + oy, z),
                    (0.22, 0.22, 0.34),
                    rng.choice(ashlar),
                    0.03,
                )
    for j in range(5):
        x = -w * 0.4 + j * (w * 0.8 / 4)
        staged.block("DamageTop", (x, 0, h - 0.18), (w * 0.18, d * 0.7, 0.28), "StoneLight", 0.035)
    staged.block("DamageTop", (0, -0.1, h + 0.12), (w * 0.55, d * 0.4, 0.26), "Sandstone", 0.03)
    return staged


def kit_reliquary(*, seed: int = 56) -> StagedMasonry:
    """Chest vault cavity — matches denser kit_layout.kit_reliquary."""
    rng = random.Random(seed)
    staged = StagedMasonry()
    w, d, h = 2.2, 1.8, 2.0
    ashlar = ["Sandstone", "StoneLight"]
    staged.block("RuinBase", (0, 0, 0.1), (w + 0.25, d + 0.25, 0.22), "StoneDark", 0.05)
    for x, y in ((-0.85, -0.65), (0.85, -0.65), (-0.85, 0.65), (0.85, 0.65)):
        staged.block("RuinBase", (x, y, 0.12), (0.35, 0.32, 0.18), "StoneDark", 0.04)
    courses = 7
    pitch = (h - 0.35) / courses
    for i in range(courses):
        z = 0.32 + pitch * (i + 0.4)
        stage = stage_for(z, h)
        for x, y in (
            (-0.75, 0),
            (0.75, 0),
            (0, -0.6),
            (0, 0.6),
            (-0.55, -0.45),
            (0.55, -0.45),
            (-0.55, 0.45),
            (0.55, 0.45),
        ):
            staged.block(
                stage,
                (x + rng.uniform(-0.01, 0.01), y + rng.uniform(-0.01, 0.01), z),
                (0.34, 0.30, pitch - 0.04),
                rng.choice(ashlar),
                0.03,
            )
    for j in range(6):
        x = -w * 0.38 + j * (w * 0.76 / 5)
        staged.block("DamageTop", (x, 0, h - 0.14), (w * 0.16, d * 0.7, 0.22), "StoneLight", 0.035)
    staged.block("DamageTop", (0, 0, h + 0.1), (w * 0.55, d * 0.55, 0.18), "Sandstone", 0.03)
    return staged


def kit_buttress(*, seed: int = 701, height: float = 7.05, ice: bool = False) -> StagedMasonry:
    """Flying buttress with wedge pier rings (matches denser kit_layout.kit_buttress)."""
    rng = random.Random(seed)
    staged = StagedMasonry()
    pier_mat = "Patina" if ice else "StoneDark"
    ashlar = ["Patina", "StoneLight"] if ice else ["Sandstone", "StoneLight", "StoneDark"]
    staged.block("RuinBase", (0, 0, 0.14), (1.45, 1.25, 0.28), pier_mat, 0.05)
    staged.block("RuinBase", (2.05, 0, 0.12), (0.95, 0.95, 0.24), pier_mat, 0.05)
    drums = 11
    pitch = (height - 0.55) / drums
    wedges = 6
    for i in range(drums):
        z = 0.42 + pitch * (i + 0.5)
        r = 0.58 - i * 0.015 + rng.uniform(-0.01, 0.01)
        for wi in range(wedges):
            ang = (wi + 0.5) * (2.0 * math.pi / wedges) + rng.uniform(-0.03, 0.03)
            ox = r * 0.45 * math.cos(ang)
            oy = r * 0.45 * math.sin(ang)
            staged.block(
                stage_for(z, height),
                (ox, oy, z),
                (r * 1.05, r * 0.85, pitch - 0.04),
                rng.choice(ashlar),
                0.035,
            )
    for j in range(8):
        t = j / 7.0
        x = 0.35 + t * 1.65
        z = height * 0.48 + t * (height * 0.28)
        stage = "DamageMiddle" if j < 5 else "DamageTop"
        staged.block(stage, (x, rng.uniform(-0.02, 0.02), z), (0.50 - j * 0.015, 0.40, 0.32), rng.choice(ashlar), 0.035)
    for i in range(5):
        z = 0.45 + i * 0.38
        staged.block(
            stage_for(z, height * 0.55),
            (2.05, 0, z),
            (0.72 - i * 0.025, 0.72 - i * 0.025, 0.34),
            rng.choice(ashlar),
            0.035,
        )
    staged.block("DamageTop", (0, 0, height - 0.08), (0.95, 0.95, 0.28), "StoneLight" if not ice else "Patina", 0.04)
    return staged


KITS = {
    # drums=10 + plinth feet ≈ pillar_11 density for DamageKit fallback / ArtCatalog.
    "column": lambda: kit_column(seed=11, drums=10),
    "basalt": lambda: kit_column(seed=12, height=3.6, radius=0.48, drums=10),
    "icepillar": lambda: kit_column(seed=13, height=3.4, radius=0.34, drums=10),
    "wall": lambda: kit_wall(seed=42),
    "parapet": kit_parapet,
    "arcade": kit_arcade,
    "ruin": lambda: kit_wall(seed=88, width=5.0, height=2.2, depth=0.6),  # PreferFactory → ruins_88
    "shrine": lambda: kit_shrine(seed=55),
    "reliquary": lambda: kit_reliquary(seed=56),
    "tower": lambda: kit_column(seed=99, height=5.5, radius=0.7, drums=10),  # PreferFactory → wizard_tower_99
    "boulder": kit_boulder,
    "crystal": kit_crystal,
    "tree": lambda: kit_tree(seed=201, height=4.5, radius=0.34, drums=11),
    "bigtree": lambda: kit_tree(seed=202, height=6.8, radius=0.55, drums=14),
    "statue": kit_statue,
    "astral_buttress": lambda: kit_buttress(seed=701, height=7.05, ice=False),
    "glacier_buttress": lambda: kit_buttress(seed=702, height=6.4, ice=True),
}


def main() -> None:
    """Export procedural DamageKits.

    PreferFactory kinds (column/tower/…) are overwritten here by thin drum
    fallbacks — always re-run `export_damage_kits_from_layouts.py` afterward
    so Art/Resources FBX keep Factory ashlar Block_* parity.
    """
    OUT.mkdir(parents=True, exist_ok=True)
    rows = []
    for kind, factory in KITS.items():
        staged = factory()
        dest = OUT / f"damage_{kind}.fbx"
        row = export_staged(staged, dest, budget=12000)
        row["kind"] = kind
        rows.append(row)
        print("DAMAGE_KIT", kind, row.get("blocks"), dest, flush=True)
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text(json.dumps(rows, indent=2) + "\n")
    print("WROTE", REPORT, len(rows), flush=True)
    print(
        "NOTE: re-run tools/asset_factory/export_damage_kits_from_layouts.py for PreferFactory FBX",
        flush=True,
    )


if __name__ == "__main__":
    main()
