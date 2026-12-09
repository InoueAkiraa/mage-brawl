#!/usr/bin/env python3
"""Pure-Python ashlar layouts matching export_arena_damage_kits Block_* naming.

Produces Resources/Destruction/KitLayouts/{kind}.json so Lab/docs/tests can
assert Block_DamageLower_* ids without Blender/FBX. Server net still uses Plans
+ brokenCenters (biome heroes share kinds with kits); these layouts document the
authored ashlar topology.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
import random
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/KitLayouts"
REPORT = ROOT / "docs/unity/destruction_kit_layouts.json"

STAGES = ("RuinBase", "DamageLower", "DamageMiddle", "DamageTop")
# Matches server aabbTouch / DestructibleBuilding.FillProximityBonds pad.
CONTACT_PAD = 0.12


def guid_for(rel_posix: str) -> str:
    return hashlib.sha256(("brawl-arcano:" + rel_posix).encode()).hexdigest()[:32]


META = """TextScriptImporter:
  externalObjects: {}
  userData: 
  assetBundleName: 
  assetBundleVariant: """

FOLDER_META = """folderAsset: yes
DefaultImporter:
  externalObjects: {}
  userData: 
  assetBundleName: 
  assetBundleVariant: """


def write_meta(path: Path, body: str) -> None:
    unity = ROOT / "unity"
    rel = path.relative_to(unity).as_posix()
    dest = Path(str(path) + ".meta")
    dest.write_text(
        "fileFormatVersion: 2\nguid: "
        + guid_for(rel)
        + "\n"
        + "\n".join(line.rstrip() for line in body.splitlines())
        + "\n",
        encoding="utf-8",
    )


def ensure_folders() -> None:
    chain = [
        ROOT / "unity/Assets/BrawlArcano/Resources",
        ROOT / "unity/Assets/BrawlArcano/Resources/Destruction",
        OUT,
    ]
    for folder in chain:
        folder.mkdir(parents=True, exist_ok=True)
        write_meta(folder, FOLDER_META)


def stage_for(z: float, height: float) -> str:
    t = z / max(0.01, height)
    if t < 0.12:
        return "RuinBase"
    if t < 0.42:
        return "DamageLower"
    if t < 0.78:
        return "DamageMiddle"
    return "DamageTop"


class KitLayout:
    def __init__(self, kind: str):
        self.kind = kind
        self.chunks: list[dict] = []
        self._counts = {s: 0 for s in STAGES}

    def add(
        self,
        stage: str,
        center,
        size,
        *,
        strength: float = 1.0,
        anchored: bool = False,
        material: str = "CitadelAshlar",
    ):
        if stage not in self._counts:
            stage = "DamageMiddle"
        self._counts[stage] += 1
        name = f"Block_{stage}_{self._counts[stage]:03d}"
        role = "foundation" if stage == "RuinBase" or anchored else stage.lower()
        self.chunks.append(
            {
                "id": name,
                "name": name,
                "role": role,
                "material": material,
                "structural": True,
                "anchored": bool(anchored or stage == "RuinBase"),
                "strength": float(strength),
                "center": [float(center[0]), float(center[1]), float(center[2])],
                "size": [float(size[0]), float(size[1]), float(size[2])],
            }
        )

    def payload(self, *, seed: int, generator: str) -> dict:
        bonds = bonds_from_chunks(self.chunks)
        return {
            "schema": "destruction.kit_layout.v1",
            "kind": self.kind,
            "generator": generator,
            "seed": seed,
            "chunks": self.chunks,
            "bonds": bonds,
            "anchors": [c["id"] for c in self.chunks if c.get("anchored")],
            "block_counts": {k: v for k, v in self._counts.items() if v},
        }


def _aabb_touch(a: dict, b: dict, pad: float = CONTACT_PAD) -> bool:
    ac, asz = a["center"], a["size"]
    bc, bsz = b["center"], b["size"]
    for i in range(3):
        if abs(ac[i] - bc[i]) > (asz[i] + bsz[i]) * 0.5 + pad:
            return False
    return True


def _contact_area(a: dict, b: dict) -> float:
    """Approximate shared face area from overlapping AABB extents."""
    ac, asz = a["center"], a["size"]
    bc, bsz = b["center"], b["size"]
    overlap = []
    for i in range(3):
        half = (asz[i] + bsz[i]) * 0.5
        gap = abs(ac[i] - bc[i])
        overlap.append(max(0.01, half - gap + CONTACT_PAD))
    # Smallest axis ≈ contact normal; product of the other two ≈ area.
    overlap.sort()
    return float(overlap[1] * overlap[2])


def bonds_from_chunks(chunks: list[dict]) -> list[dict]:
    """AABB contact bonds with stage-aware strength (tops weaker → local holes)."""
    bonds: list[dict] = []
    n = len(chunks)
    for i in range(n):
        for j in range(i + 1, n):
            a, b = chunks[i], chunks[j]
            if not _aabb_touch(a, b):
                continue
            dz = abs(a["center"][2] - b["center"][2])
            vertical = dz >= max(a["size"][2], b["size"][2]) * 0.35
            sa = float(a.get("strength") or 1.0)
            sb = float(b.get("strength") or 1.0)
            # Stack bonds hold drums; lateral mortar is weaker so spells open holes.
            mul = 1.08 if vertical else 0.82
            # DamageTop contacts fracture first under impact.
            if "DamageTop" in a["name"] or "DamageTop" in b["name"]:
                mul *= 0.78
            bonds.append(
                {
                    "a": a["id"],
                    "b": b["id"],
                    "kind": "contact",
                    "strength": round(min(sa, sb) * mul, 4),
                    "area": round(_contact_area(a, b), 4),
                }
            )
    return bonds


def kit_column(kind: str, *, seed: int, height: float, radius: float, drums: int) -> KitLayout:
    """Multi-wedge pillar ashlar — localized sector breaks instead of whole-drum vaporize."""
    rng = random.Random(seed)
    lay = KitLayout(kind)
    wedges = 6
    courses = max(7, drums)
    pitch = height / courses
    ice = "ice" in kind.lower() or "glacier" in kind.lower()
    material = "GlacierAshlar" if ice else "CitadelAshlar"
    lay.add(
        "RuinBase",
        (0, 0, 0.12),
        (radius * 2.5, radius * 2.5, 0.22),
        strength=1.4,
        anchored=True,
        material=material,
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
        if i == 0:
            strength = 1.28
        elif stage == "DamageTop":
            strength = 0.82
        else:
            strength = 1.05
        for wi in range(wedges):
            ang = (wi + 0.5) * (2.0 * math.pi / wedges) + rng.uniform(-0.03, 0.03)
            ox = r * 0.52 * math.cos(ang)
            oy = r * 0.52 * math.sin(ang)
            lay.add(
                stage,
                (ox, oy, z),
                (r * 1.05, r * 0.82, pitch - 0.03),
                strength=strength,
                material=material,
            )
    return lay


def kit_wall(kind: str, *, seed: int, width: float, height: float, depth: float) -> KitLayout:
    rng = random.Random(seed)
    lay = KitLayout(kind)
    # Finer ashlar courses for true localized holes (not whole-course vaporize).
    rows = max(4, int(height / 0.32))
    pitch = height / rows
    cols = max(5, int(width / 0.45))
    lay.add("RuinBase", (0, 0, 0.1), (width + 0.2, depth + 0.25, 0.18), strength=1.4, anchored=True)
    stage_strength = {
        "RuinBase": 1.35,
        "DamageLower": 1.12,
        "DamageMiddle": 1.0,
        "DamageTop": 0.78,
    }
    for i in range(rows):
        z = pitch * (i + 0.5)
        stage = stage_for(z, height)
        count = cols + (1 if i % 2 else 0)
        for j in range(count):
            x = -width / 2 + width * (j + 0.5) / count
            w = width / count - 0.04
            lay.add(
                stage,
                (x, rng.uniform(-0.012, 0.012), z),
                (w, depth, pitch - 0.03),
                strength=stage_strength.get(stage, 1.0),
            )
    return lay


def kit_boulder(*, seed: int = 2) -> KitLayout:
    """Stacked rubble facets — denser chip-outs for true localized crater holes."""
    rng = random.Random(seed)
    lay = KitLayout("boulder")
    height = 1.85
    lay.add("RuinBase", (0, 0, 0.12), (1.7, 1.5, 0.24), strength=1.55, anchored=True)
    # Ground ring of chips (anchored contact mass).
    for wi in range(8):
        ang = (wi + 0.5) * (2.0 * math.pi / 8) + rng.uniform(-0.05, 0.05)
        r = 0.58 + rng.uniform(-0.05, 0.08)
        lay.add(
            "RuinBase",
            (r * math.cos(ang), r * math.sin(ang), 0.18),
            (0.36, 0.32, 0.18),
            strength=1.4,
            anchored=True,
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
            lay.add(
                stage,
                (rad * 0.55 * math.cos(ang), rad * 0.55 * math.sin(ang), z),
                (rad * 0.82, rad * 0.68, pitch - 0.035),
                strength=1.1 if i == 0 else (0.72 if stage == "DamageTop" else 0.92),
            )
    # Cap stones
    lay.add("DamageTop", (0, 0, height + 0.02), (0.5, 0.44, 0.26), strength=0.7)
    lay.add("DamageTop", (0.12, -0.08, height + 0.22), (0.32, 0.28, 0.2), strength=0.65)
    lay.add("DamageTop", (-0.1, 0.1, height + 0.18), (0.28, 0.24, 0.16), strength=0.6)
    return lay


def kit_crystal(*, seed: int = 3) -> KitLayout:
    """Faceted crystal rings — thunder/rock can shear a facet without deleting the shard stack."""
    rng = random.Random(seed)
    lay = KitLayout("crystal")
    lay.add("RuinBase", (0, 0, 0.08), (0.95, 0.95, 0.12), strength=1.2, anchored=True)
    for wi in range(4):
        ang = wi * (math.pi * 0.5) + 0.2
        lay.add(
            "RuinBase",
            (0.42 * math.cos(ang), 0.42 * math.sin(ang), 0.1),
            (0.22, 0.22, 0.12),
            strength=1.15,
            anchored=True,
            material="Crystal",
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
            lay.add(
                stage,
                (ox, oy, z),
                (s * 0.88, s * 0.65, pitch - 0.035),
                strength=0.78 if stage != "DamageTop" else 0.62,
                material="Crystal",
            )
    # Tip shards
    lay.add("DamageTop", (0, 0, height + 0.05), (0.28, 0.22, 0.22), strength=0.55, material="Crystal")
    lay.add("DamageTop", (0.08, 0.05, height + 0.22), (0.16, 0.14, 0.18), strength=0.48, material="Crystal")
    lay.add("DamageTop", (-0.06, -0.04, height + 0.2), (0.14, 0.12, 0.16), strength=0.45, material="Crystal")
    return lay


def kit_sky_winch(*, seed: int = 821) -> KitLayout:
    """Sky arena winch — pedestal + post wedges + boom + spool for localized hits."""
    rng = random.Random(seed)
    lay = KitLayout("sky_winch")
    height = 2.6
    material = "CitadelAshlar"
    lay.add("RuinBase", (0, 0, 0.1), (1.35, 1.35, 0.18), strength=1.45, anchored=True, material=material)
    for sx, sy in ((-1, -1), (-1, 1), (1, -1), (1, 1)):
        lay.add(
            "RuinBase",
            (sx * 0.48, sy * 0.48, 0.1),
            (0.28, 0.28, 0.16),
            strength=1.4,
            anchored=True,
            material=material,
        )
    wedges, courses = 6, 8
    radius = 0.42
    pitch = (height - 0.35) / courses
    for i in range(courses):
        z = 0.28 + pitch * (i + 0.5)
        stage = "DamageLower" if i < 2 else stage_for(z, height)
        if stage == "RuinBase":
            stage = "DamageLower"
        r = radius * (1.1 if i == 0 else 1.0) * (1.0 + rng.uniform(-0.02, 0.02))
        for wi in range(wedges):
            ang = (wi + 0.5) * (2.0 * math.pi / wedges)
            lay.add(
                stage,
                (r * 0.5 * math.cos(ang), r * 0.5 * math.sin(ang), z),
                (r * 0.95, r * 0.75, pitch - 0.03),
                strength=1.1 if i == 0 else 0.9,
                material=material,
            )
    # Boom arm (segmented)
    for i, x in enumerate((-0.15, 0.25, 0.65, 1.05)):
        lay.add(
            "DamageMiddle" if i < 2 else "DamageTop",
            (x, 0.0, height - 0.15),
            (0.38, 0.18, 0.16),
            strength=0.85 if i < 2 else 0.7,
            material=material,
        )
    # Spool rings at boom tip
    for i, z in enumerate((height - 0.35, height - 0.15, height + 0.05)):
        for wi in range(4):
            ang = wi * (math.pi * 0.5) + 0.2
            lay.add(
                "DamageTop",
                (1.15 + 0.18 * math.cos(ang), 0.18 * math.sin(ang), z),
                (0.16, 0.14, 0.12),
                strength=0.62,
                material=material,
            )
    return lay


def kit_sanctuary_brazier(*, seed: int = 831) -> KitLayout:
    """Sanctuary brazier — pedestal ashlar + bowl rim + grate for material-contrast hits."""
    rng = random.Random(seed)
    lay = KitLayout("sanctuary_brazier")
    material = "CitadelAshlar"
    lay.add("RuinBase", (0, 0, 0.1), (1.15, 1.15, 0.18), strength=1.4, anchored=True, material=material)
    for wi in range(6):
        ang = (wi + 0.5) * (2.0 * math.pi / 6)
        lay.add(
            "RuinBase",
            (0.48 * math.cos(ang), 0.48 * math.sin(ang), 0.12),
            (0.26, 0.26, 0.14),
            strength=1.35,
            anchored=True,
            material=material,
        )
    # Pedestal stem
    for i in range(5):
        z = 0.3 + i * 0.22
        stage = "DamageLower" if i < 2 else "DamageMiddle"
        r = 0.38 - i * 0.02
        for wi in range(6):
            ang = (wi + 0.5) * (2.0 * math.pi / 6) + rng.uniform(-0.02, 0.02)
            lay.add(
                stage,
                (r * 0.45 * math.cos(ang), r * 0.45 * math.sin(ang), z),
                (r * 0.9, r * 0.7, 0.18),
                strength=1.05 if i == 0 else 0.92,
                material=material,
            )
    # Bowl rim
    bowl_z = 1.45
    for wi in range(8):
        ang = (wi + 0.5) * (2.0 * math.pi / 8)
        lay.add(
            "DamageTop",
            (0.55 * math.cos(ang), 0.55 * math.sin(ang), bowl_z),
            (0.22, 0.18, 0.14),
            strength=0.7,
            material=material,
        )
    # Inner grate / coals
    for wi in range(6):
        ang = wi * (2.0 * math.pi / 6) + 0.15
        lay.add(
            "DamageTop",
            (0.22 * math.cos(ang), 0.22 * math.sin(ang), bowl_z - 0.08),
            (0.16, 0.14, 0.1),
            strength=0.55,
            material="CitadelTrim",
        )
    lay.add("DamageTop", (0, 0, bowl_z + 0.12), (0.35, 0.35, 0.12), strength=0.5, material="CitadelTrim")
    return lay


def kit_tree(kind: str, *, seed: int, height: float, radius: float, drums: int) -> KitLayout:
    """Multi-wedge trunk ashlar — a localized hit removes a sector, not the whole drum."""
    rng = random.Random(seed)
    lay = KitLayout(kind)
    wood = "Wood"
    wedges = 6
    courses = max(7, drums - 1)
    pitch = height / courses
    # Root flare pads (anchored) so support removal tips the trunk.
    for wi in range(wedges):
        ang = (wi + 0.5) * (2.0 * math.pi / wedges) + rng.uniform(-0.05, 0.05)
        rx = radius * 1.55 * (1.0 if wi % 2 == 0 else 0.92)
        lay.add(
            "RuinBase",
            (rx * math.cos(ang), rx * math.sin(ang), 0.09),
            (radius * 1.25, radius * 1.25, 0.16),
            strength=1.35,
            anchored=True,
            material=wood,
        )
    for i in range(courses):
        z = pitch * (i + 0.5)
        # Keep trunk courses non-anchored (only root pads are RuinBase).
        stage = "DamageLower" if i == 0 else stage_for(z, height)
        if stage == "RuinBase":
            stage = "DamageLower"
        r = radius * (1.08 if i == 0 else 1.0) * (1.0 + rng.uniform(-0.03, 0.03))
        strength = 1.08 if i == 0 else (0.7 if stage == "DamageTop" else 0.94)
        # Sector wedges around the trunk (true localized hole).
        for wi in range(wedges):
            ang = (wi + 0.5) * (2.0 * math.pi / wedges) + rng.uniform(-0.04, 0.04)
            ox = r * 0.55 * math.cos(ang)
            oy = r * 0.55 * math.sin(ang)
            lay.add(
                stage,
                (ox, oy, z),
                (r * 0.95, r * 0.78, pitch - 0.025),
                strength=strength,
                material=wood,
            )
    # Crown fork stubs (secondary fracture targets).
    crown_z = height - pitch * 0.35
    forks = 3 if kind == "tree" else 4
    for wi in range(forks):
        ang = wi * (2.0 * math.pi / forks) + 0.25
        lay.add(
            "DamageTop",
            (
                radius * 0.95 * math.cos(ang),
                radius * 0.95 * math.sin(ang),
                crown_z,
            ),
            (radius * 1.0, radius * 0.65, pitch * 0.5),
            strength=0.62,
            material=wood,
        )
        # Upper canopy tips for successive hits (suite B on trees).
        lay.add(
            "DamageTop",
            (
                radius * 1.25 * math.cos(ang + 0.2),
                radius * 1.25 * math.sin(ang + 0.2),
                crown_z + pitch * 0.35,
            ),
            (radius * 0.7, radius * 0.5, pitch * 0.35),
            strength=0.5,
            material=wood,
        )
    return lay


def kit_obelisk(*, seed: int = 404, height: float = 2.8) -> KitLayout:
    """Sanctuary trap obelisk — pedestal + tapered ashlar shaft with localized course breaks."""
    rng = random.Random(seed)
    lay = KitLayout("obelisk")
    lay.add("RuinBase", (0, 0, 0.1), (1.05, 1.05, 0.2), strength=1.5, anchored=True)
    for sx, sy in ((-1, -1), (-1, 1), (1, -1), (1, 1)):
        lay.add(
            "RuinBase",
            (sx * 0.38, sy * 0.38, 0.08),
            (0.28, 0.28, 0.14),
            strength=1.4,
            anchored=True,
        )
    drums = 10
    for i in range(drums):
        t = (i + 0.5) / drums
        z = 0.28 + t * (height - 0.4)
        stage = stage_for(z, height)
        if stage == "RuinBase":
            stage = "DamageLower"
        r = 0.42 * (1.0 - 0.45 * t)
        wedges = 6 if i % 2 == 0 else 5
        for wi in range(wedges):
            ang = (wi + 0.5) * (2.0 * math.pi / wedges) + rng.uniform(-0.02, 0.02)
            lay.add(
                stage,
                (r * 0.55 * math.cos(ang), r * 0.55 * math.sin(ang), z),
                (r * 0.95, r * 0.85, max(0.16, (height - 0.4) / drums - 0.02)),
                strength=1.2 if i < 2 else (0.95 if stage != "DamageTop" else 0.7),
            )
    # Cap / orb seat
    lay.add("DamageTop", (0, 0, height - 0.12), (0.28, 0.28, 0.2), strength=0.65)
    lay.add("DamageTop", (0, 0, height + 0.02), (0.18, 0.18, 0.14), strength=0.55)
    return lay


def kit_statue(*, seed: int = 303) -> KitLayout:
    """Pedestal + torso wedges + head — localized limb/torso breaks, not a single stack of boxes."""
    rng = random.Random(seed)
    lay = KitLayout("statue")
    height = 3.1
    lay.add("RuinBase", (0, 0, 0.12), (1.25, 1.05, 0.22), strength=1.45, anchored=True)
    # Corner pedestal feet for asymmetric tip (suite D).
    for sx, sy in ((-1, -1), (-1, 1), (1, -1), (1, 1)):
        lay.add(
            "RuinBase",
            (sx * 0.48, sy * 0.4, 0.1),
            (0.32, 0.28, 0.16),
            strength=1.4,
            anchored=True,
        )
    # Pedestal courses (4 rings × 6 wedges).
    for i in range(4):
        z = 0.32 + i * 0.28
        stage = "DamageLower" if i < 2 else "DamageMiddle"
        r = 0.55 - i * 0.035
        for wi in range(6):
            ang = (wi + 0.5) * (2.0 * math.pi / 6) + rng.uniform(-0.03, 0.03)
            lay.add(
                stage,
                (r * 0.5 * math.cos(ang), r * 0.5 * math.sin(ang), z),
                (r * 0.85, r * 0.68, 0.24),
                strength=1.15 if i == 0 else 1.0,
            )
    # Torso plates (4 courses × 6 wedges)
    for i in range(4):
        z = 1.35 + i * 0.32
        stage = stage_for(z, height)
        if stage == "RuinBase":
            stage = "DamageMiddle"
        w = 0.62 - i * 0.04
        for wi in range(6):
            ang = (wi + 0.25) * (2.0 * math.pi / 6)
            lay.add(
                stage,
                (w * 0.4 * math.cos(ang), w * 0.35 * math.sin(ang), z),
                (w * 0.75, w * 0.58, 0.28),
                strength=0.95 if stage != "DamageTop" else 0.75,
            )
    # Arms (secondary fracture targets) — upper + forearm segments
    for side in (-1, 1):
        lay.add("DamageMiddle", (side * 0.55, 0.05, 1.85), (0.28, 0.22, 0.55), strength=0.82)
        lay.add("DamageMiddle", (side * 0.68, 0.02, 2.05), (0.2, 0.16, 0.35), strength=0.78)
        lay.add("DamageTop", (side * 0.72, 0.0, 2.25), (0.22, 0.18, 0.4), strength=0.7)
        lay.add("DamageTop", (side * 0.85, -0.02, 2.45), (0.16, 0.14, 0.28), strength=0.62)
    # Head + headdress shards
    lay.add("DamageTop", (0, 0, 2.85), (0.38, 0.34, 0.36), strength=0.68)
    lay.add("DamageTop", (0, 0, 3.05), (0.28, 0.24, 0.18), strength=0.55)
    return lay


def kit_arcade(*, seed: int = 33) -> KitLayout:
    """Pier + lintel ashlar with wedge pier rings for true localized holes (opening empty)."""
    rng = random.Random(seed)
    lay = KitLayout("arcade")
    opening, height, depth = 2.4, 3.4, 0.7
    lay.add("RuinBase", (0, 0, 0.12), (opening + 2.2, depth + 0.4, 0.22), strength=1.5, anchored=True)
    lay.add("RuinBase", (-opening * 0.5 - 0.35, 0, 0.12), (0.7, depth + 0.25, 0.2), strength=1.45, anchored=True)
    lay.add("RuinBase", (opening * 0.5 + 0.35, 0, 0.12), (0.7, depth + 0.25, 0.2), strength=1.45, anchored=True)
    pier_r = 0.32
    for side in (-1, 1):
        x = side * (opening * 0.5 + 0.35)
        for i in range(8):
            z = 0.38 + i * 0.36
            stage = stage_for(z, height)
            # Four radial wedges per drum so a blast can punch a pier hole.
            for wi, ang in enumerate((0.0, 1.57, 3.14, 4.71)):
                if wi > 0 and i % 2 == 1 and wi % 2 == 1:
                    continue  # alternate density without losing adjacency
                ox = math.cos(ang) * pier_r * 0.35
                oy = math.sin(ang) * pier_r * 0.35
                lay.add(
                    stage,
                    (x + ox + rng.uniform(-0.01, 0.01), oy + rng.uniform(-0.01, 0.01), z),
                    (0.42, depth * 0.72, 0.34),
                    strength=1.15 if stage != "DamageTop" else 0.88,
                )
        # Outer buttress fins (secondary fracture targets)
        lay.add("DamageLower", (side * (opening * 0.5 + 0.85), 0, 0.85), (0.28, depth * 0.55, 0.9), strength=1.05)
        lay.add("DamageMiddle", (side * (opening * 0.5 + 0.9), 0, 1.85), (0.24, depth * 0.5, 0.7), strength=0.95)
    for j in range(7):
        x = -opening * 0.42 + j * (opening * 0.84 / 6)
        lay.add("DamageTop", (x, 0, height - 0.22), (opening * 0.16, depth + 0.12, 0.32), strength=0.9)
        lay.add("DamageTop", (x, 0, height - 0.55), (opening * 0.14, depth + 0.05, 0.28), strength=0.95)
    return lay


def kit_footprint(*, seed: int = 404, floors: int = 7) -> KitLayout:
    """2×2 masonry footprint for asymmetric tip (PhysX Test D / Lab suite D fallback).

    Killing one RuinBase corner leaves an unsupported lever — tombamento, not sand-pile drop.
    Neighbor cells must AABB-touch (pad 0.12) so lateral/stack bonds form a coherent tip mass.
    Keep exactly four RuinBase pads; densify with taller floor stack only.
    """
    rng = random.Random(seed)
    lay = KitLayout("footprint")
    pitch = 0.72
    # Centers ±0.48 with size 1.0 → lateral overlap; bases stay independently killable.
    offsets = (-0.48, 0.48)
    cell = 1.0
    for x in offsets:
        for y in offsets:
            lay.add(
                "RuinBase",
                (x, y, 0.12),
                (cell, cell, 0.22),
                strength=1.45,
                anchored=True,
            )
    for floor in range(floors):
        z = pitch * (floor + 0.55)
        stage = stage_for(z, pitch * floors)
        # Keep exactly four RuinBase pads — never promote floor cells to RuinBase.
        if stage == "RuinBase":
            stage = "DamageLower"
        strength = 1.1 if floor == 0 else (0.8 if stage == "DamageTop" else 1.0)
        for x in offsets:
            for y in offsets:
                lay.add(
                    stage,
                    (x + rng.uniform(-0.015, 0.015), y + rng.uniform(-0.015, 0.015), z),
                    (cell - 0.04, cell - 0.04, pitch - 0.05),
                    strength=strength,
                )
    return lay


def kit_shrine(*, seed: int = 55) -> KitLayout:
    """Plinth + niche walls + roof — denser ashlar for true localized niche holes."""
    rng = random.Random(seed)
    lay = KitLayout("shrine")
    w, d, h = 2.8, 2.2, 2.4
    lay.add("RuinBase", (0, 0, 0.12), (w + 0.35, d + 0.35, 0.24), strength=1.5, anchored=True)
    # Side walls: taller courses, split into front/back strips (niche recess in middle).
    for side in (-1, 1):
        x = side * (w * 0.42)
        for i in range(6):
            z = 0.32 + i * 0.34
            stage = stage_for(z, h)
            deep = d * (0.42 if i in (2, 3) else 0.82)
            for strip, yoff in ((0.55, -d * 0.18), (0.55, d * 0.18)):
                lay.add(
                    stage,
                    (x + rng.uniform(-0.01, 0.01), yoff + rng.uniform(-0.01, 0.01), z),
                    (0.34, deep * strip, 0.32),
                    strength=1.1 if stage != "DamageTop" else 0.85,
                )
    # Back wall courses (split left/right for punch-through holes).
    for i in range(6):
        z = 0.32 + i * 0.34
        stage = stage_for(z, h)
        for sx in (-1, 1):
            lay.add(
                stage,
                (sx * w * 0.28, d * 0.38, z),
                (w * 0.38, 0.32, 0.32),
                strength=1.05,
            )
    # Front corner columns as wedge drums.
    for side in (-1, 1):
        for i in range(5):
            z = 0.4 + i * 0.36
            stage = stage_for(z, h)
            for wi, ang in enumerate((0.0, 1.57, 3.14, 4.71)):
                if wi % 2 == 1 and i % 2 == 1:
                    continue
                ox = math.cos(ang) * 0.12
                oy = math.sin(ang) * 0.12
                lay.add(
                    stage,
                    (side * w * 0.4 + ox, -d * 0.35 + oy, z),
                    (0.22, 0.22, 0.34),
                    strength=1.12 if i < 2 else 0.95,
                )
    # Roof tiles + pediment
    for j in range(5):
        x = -w * 0.4 + j * (w * 0.8 / 4)
        lay.add("DamageTop", (x, 0, h - 0.18), (w * 0.18, d * 0.7, 0.28), strength=0.82)
    lay.add("DamageTop", (0, -0.1, h + 0.12), (w * 0.55, d * 0.4, 0.26), strength=0.75)
    return lay


def kit_reliquary(*, seed: int = 56) -> KitLayout:
    """Chest vault with denser cavity walls — localized lid/wall chip-outs."""
    rng = random.Random(seed)
    lay = KitLayout("reliquary")
    w, d, h = 2.2, 1.8, 2.0
    lay.add("RuinBase", (0, 0, 0.1), (w + 0.25, d + 0.25, 0.22), strength=1.55, anchored=True)
    # Extra plinth corners (anchored) so base holes stay localized.
    for x, y in ((-0.85, -0.65), (0.85, -0.65), (-0.85, 0.65), (0.85, 0.65)):
        lay.add("RuinBase", (x, y, 0.12), (0.35, 0.32, 0.18), strength=1.45, anchored=True)
    courses = 7
    pitch = (h - 0.35) / courses
    for i in range(courses):
        z = 0.32 + pitch * (i + 0.4)
        stage = stage_for(z, h)
        # Hollow octagon ring — full adjacency for localized cavity punches.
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
            lay.add(
                stage,
                (x + rng.uniform(-0.01, 0.01), y + rng.uniform(-0.01, 0.01), z),
                (0.34, 0.30, pitch - 0.04),
                strength=1.12 if i == 0 else 0.95,
            )
    for j in range(6):
        x = -w * 0.38 + j * (w * 0.76 / 5)
        lay.add("DamageTop", (x, 0, h - 0.14), (w * 0.16, d * 0.7, 0.22), strength=0.8)
    lay.add("DamageTop", (0, 0, h + 0.1), (w * 0.55, d * 0.55, 0.18), strength=0.72)
    return lay


def kit_house(*, seed: int = 5) -> KitLayout:
    """5×4 facade shell with center-column door cavity (≥1.1×2.05 clear) for Lab suite H."""
    rng = random.Random(seed)
    lay = KitLayout("house")
    width, height, depth = 5.0, 4.0, 0.45
    lay.add("RuinBase", (0.0, 0.0, 0.1), (width + 0.25, depth + 0.2, 0.2), strength=1.45, anchored=True)
    cols, rows = 5, 4
    pitch = height / rows
    cell = width / cols
    for row in range(rows):
        z = pitch * (row + 0.5)
        stage = stage_for(z, height)
        strength = 1.2 if stage == "DamageLower" else 1.0 if stage == "DamageMiddle" else 0.82
        for col in range(cols):
            # Center column open for doorway (matches PlaceHouseWithDoor / suite H probe).
            if col == 2 and row < 3:
                continue
            x = -width * 0.5 + cell * (col + 0.5)
            lay.add(
                stage,
                (x + rng.uniform(-0.01, 0.01), rng.uniform(-0.01, 0.01), z),
                (cell - 0.05, depth, pitch - 0.05),
                strength=strength,
            )
    # Lintel over door
    lay.add("DamageTop", (0.0, 0.0, pitch * 3.05), (cell * 1.05, depth + 0.05, pitch * 0.55), strength=0.9)
    return lay


def kit_buttress(kind: str, *, seed: int, height: float = 7.0, ice: bool = False) -> KitLayout:
    """Flying buttress: pier + diagonal flyer + outer stub (not column drums)."""
    rng = random.Random(seed)
    lay = KitLayout(kind)
    material = "GlacierAshlar" if ice else "CitadelAshlar"
    # Inner pier plinth + outer stub anchors.
    lay.add(
        "RuinBase",
        (0.0, 0.0, 0.14),
        (1.45, 1.25, 0.28),
        strength=1.5,
        anchored=True,
        material=material,
    )
    lay.add(
        "RuinBase",
        (2.05, 0.0, 0.12),
        (0.95, 0.95, 0.24),
        strength=1.42,
        anchored=True,
        material=material,
    )
    drums = 11
    pitch = (height - 0.55) / drums
    wedges = 6
    for i in range(drums):
        z = 0.42 + pitch * (i + 0.5)
        stage = stage_for(z, height)
        r = 0.58 - i * 0.015 + rng.uniform(-0.01, 0.01)
        strength = 1.25 if i == 0 else 0.85 if stage == "DamageTop" else 1.05
        for wi in range(wedges):
            ang = (wi + 0.5) * (2.0 * math.pi / wedges) + rng.uniform(-0.03, 0.03)
            ox = r * 0.45 * math.cos(ang)
            oy = r * 0.45 * math.sin(ang)
            lay.add(
                stage,
                (ox, oy, z),
                (r * 1.05, r * 0.85, pitch - 0.04),
                strength=strength,
                material=material,
            )
    # Diagonal flyer (pier mid → outer stub crown).
    for j in range(8):
        t = j / 7.0
        x = 0.35 + t * 1.65
        z = height * 0.48 + t * (height * 0.28)
        stage = "DamageMiddle" if j < 5 else "DamageTop"
        lay.add(
            stage,
            (x, rng.uniform(-0.02, 0.02), z),
            (0.50 - j * 0.015, 0.40, 0.32),
            strength=0.92 if stage == "DamageMiddle" else 0.78,
            material=material,
        )
    # Outer stub courses.
    for i in range(5):
        z = 0.45 + i * 0.38
        stage = stage_for(z, height * 0.55)
        lay.add(
            stage,
            (2.05, 0.0, z),
            (0.72 - i * 0.025, 0.72 - i * 0.025, 0.34),
            strength=1.1 if i == 0 else 0.95,
            material=material,
        )
    lay.add("DamageTop", (0.0, 0.0, height - 0.08), (0.95, 0.95, 0.28), strength=0.8, material=material)
    return lay


def _layout_from_factory_manifest(
    kind: str,
    factory_path: Path,
    *,
    seed: int,
    generator: str,
    max_chunks: int = 280,
) -> tuple[KitLayout, int, str] | None:
    """Adopt factory ashlar into KitLayout with staged Block_* names (PreferFactory kinds).

    PreferFactory exists to keep denser Factory ashlar — do not clip to thin drum budgets.
    """
    if not factory_path.is_file():
        return None
    src = json.loads(factory_path.read_text(encoding="utf-8"))
    chunks = [
        c
        for c in (src.get("chunks") or [])
        if c.get("structural") is not False and c.get("center") and c.get("size")
    ]

    def _prio(name: str) -> int:
        if "RuinBase" in name or "Foundation" in name:
            return 0
        if "DamageLower" in name:
            return 1
        if "DamageMiddle" in name:
            return 2
        if "DamageTop" in name:
            return 3
        return 4

    chunks.sort(key=lambda c: (_prio(c.get("name") or ""), c.get("name") or ""))
    if max_chunks > 0:
        chunks = chunks[:max_chunks]
    if len(chunks) < 4:
        return None
    zs = [float(c["center"][2]) for c in chunks]
    z0, z1 = min(zs), max(zs)
    height = max(0.01, z1 - z0)
    lay = KitLayout(kind)
    stage_counts = {s: 0 for s in STAGES}
    for c in chunks:
        z = float(c["center"][2])
        stage = stage_for(z - z0, height)
        if c.get("anchored") and stage != "RuinBase":
            stage = "RuinBase"
        idx = stage_counts[stage]
        stage_counts[stage] = idx + 1
        name = f"Block_{stage}_{idx:03d}"
        anchored = bool(c.get("anchored")) or stage == "RuinBase"
        lay.chunks.append(
            {
                "id": name,
                "name": name,
                "role": c.get("role") or "ashlar",
                "material": c.get("material") or "CitadelAshlar",
                "structural": True,
                "anchored": anchored,
                "strength": float(c.get("strength") or 1.0),
                "center": list(c.get("center") or [0, 0, 0]),
                "size": list(c.get("size") or [0.4, 0.4, 0.4]),
            }
        )
    return lay, seed, generator


def build(kind: str) -> tuple[KitLayout, int, str]:
    if kind == "house":
        factory = (
            ROOT
            / "unity/Assets/BrawlArcano/Resources/Destruction/Factory/house_55.hier.manifest.json"
        )
        uplift = _layout_from_factory_manifest(
            kind, factory, seed=55, generator="house_55_factory", max_chunks=160
        )
        if uplift:
            return uplift
        return kit_house(seed=5), 5, "medieval_house"
    if kind == "astral_buttress":
        return kit_buttress(kind, seed=701, height=7.05, ice=False), 701, "flying_buttress"
    if kind == "glacier_buttress":
        return kit_buttress(kind, seed=702, height=6.4, ice=True), 702, "flying_buttress"
    if kind in ("glacier_portal", "volcano_portal", "sanctuary_portal"):
        # Thick gate shell with open mouth — localized hole through sanctuary facade.
        seed = {"glacier_portal": 811, "volcano_portal": 812, "sanctuary_portal": 813}[kind]
        ice = kind == "glacier_portal"
        lay = kit_wall(kind, seed=seed, width=5.4, height=7.0, depth=1.7)
        # Carve a doorway by dropping center cells in lower rows (keep lintel).
        kept = []
        for c in lay.chunks:
            x, z = c["center"][0], c["center"][2]
            if abs(x) < 1.05 and 0.35 < z < 3.6 and "RuinBase" not in c["name"]:
                continue
            kept.append(c)
        lay.chunks = kept
        return lay, seed, "sanctuary_portal"
    if kind == "sky_winch":
        return kit_sky_winch(seed=821), 821, "sky_winch"
    if kind == "sanctuary_brazier":
        return kit_sanctuary_brazier(seed=831), 831, "brazier"
    if kind == "column":
        factory = (
            ROOT
            / "unity/Assets/BrawlArcano/Resources/Destruction/Factory/pillar_11.hier.manifest.json"
        )
        uplift = _layout_from_factory_manifest(
            kind, factory, seed=11, generator="pillar_11_factory", max_chunks=80
        )
        if uplift:
            return uplift
        return kit_column(kind, seed=11, height=4.0, radius=0.42, drums=10), 11, "pillar"
    if kind == "basalt":
        factory = (
            ROOT
            / "unity/Assets/BrawlArcano/Resources/Destruction/Factory/pillar_11.hier.manifest.json"
        )
        uplift = _layout_from_factory_manifest(
            kind, factory, seed=12, generator="pillar_11_factory", max_chunks=80
        )
        if uplift:
            return uplift
        return kit_column(kind, seed=12, height=3.6, radius=0.48, drums=10), 12, "pillar"
    if kind == "icepillar":
        factory = (
            ROOT
            / "unity/Assets/BrawlArcano/Resources/Destruction/Factory/pillar_11.hier.manifest.json"
        )
        uplift = _layout_from_factory_manifest(
            kind, factory, seed=13, generator="pillar_11_factory", max_chunks=80
        )
        if uplift:
            return uplift
        return kit_column(kind, seed=13, height=3.4, radius=0.34, drums=10), 13, "pillar"
    if kind == "wall":
        return kit_wall(kind, seed=42, width=4.0, height=2.8, depth=0.55), 42, "stone_wall"
    if kind == "parapet":
        # Dense merlon ashlar for authored damage_parapet localized chip-outs.
        rng = random.Random(77)
        lay = KitLayout("parapet")
        width, height, depth = 3.5, 1.6, 0.45
        lay.add("RuinBase", (0, 0, 0.08), (width + 0.2, depth + 0.22, 0.16), strength=1.4, anchored=True)
        for sx in (-1.0, 1.0):
            lay.add(
                "RuinBase",
                (sx * width * 0.42, 0, 0.1),
                (0.28, depth + 0.08, 0.18),
                strength=1.35,
                anchored=True,
            )
        rows, cols = 7, 10
        pitch = height / rows
        for i in range(rows):
            z = pitch * (i + 0.5)
            stage = stage_for(z, height)
            count = cols + (1 if i % 2 else 0)
            for j in range(count):
                x = -width / 2 + width * (j + 0.5) / count
                lay.add(
                    stage,
                    (x, rng.uniform(-0.01, 0.01), z),
                    (width / count - 0.03, depth, pitch - 0.025),
                    strength=1.1 if stage != "DamageTop" else 0.8,
                )
        # Merlon caps along the top course.
        for j in range(0, cols, 2):
            x = -width / 2 + width * (j + 0.5) / cols
            lay.add("DamageTop", (x, 0, height + 0.08), (width / cols * 0.7, depth * 0.85, 0.16), strength=0.75)
        return lay, 77, "stone_wall"
    if kind == "arcade":
        # Authored damage_arcade art keys need layout↔FBX id parity (do NOT PreferFactory).
        return kit_arcade(seed=33), 33, "gate"
    if kind == "curtain":
        factory = (
            ROOT
            / "unity/Assets/BrawlArcano/Resources/Destruction/Factory/curtain_77.hier.manifest.json"
        )
        uplift = _layout_from_factory_manifest(
            kind, factory, seed=77, generator="curtain_77_factory", max_chunks=180
        )
        if uplift:
            return uplift
        return kit_wall(kind, seed=77, width=5.5, height=3.2, depth=0.55), 77, "curtain_wall"
    if kind == "bridge":
        factory = (
            ROOT
            / "unity/Assets/BrawlArcano/Resources/Destruction/Factory/bridge_21.hier.manifest.json"
        )
        uplift = _layout_from_factory_manifest(
            kind, factory, seed=21, generator="bridge_21_factory", max_chunks=96
        )
        if uplift:
            return uplift
        # Deck planks + two pier stubs (Lab F chain collapse fallback).
        lay = KitLayout("bridge")
        lay.add("RuinBase", (-2.2, 0, 0.12), (1.1, 1.0, 0.24), strength=1.5, anchored=True)
        lay.add("RuinBase", (2.2, 0, 0.12), (1.1, 1.0, 0.24), strength=1.5, anchored=True)
        for i in range(8):
            x = -2.45 + i * 0.7
            lay.add("DamageLower", (x, 0, 0.55), (0.65, 1.05, 0.28), strength=1.1)
            lay.add("DamageMiddle", (x, 0, 0.95), (0.62, 0.95, 0.26), strength=1.0)
        return lay, 21, "bridge"
    if kind == "footprint":
        return kit_footprint(seed=404, floors=7), 404, "wizard_tower"
    if kind == "ruin":
        factory = (
            ROOT
            / "unity/Assets/BrawlArcano/Resources/Destruction/Factory/ruins_88.hier.manifest.json"
        )
        uplift = _layout_from_factory_manifest(
            kind, factory, seed=88, generator="ruins_88_factory", max_chunks=120
        )
        if uplift:
            return uplift
        return kit_wall(kind, seed=88, width=5.0, height=2.2, depth=0.6), 88, "stone_wall"
    if kind == "shrine":
        return kit_shrine(seed=55), 55, "shrine"
    if kind == "reliquary":
        return kit_reliquary(seed=56), 56, "reliquary"
    if kind == "tower":
        # Prefer wizard_tower factory ashlar when Resources Factory manifest exists (not 11 drums).
        factory = (
            ROOT
            / "unity/Assets/BrawlArcano/Resources/Destruction/Factory/wizard_tower_99.hier.manifest.json"
        )
        uplift = _layout_from_factory_manifest(
            kind, factory, seed=99, generator="wizard_tower_factory", max_chunks=200
        )
        if uplift:
            return uplift
        return kit_column(kind, seed=99, height=5.5, radius=0.7, drums=10), 99, "pillar"
    if kind == "boulder":
        return kit_boulder(seed=2), 2, "foundation"
    if kind == "crystal":
        return kit_crystal(seed=3), 3, "glass"
    if kind == "tree":
        return kit_tree(kind, seed=201, height=4.5, radius=0.34, drums=11), 201, "pillar"
    if kind == "bigtree":
        return kit_tree(kind, seed=202, height=6.8, radius=0.55, drums=14), 202, "pillar"
    if kind == "statue":
        return kit_statue(seed=303), 303, "pillar"
    if kind == "obelisk":
        return kit_obelisk(seed=404, height=2.8), 404, "obelisk"
    # PreferFactory-only stems: keep KitLayouts aligned with Factory hier.manifest
    # so DamageKit fallback ids match layoutFromFactory / client Factory FBX.
    prefer_factory_stems = {
        "gate": ("gate_33.hier.manifest.json", 33, 96),
        "stairs": ("stairs_14.hier.manifest.json", 14, 48),
        "window": ("window_08.hier.manifest.json", 8, 64),
        "door": ("door_05.hier.manifest.json", 5, 32),
        "foundation": ("foundation_02.hier.manifest.json", 2, 160),
        "beam": ("beam_17.hier.manifest.json", 17, 48),
        "floor": ("floor_27.hier.manifest.json", 27, 96),
        "roof": ("roof_19.hier.manifest.json", 19, 48),
    }
    if kind in prefer_factory_stems:
        stem, seed, budget = prefer_factory_stems[kind]
        factory = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Factory" / stem
        uplift = _layout_from_factory_manifest(
            kind, factory, seed=seed, generator=f"{stem.split('.')[0]}_factory", max_chunks=budget
        )
        if uplift:
            return uplift
        raise SystemExit(f"PreferFactory kind {kind} missing factory layout at {factory}")
    raise KeyError(kind)


# Kinds that PreferFactoryOverDamageKit (KitLayouts document factory ashlar, not thin drums).
# arcade stays off PreferFactory: arena art keys are damage_arcade (layout↔FBX parity).
PREFER_FACTORY_KINDS = frozenset(
    {
        "tower",
        "house",
        "ruin",
        "curtain",
        "bridge",
        "column",
        "pillar",  # alias of column → pillar_11 (parity with server/C#)
        "basalt",
        "icepillar",
        "gate",
        "stairs",
        "window",
        "door",
        "foundation",
        "beam",
        "floor",
        "roof",
        "tree",
        "bigtree",
        "statue",
        "obelisk",
        "crystal",
        "glass",  # parity with RuntimeMeshChunker / server PREFER_FACTORY_STEM → glass_03
        "astral_buttress",
        "glacier_buttress",
        "glacier_portal",
        "volcano_portal",
        "sanctuary_portal",
        "sky_winch",
        "sanctuary_brazier",
    }
)

KINDS = (
    "column",
    "basalt",
    "icepillar",
    "wall",
    "parapet",
    "arcade",
    "curtain",
    "bridge",
    "footprint",
    "house",
    "astral_buttress",
    "glacier_buttress",
    "glacier_portal",
    "volcano_portal",
    "sanctuary_portal",
    "sky_winch",
    "sanctuary_brazier",
    "ruin",
    "shrine",
    "reliquary",
    "tower",
    "boulder",
    "crystal",
    "tree",
    "bigtree",
    "statue",
    "obelisk",
    # PreferFactory stems (Factory hier → KitLayout for DamageKit fallback parity)
    "gate",
    "stairs",
    "window",
    "door",
    "foundation",
    "beam",
    "floor",
    "roof",
)


def export_all(kinds: list[str] | None = None) -> dict:
    ensure_folders()
    written = []
    for kind in kinds or list(KINDS):
        lay, seed, gen = build(kind)
        payload = lay.payload(seed=seed, generator=gen)
        path = OUT / f"{kind}.json"
        path.write_text(json.dumps(payload, indent=2) + "\n", encoding="utf-8")
        write_meta(path, META)
        # Validate naming contract used by authored FBX kits / factory uplift.
        for c in payload["chunks"]:
            assert c["name"].startswith("Block_"), c["name"]
            staged = any(c["name"].startswith(f"Block_{s}_") for s in STAGES)
            factory = bool(__import__("re").match(r"Block_Damage_\d{3,}$", c["name"]))
            assert staged or factory, c["name"]
        written.append(
            {
                "kind": kind,
                "chunks": len(payload["chunks"]),
                "bonds": len(payload["bonds"]),
                "block_counts": payload["block_counts"],
                "path": str(path.relative_to(ROOT)),
            }
        )
        print("KIT_LAYOUT", kind, len(payload["chunks"]), "bonds", len(payload["bonds"]))
    report = {
        "ok": True,
        "layouts": written,
        "naming": "Block_{RuinBase|DamageLower|DamageMiddle|DamageTop}_###",
        "bonds": "aabb_contact_pad_0.12",
    }
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    return report


def main() -> int:
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--kinds", nargs="*", default=list(KINDS))
    a = p.parse_args()
    report = export_all(a.kinds)
    print(json.dumps({"ok": report["ok"], "count": len(report["layouts"]), "report": str(REPORT)}))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
