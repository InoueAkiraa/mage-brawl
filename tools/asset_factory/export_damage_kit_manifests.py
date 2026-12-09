#!/usr/bin/env python3
"""Emit Resources/Destruction/DamageKits/damage_{kind}.json companions for ashlar FBX.

Standard kits copy KitLayouts (same Block_* names + bonds). Citadel wing/gate rebuild
masonry centers via citadel_architecture.masonry + ChunkRecorder (no Blender) so
Bootstrap can bind authored bonds when observatory_gate/wing_wall FBX outnumber
arcade/wall KitLayouts.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
KIT_DIR = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/KitLayouts"
OUT = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/DamageKits"
REPORT = ROOT / "docs/unity/destruction_damage_kit_manifests.json"

sys.path.insert(0, str(ROOT / "tools/asset_factory"))
sys.path.insert(0, str(ROOT / "tools/unity_pipeline"))

from kit_layout import CONTACT_PAD, STAGES, bonds_from_chunks, write_meta, META  # noqa: E402
from citadel_architecture import masonry  # noqa: E402


def guid_for(rel_posix: str) -> str:
    return hashlib.sha256(("brawl-arcano:" + rel_posix).encode()).hexdigest()[:32]


# Standard damage_* FBX that share KitLayout topology (PlanKeyFor stem).
STANDARD_KITS = (
    "arcade",
    "astral_buttress",
    "basalt",
    "bigtree",
    "boulder",
    "bridge",
    "column",
    "crystal",
    "curtain",
    "glacier_buttress",
    "glacier_portal",
    "house",
    "icepillar",
    "parapet",
    "reliquary",
    "ruin",
    "sanctuary_brazier",
    "sanctuary_portal",
    "shrine",
    "sky_winch",
    "statue",
    "tower",
    "tree",
    "volcano_portal",
    "wall",
)

CITADEL_KITS = ("observatory_gate", "wing_wall")


class ChunkRecorder:
    """StagedMasonry-compatible recorder: Block_* names + AABB for bonds."""

    def __init__(self):
        self.chunks: list[dict] = []
        self._counts = {s: 0 for s in STAGES}

    def _push(self, stage: str, center, size, *, strength: float = 1.0, anchored: bool = False):
        if stage not in self._counts:
            stage = "DamageMiddle"
        self._counts[stage] += 1
        name = f"Block_{stage}_{self._counts[stage]:03d}"
        self.chunks.append(
            {
                "id": name,
                "name": name,
                "role": "foundation" if stage == "RuinBase" or anchored else stage.lower(),
                "material": "CitadelAshlar",
                "structural": True,
                "anchored": bool(anchored or stage == "RuinBase"),
                "strength": float(strength if stage != "RuinBase" else max(strength, 1.45)),
                "center": [float(center[0]), float(center[1]), float(center[2])],
                "size": [float(abs(size[0])), float(abs(size[1])), float(abs(size[2]))],
            }
        )

    def block(self, stage, center, size, mat, bevel=0.025, angle=0):
        self._push(stage, center, size)

    def gem(self, stage, center, r, h, mat, angle=0):
        self._push(stage, center, (r * 2, r * 2, h), strength=0.72)

    def add(self, stage, vs, fs, mat, smooth=False):
        if not vs:
            self._push(stage, (0, 0, 0), (0.2, 0.2, 0.2), strength=0.55)
            return
        xs = [v[0] for v in vs]
        ys = [v[1] for v in vs]
        zs = [v[2] for v in vs]
        cx = (min(xs) + max(xs)) * 0.5
        cy = (min(ys) + max(ys)) * 0.5
        cz = (min(zs) + max(zs)) * 0.5
        sx = max(0.08, max(xs) - min(xs))
        sy = max(0.08, max(ys) - min(ys))
        sz = max(0.08, max(zs) - min(zs))
        self._push(stage, (cx, cy, cz), (sx, sy, sz), strength=0.6)

    def tube(self, stage, pts, radius, mat, sides=6, closed=False):
        if not pts:
            self._push(stage, (0, 0, 0), (radius * 2, radius * 2, radius * 2), strength=0.55)
            return
        xs = [p[0] for p in pts]
        ys = [p[1] for p in pts]
        zs = [p[2] for p in pts]
        cx = (min(xs) + max(xs)) * 0.5
        cy = (min(ys) + max(ys)) * 0.5
        cz = (min(zs) + max(zs)) * 0.5
        pad = max(0.06, radius * 2)
        self._push(
            stage,
            (cx, cy, cz),
            (max(xs) - min(xs) + pad, max(ys) - min(ys) + pad, max(zs) - min(zs) + pad),
            strength=0.55,
        )

    def circle(self, stage, center, r, thick, mat, normal=(0, -1, 0), segs=28):
        self._push(stage, center, (r * 2, max(0.06, thick * 2), r * 2), strength=0.58)

    def wedge(self, stage, *args, **kwargs):
        # export_arena kits may call wedge; citadel masonry does not.
        center = args[0] if args else (0, 0, 0)
        size = args[1] if len(args) > 1 else (0.3, 0.3, 0.3)
        self._push(stage, center, size, strength=0.85)

    def profile(self, stage, *args, **kwargs):
        self.wedge(stage, *args, **kwargs)


def payload_for_citadel(kind: str) -> dict:
    rec = ChunkRecorder()
    masonry(kind, staged=rec)
    bonds = bonds_from_chunks(rec.chunks)
    return {
        "schema": "destruction.manifest.v1",
        "schema_version": 1,
        "kind": kind,
        "generator": "citadel_architecture",
        "seed": 492 if kind == "observatory_gate" else 859,
        "chunks": rec.chunks,
        "bonds": bonds,
        "anchors": [c["id"] for c in rec.chunks if c.get("anchored")],
        "block_counts": {k: v for k, v in rec._counts.items() if v},
        "contact_pad": CONTACT_PAD,
    }


def copy_kit_layout(kind: str) -> dict | None:
    src = KIT_DIR / f"{kind}.json"
    if not src.is_file():
        return None
    data = json.loads(src.read_text(encoding="utf-8"))
    data["schema"] = "destruction.manifest.v1"
    data["schema_version"] = 1
    data["kind"] = kind
    data["source_kit_layout"] = kind
    return data


def write_manifest(kind: str, payload: dict) -> Path:
    OUT.mkdir(parents=True, exist_ok=True)
    path = OUT / f"damage_{kind}.json"
    path.write_text(json.dumps(payload, indent=2) + "\n", encoding="utf-8")
    write_meta(path, META)
    return path


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--check", action="store_true", help="Verify manifests exist for all kits")
    args = ap.parse_args()
    rows = []
    missing = []

    for kind in STANDARD_KITS:
        dest = OUT / f"damage_{kind}.json"
        if args.check:
            if not dest.is_file():
                missing.append(kind)
            else:
                data = json.loads(dest.read_text(encoding="utf-8"))
                rows.append({"kind": kind, "chunks": len(data.get("chunks") or []), "bonds": len(data.get("bonds") or [])})
            continue
        payload = copy_kit_layout(kind)
        if not payload:
            missing.append(kind)
            print("MISSING_KIT_LAYOUT", kind, flush=True)
            continue
        write_manifest(kind, payload)
        rows.append({"kind": kind, "chunks": len(payload["chunks"]), "bonds": len(payload.get("bonds") or [])})
        print("DAMAGE_MANIFEST", kind, len(payload["chunks"]), "bonds", len(payload.get("bonds") or []), flush=True)

    for kind in CITADEL_KITS:
        dest = OUT / f"damage_{kind}.json"
        if args.check:
            if not dest.is_file():
                missing.append(kind)
            else:
                data = json.loads(dest.read_text(encoding="utf-8"))
                rows.append({"kind": kind, "chunks": len(data.get("chunks") or []), "bonds": len(data.get("bonds") or [])})
            continue
        payload = payload_for_citadel(kind)
        write_manifest(kind, payload)
        rows.append({"kind": kind, "chunks": len(payload["chunks"]), "bonds": len(payload["bonds"])})
        print(
            "DAMAGE_MANIFEST",
            kind,
            len(payload["chunks"]),
            "bonds",
            len(payload["bonds"]),
            flush=True,
        )

    if args.check:
        print("check_rows", len(rows), "missing", missing)
        return 1 if missing else 0

    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text(json.dumps({"kits": rows, "contact_pad": CONTACT_PAD}, indent=2) + "\n", encoding="utf-8")
    print("WROTE", REPORT, len(rows), flush=True)
    return 1 if missing else 0


if __name__ == "__main__":
    raise SystemExit(main())
