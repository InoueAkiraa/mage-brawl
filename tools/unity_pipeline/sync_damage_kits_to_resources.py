#!/usr/bin/env python3
"""Copy Art/Generated/DamageKits/*.fbx(+meta) into Resources for runtime ashlar without ProjectBuilder.

ArtCatalog.Model falls back to Resources.Load("Destruction/DamageKits/<key>") so
ArenaFactory can resolve damage_* kits even when ArtCatalog.asset was not rebuilt
on a licensed Editor.
"""
from __future__ import annotations

import argparse
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "unity/Assets/BrawlArcano/Art/Generated/DamageKits"
DST = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/DamageKits"


def main() -> int:
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--check", action="store_true", help="Verify Resources mirrors DamageKits FBX")
    args = p.parse_args()
    if not SRC.is_dir():
        raise SystemExit(f"missing {SRC}")
    fbx = sorted(SRC.glob("damage_*.fbx"))
    if not fbx:
        raise SystemExit(f"no damage_*.fbx in {SRC}")
    if args.check:
        missing = [f.name for f in fbx if not (DST / f.name).is_file()]
        print("SRC", len(fbx), "DST_missing", len(missing))
        if missing:
            print("MISSING", ", ".join(missing[:12]))
            return 1
        print("sync_damage_kits_ok")
        return 0
    DST.mkdir(parents=True, exist_ok=True)
    copied = 0
    for f in fbx:
        shutil.copy2(f, DST / f.name)
        meta = Path(str(f) + ".meta")
        if meta.is_file():
            shutil.copy2(meta, DST / (f.name + ".meta"))
        copied += 1
    # Folder meta for Unity
    folder_meta = DST.with_suffix(DST.suffix + ".meta") if False else DST.parent / "DamageKits.meta"
    # DST is .../DamageKits — write meta beside it if missing
    kit_meta = Path(str(DST) + ".meta")
    if not kit_meta.is_file():
        kit_meta.write_text(
            "fileFormatVersion: 2\n"
            "guid: c0ffeed1a9e4b001c0ffeed1a9e4b002\n"
            "folderAsset: yes\n"
            "DefaultImporter:\n"
            "  externalObjects: {}\n"
            "  userData: \n"
            "  assetBundleName: \n"
            "  assetBundleVariant: \n",
            encoding="utf-8",
        )
    print("COPIED", copied, "→", DST)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
