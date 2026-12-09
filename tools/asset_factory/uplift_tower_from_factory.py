#!/usr/bin/env python3
"""Replace thin damage_tower / KitLayouts/tower (pillar drums) with wizard_tower factory ashlar.

Truncates hier.manifest to budget, preferring anchors/foundations — mirrors
RuntimeMeshChunker.AdoptPriority + PreferFactoryOverDamageKit("tower").
"""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
FACTORY = (
    ROOT
    / "unity/Assets/BrawlArcano/Resources/Destruction/Factory/wizard_tower_99.hier.manifest.json"
)
KIT_OUT = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/KitLayouts/tower.json"
DMG_OUT = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/DamageKits/damage_tower.json"
BUDGET = 64


def guid_for(rel: str) -> str:
    return hashlib.sha256(("brawl-arcano:" + rel).encode()).hexdigest()[:32]


def adopt_priority(name: str) -> int:
    n = name or ""
    if "RuinBase" in n or "Foundation" in n or "foundation" in n.lower():
        return 0
    if "DamageLower" in n or n.startswith("Block_Damage_000"):
        return 1
    if "DamageMiddle" in n:
        return 2
    if "DamageTop" in n:
        return 3
    # Factory Block_Damage_### — early ids tend to be lower courses / anchors.
    return 2


def ensure_meta(path: Path) -> None:
    unity = ROOT / "unity"
    rel = path.relative_to(unity).as_posix()
    meta = Path(str(path) + ".meta")
    if meta.is_file():
        return
    meta.write_text(
        "fileFormatVersion: 2\n"
        f"guid: {guid_for(rel)}\n"
        "TextScriptImporter:\n"
        "  externalObjects: {}\n"
        "  userData: \n"
        "  assetBundleName: \n"
        "  assetBundleVariant: \n",
        encoding="utf-8",
    )


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--budget", type=int, default=BUDGET)
    args = ap.parse_args()
    if not FACTORY.is_file():
        raise SystemExit(f"missing {FACTORY}")
    src = json.loads(FACTORY.read_text(encoding="utf-8"))
    chunks = list(src.get("chunks") or [])
    chunks.sort(key=lambda c: (adopt_priority(c.get("name") or c.get("id") or ""), c.get("name") or ""))
    keep = chunks[: max(4, args.budget)]
    names = {c.get("id") or c.get("name") for c in keep}
    bonds = []
    for b in src.get("bonds") or []:
        a, bb = b.get("a"), b.get("b")
        if a in names and bb in names:
            bonds.append(b)
    anchors = [c.get("id") or c.get("name") for c in keep if c.get("anchored")]
    payload = {
        "schema": "destruction.manifest.v1",
        "schema_version": 1,
        "kind": "tower",
        "generator": "wizard_tower_factory_uplift",
        "seed": int((src.get("params") or {}).get("seed") or 99),
        "source": "wizard_tower_99.hier.manifest.json",
        "chunks": keep,
        "bonds": bonds,
        "anchors": anchors,
        "block_counts": {"uplifted": len(keep)},
    }
    for dest in (KIT_OUT, DMG_OUT):
        dest.parent.mkdir(parents=True, exist_ok=True)
        dest.write_text(json.dumps(payload, indent=2) + "\n", encoding="utf-8")
        ensure_meta(dest)
        print("WROTE", dest, "chunks", len(keep), "bonds", len(bonds))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
