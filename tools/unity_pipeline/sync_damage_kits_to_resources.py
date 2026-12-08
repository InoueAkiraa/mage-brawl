#!/usr/bin/env python3
"""Copy Art/Generated/DamageKits/*.fbx(+meta) into Resources for runtime ashlar without ProjectBuilder.

ArtCatalog.Model falls back to Resources.Load("Destruction/DamageKits/<key>") so
ArenaFactory can resolve damage_* kits even when ArtCatalog.asset was not rebuilt
on a licensed Editor.

Rewrites .meta GUIDs on copy so Resources never shares GUID with Art/Generated.
"""
from __future__ import annotations

import argparse
import re
import shutil
import uuid
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "unity/Assets/BrawlArcano/Art/Generated/DamageKits"
DST = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/DamageKits"
GUID_RE = re.compile(r"^(guid:\s*)([0-9a-fA-F]{32})\s*$", re.M)


def rewrite_guid(meta_path: Path) -> None:
    text = meta_path.read_text(encoding="utf-8", errors="replace")
    new = uuid.uuid4().hex
    if not GUID_RE.search(text):
        text = f"fileFormatVersion: 2\nguid: {new}\n" + text
    else:
        text = GUID_RE.sub(rf"\g<1>{new}", text, count=1)
    meta_path.write_text(text, encoding="utf-8")


def main() -> int:
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--check", action="store_true", help="Verify Resources mirrors DamageKits FBX")
    p.add_argument("--rewrite-guids", action="store_true", help="Force re-copy + unique GUIDs")
    args = p.parse_args()
    if not SRC.is_dir():
        raise SystemExit(f"missing {SRC}")
    fbx = sorted(SRC.glob("damage_*.fbx"))
    if not fbx:
        raise SystemExit(f"no damage_*.fbx in {SRC}")
    if args.check and not args.rewrite_guids:
        missing = [f.name for f in fbx if not (DST / f.name).is_file()]
        print("SRC", len(fbx), "DST_missing", len(missing))
        if missing:
            print("MISSING", ", ".join(missing[:12]))
            return 1
        # Soft warn on GUID collisions
        collisions = 0
        for f in fbx:
            sm, dm = Path(str(f) + ".meta"), DST / (f.name + ".meta")
            if sm.is_file() and dm.is_file():
                sg = next((ln.split(":", 1)[1].strip() for ln in sm.read_text().splitlines() if ln.startswith("guid:")), "")
                dg = next((ln.split(":", 1)[1].strip() for ln in dm.read_text().splitlines() if ln.startswith("guid:")), "")
                if sg and sg == dg:
                    collisions += 1
        if collisions:
            print(f"GUID_COLLISIONS {collisions} (run without --check to rewrite)")
            return 1
        print("sync_damage_kits_ok")
        return 0
    DST.mkdir(parents=True, exist_ok=True)
    copied = 0
    for f in fbx:
        shutil.copy2(f, DST / f.name)
        meta = Path(str(f) + ".meta")
        dst_meta = DST / (f.name + ".meta")
        if meta.is_file():
            shutil.copy2(meta, dst_meta)
            rewrite_guid(dst_meta)
        copied += 1
    kit_meta = Path(str(DST) + ".meta")
    if not kit_meta.is_file():
        kit_meta.write_text(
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
    else:
        rewrite_guid(kit_meta)
    print("COPIED", copied, "→", DST, "(unique GUIDs)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
