#!/usr/bin/env python3
"""Blender: export PreferFactory Factory Buildings FBX from KitLayouts (hero ashlar).

Creates Art/Generated/Buildings/{stem}.fbx + hier.manifest.json so RuntimeMeshChunker
PreferFactory can bind tree/statue/bigtree/obelisk with the same Block_* ids as KitLayouts.
"""
from __future__ import annotations

import hashlib
import json
import sys
from pathlib import Path

ARGS = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
ROOT = Path(__file__).resolve().parents[2]
OUT = Path(ARGS[0]) if ARGS else ROOT / "unity/Assets/BrawlArcano/Art/Generated/Buildings"
LAYOUTS = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/KitLayouts"
REPORT = Path(ARGS[1]) if len(ARGS) > 1 else ROOT / "docs/unity/destruction_factory_from_kit_layouts.json"

# kind → (stem, seed) — stems mirror RuntimeMeshChunker.FactoryStemFor PreferFactory heroes.
STEMS = {
    "tree": ("tree_201", 201),
    "bigtree": ("bigtree_202", 202),
    "statue": ("statue_303", 303),
    "obelisk": ("obelisk_404", 404),
    # Remaining kit_layout-only arena props → structural Factory ashlar.
    "crystal": ("crystal_301", 301),
    "astral_buttress": ("astral_buttress_501", 501),
    "glacier_buttress": ("glacier_buttress_502", 502),
    "glacier_portal": ("glacier_portal_511", 511),
    "volcano_portal": ("volcano_portal_512", 512),
    "sanctuary_portal": ("sanctuary_portal_513", 513),
    "sky_winch": ("sky_winch_521", 521),
    "sanctuary_brazier": ("sanctuary_brazier_531", 531),
}

sys.path.insert(0, str(ROOT / "tools/unity_pipeline"))
sys.path.insert(0, str(ROOT / "tools/art_pipeline"))
from staged_blocks import StagedMasonry, export_staged  # noqa: E402

MAT_ALIAS = {
    "CitadelAshlar": "Sandstone",
    "CitadelRecess": "StoneDark",
    "GlacierAshlar": "Patina",
    "Wood": "Sandstone",
    "Glass": "Patina",
}


def guid_for(rel: str) -> str:
    return hashlib.sha256(("brawl-arcano:" + rel).encode()).hexdigest()[:32]


def ensure_meta(path: Path) -> None:
    unity = ROOT / "unity"
    rel = path.relative_to(unity).as_posix()
    meta = Path(str(path) + ".meta")
    if meta.is_file():
        return
    if path.suffix == ".fbx":
        # Minimal; sync_factory will rewrite Resources GUID. Prefer copy from sibling later.
        meta.write_text(
            "fileFormatVersion: 2\n"
            f"guid: {guid_for(rel)}\n"
            "ModelImporter:\n"
            "  externalObjects: {}\n"
            "  userData: \n"
            "  assetBundleName: \n"
            "  assetBundleVariant: \n",
            encoding="utf-8",
        )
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


def layout_to_staged(kind: str) -> tuple[StagedMasonry | None, dict | None]:
    from models import Mesh

    path = LAYOUTS / f"{kind}.json"
    if not path.is_file():
        return None, None
    data = json.loads(path.read_text(encoding="utf-8"))
    chunks = data.get("chunks") or []
    if len(chunks) < 4:
        return None, None
    staged = StagedMasonry()
    for c in chunks:
        name = c.get("name") or c.get("id") or ""
        stage = "DamageMiddle"
        for s in ("RuinBase", "DamageLower", "DamageMiddle", "DamageTop"):
            if s in name:
                stage = s
                break
        if stage not in staged.parts:
            stage = "DamageMiddle"
        m = Mesh(name if name.startswith("Block_") else f"Block_{stage}_{len(staged.parts[stage])+1:03d}")
        staged.parts[stage].append(m)
        staged._counts[stage] = len(staged.parts[stage])
        center = c.get("center") or [0, 0, 0]
        size = c.get("size") or [0.4, 0.4, 0.4]
        mat = MAT_ALIAS.get(c.get("material") or "CitadelAshlar", "Sandstone")
        m.block(tuple(center), tuple(size), mat, 0.03)
    return staged, data


def write_manifests(stem: str, kind: str, seed: int, layout: dict) -> None:
    chunks = layout.get("chunks") or []
    bonds = layout.get("bonds") or []
    hier = {
        "schema": "destruction.manifest.v1",
        "schema_version": 1,
        "kind": kind,
        "seed": seed,
        "generator": f"{stem}_from_kit_layout",
        "source": f"KitLayouts/{kind}.json",
        "chunks": chunks,
        "bonds": bonds,
        "anchors": [c.get("id") or c.get("name") for c in chunks if c.get("anchored")],
        "block_counts": layout.get("block_counts") or {},
    }
    # Flat manifest (non-hier) for tools that expect *.manifest.json beside FBX.
    flat = dict(hier)
    flat["level"] = 2
    hier_path = OUT / f"{stem}.hier.manifest.json"
    man_path = OUT / f"{stem}.manifest.json"
    hier_path.write_text(json.dumps(hier, indent=2) + "\n", encoding="utf-8")
    man_path.write_text(json.dumps(flat, indent=2) + "\n", encoding="utf-8")
    ensure_meta(hier_path)
    ensure_meta(man_path)


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    rows = []
    for kind, (stem, seed) in STEMS.items():
        staged, layout = layout_to_staged(kind)
        if staged is None or layout is None:
            print("SKIP", kind, flush=True)
            continue
        dest = OUT / f"{stem}.fbx"
        row = export_staged(staged, dest, budget=20000)
        row["kind"] = kind
        row["stem"] = stem
        write_manifests(stem, kind, seed, layout)
        ensure_meta(dest)
        rows.append(row)
        print("FACTORY_FROM_LAYOUT", kind, stem, row.get("blocks"), dest, flush=True)
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text(json.dumps({"ok": True, "assets": rows}, indent=2) + "\n", encoding="utf-8")
    print("WROTE", REPORT, len(rows), flush=True)


if __name__ == "__main__":
    main()
