#!/usr/bin/env python3
"""PreferFactory kinds must be covered by DamageKit layout export (or documented alias)."""
from __future__ import annotations

import importlib.util
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]


def load_export_mod():
    path = ROOT / "tools/asset_factory/export_damage_kits_from_layouts.py"
    spec = importlib.util.spec_from_file_location("export_damage_kits_from_layouts", path)
    assert spec and spec.loader
    mod = importlib.util.module_from_spec(spec)
    # Avoid running Blender import side effects — only need KINDS + LAYOUTS path.
    sys.modules[spec.name] = mod
    # Module imports staged_blocks at load; allow failure only after KINDS is set by reading source.
    text = path.read_text(encoding="utf-8")
    return text


def prefer_factory_kinds() -> set[str]:
    text = (ROOT / "tools/asset_factory/kit_layout.py").read_text(encoding="utf-8")
    import re

    block = re.search(r"PREFER_FACTORY_KINDS\s*=\s*frozenset\(\s*\{(.*?)\}\s*\)", text, re.S)
    assert block
    return set(re.findall(r'"([^"]+)"', block.group(1)))


def export_kinds() -> set[str]:
    text = load_export_mod()
    import re

    block = re.search(r"^KINDS\s*=\s*\((.*?)\)", text, re.S | re.M)
    assert block, "KINDS missing in export_damage_kits_from_layouts.py"
    return set(re.findall(r'"([^"]+)"', block.group(1)))


def main() -> int:
    prefer = prefer_factory_kinds()
    exported = export_kinds()
    # Documented aliases: pillar→column layout; glass→damage_crystal (crystal layout).
    aliases = {"pillar": "column", "glass": "crystal"}
    missing = []
    for kind in sorted(prefer):
        target = aliases.get(kind, kind)
        if target not in exported:
            missing.append(f"{kind}→{target}")
            continue
        layout = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/KitLayouts" / f"{target}.json"
        assert layout.is_file(), f"missing KitLayout for PreferFactory export target {target}"
        fbx = ROOT / "unity/Assets/BrawlArcano/Art/Generated/DamageKits" / f"damage_{target}.fbx"
        assert fbx.is_file(), f"missing DamageKit FBX damage_{target}.fbx (regen via export_damage_kits_from_layouts)"
    assert not missing, f"export KINDS missing PreferFactory targets: {missing}"
    print(f"export_damage_kits_covers_prefer_factory_ok kinds={len(exported)} prefer={len(prefer)}")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except AssertionError as e:
        print("FAIL", e, file=sys.stderr)
        raise SystemExit(1)
