#!/usr/bin/env python3
"""Mirror hero factory Buildings FBX+manifests into Resources for runtime lab/spawn.

Enables DestructionLabAutoPopulate / FactoryRuntimeSpawn to Instantiate factory
geometry without ProjectBuilder prefabs (licensed Editor menu still preferred).

Rewrites .meta GUIDs so Resources copies never collide with Art/Generated sources.
"""
from __future__ import annotations

import argparse
import re
import shutil
import uuid
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "unity/Assets/BrawlArcano/Art/Generated/Buildings"
DST = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Factory"

# Shortlist used by --heroes-only (acceptance demos + material contrast).
HEROES = (
    "wall_stone_42",
    "wall_wood_07",
    "pillar_11",
    "wizard_tower_99",
    "bridge_21",
    "house_55",
    "glass_03",
    "curtain_77",
    "ruins_88",
    "gate_33",
    "door_05",
    "window_08",
    "stairs_14",
    "foundation_02",
    "tree_201",
    "bigtree_202",
    "statue_303",
    "obelisk_404",
    "crystal_301",
    "astral_buttress_501",
    "glacier_buttress_502",
    "glacier_portal_511",
    "volcano_portal_512",
    "sanctuary_portal_513",
    "sky_winch_521",
    "sanctuary_brazier_531",
)

SUFFIXES = (
    ".fbx",
    ".fbx.meta",
    ".manifest.json",
    ".manifest.json.meta",
    ".hier.manifest.json",
    ".hier.manifest.json.meta",
)

GUID_RE = re.compile(r"^(guid:\s*)([0-9a-fA-F]{32})\s*$", re.M)


def rewrite_guid(meta_path: Path) -> str:
    text = meta_path.read_text(encoding="utf-8", errors="replace")
    new = uuid.uuid4().hex
    if not GUID_RE.search(text):
        text = f"fileFormatVersion: 2\nguid: {new}\n" + text
    else:
        text = GUID_RE.sub(rf"\g<1>{new}", text, count=1)
    meta_path.write_text(text, encoding="utf-8")
    return new


def ensure_folder_meta(folder: Path) -> None:
    meta = Path(str(folder) + ".meta")
    if meta.is_file():
        return
    meta.write_text(
        "fileFormatVersion: 2\n"
        f"guid: {uuid.uuid4().hex}\n"
        "folderAsset: yes\n"
        "DefaultImporter:\n"
        "  externalObjects: {}\n"
        "  userData: \n"
        "  assetBundleName: \n"
        "  assetBundleVariant: \n",
        encoding="utf-8",
    )


def ensure_text_meta(json_path: Path) -> None:
    meta = Path(str(json_path) + ".meta")
    if meta.is_file():
        return
    meta.write_text(
        "fileFormatVersion: 2\n"
        f"guid: {uuid.uuid4().hex}\n"
        "TextScriptImporter:\n"
        "  externalObjects: {}\n"
        "  userData: \n"
        "  assetBundleName: \n"
        "  assetBundleVariant: \n",
        encoding="utf-8",
    )


def sync_one(stem: str, check: bool) -> list[str]:
    missing: list[str] = []
    for suf in SUFFIXES:
        src = SRC / f"{stem}{suf}"
        dst = DST / f"{stem}{suf}"
        if not src.is_file():
            # .meta for hier/manifest may be absent on older exports — non-fatal for check of data files
            if suf.endswith(".meta") and (SRC / f"{stem}{suf[:-5]}").is_file():
                if check and not dst.is_file():
                    missing.append(dst.name)
                continue
            if not suf.endswith(".meta"):
                missing.append(src.name)
            continue
        if check:
            if not dst.is_file():
                missing.append(dst.name)
            continue
        DST.mkdir(parents=True, exist_ok=True)
        shutil.copy2(src, dst)
        if suf.endswith(".meta"):
            rewrite_guid(dst)
        elif suf.endswith(".json"):
            ensure_text_meta(dst)
    return missing


def main() -> int:
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--check", action="store_true")
    p.add_argument(
        "--all-fbx",
        action="store_true",
        help="Sync every *.fbx stem under Buildings (default when neither flag is set)",
    )
    p.add_argument(
        "--heroes-only",
        action="store_true",
        help="Sync only the HEROES shortlist (acceptance stems)",
    )
    args = p.parse_args()

    if not SRC.is_dir():
        raise SystemExit(f"missing {SRC}")

    if args.heroes_only and not args.all_fbx:
        stems = list(HEROES)
    else:
        # Default (and --all-fbx): every Buildings/*.fbx so Lab/Studio see door/window/stairs/etc.
        stems = sorted({f.stem for f in SRC.glob("*.fbx")})

    missing_all: list[str] = []
    for stem in stems:
        missing_all.extend(sync_one(stem, check=args.check))

    if args.check:
        # Require FBX + at least one manifest for each stem
        data_missing = [m for m in missing_all if not m.endswith(".meta")]
        print("STEMS", len(stems), "DATA_MISSING", len(data_missing))
        if data_missing:
            print("MISSING", ", ".join(data_missing[:20]))
            return 1
        print("sync_factory_buildings_ok")
        return 0

    ensure_folder_meta(DST)
    print("SYNCED", len(stems), "→", DST)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
