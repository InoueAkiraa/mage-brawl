#!/usr/bin/env python3
"""PreferFactory registries must stay in sync across server / Unity / coverage / kit_layout."""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]


def ts_stems() -> dict[str, str]:
    text = (ROOT / "server/src/destructionChunks.ts").read_text(encoding="utf-8")
    block = re.search(
        r"const PREFER_FACTORY_STEM:\s*Record<string,\s*string>\s*=\s*\{(.*?)\n\};",
        text,
        re.S,
    )
    assert block, "PREFER_FACTORY_STEM missing in destructionChunks.ts"
    out: dict[str, str] = {}
    for m in re.finditer(r"(\w+)\s*:\s*\"([^\"]+)\"", block.group(1)):
        out[m.group(1)] = m.group(2)
    assert out, "empty PREFER_FACTORY_STEM"
    return out


def csharp_kinds() -> set[str]:
    text = (
        ROOT / "unity/Assets/BrawlArcano/Destruction/RuntimeMeshChunker.cs"
    ).read_text(encoding="utf-8")
    fn = re.search(
        r"public static bool PreferFactoryOverDamageKit\(string kind\)\{(.*?)\n\s*\}",
        text,
        re.S,
    )
    assert fn, "PreferFactoryOverDamageKit missing"
    kinds = set(re.findall(r'kind=="([^"]+)"', fn.group(1)))
    assert kinds, "no PreferFactory kinds parsed from C#"
    return kinds


def py_coverage_stems() -> dict[str, str]:
    text = (ROOT / "tools/asset_factory/structure_coverage_report.py").read_text(
        encoding="utf-8"
    )
    block = re.search(r"PREFER_FACTORY_STEM\s*=\s*\{(.*?)\}", text, re.S)
    assert block, "PREFER_FACTORY_STEM missing in structure_coverage_report.py"
    out: dict[str, str] = {}
    for m in re.finditer(r'"(\w+)"\s*:\s*"([^"]+)"', block.group(1)):
        out[m.group(1)] = m.group(2)
    assert out
    return out


def kit_layout_kinds() -> set[str]:
    text = (ROOT / "tools/asset_factory/kit_layout.py").read_text(encoding="utf-8")
    block = re.search(r"PREFER_FACTORY_KINDS\s*=\s*frozenset\(\s*\{(.*?)\}\s*\)", text, re.S)
    assert block, "PREFER_FACTORY_KINDS missing"
    kinds = set(re.findall(r'"([^"]+)"', block.group(1)))
    assert kinds
    return kinds


def main() -> int:
    ts = ts_stems()
    cs = csharp_kinds()
    py = py_coverage_stems()
    kit = kit_layout_kinds()

    ts_kinds = set(ts)
    missing_cs = sorted(ts_kinds - cs)
    extra_cs = sorted(cs - ts_kinds)
    assert not missing_cs, f"C# PreferFactory missing kinds present in server: {missing_cs}"
    assert not extra_cs, f"C# PreferFactory extras not in server: {extra_cs}"

    assert ts == py, (
        "server PREFER_FACTORY_STEM ≠ structure_coverage_report.PREFER_FACTORY_STEM: "
        f"only_ts={sorted(set(ts)-set(py))} only_py={sorted(set(py)-set(ts))}"
    )

    missing_kit = sorted(ts_kinds - kit)
    assert not missing_kit, f"kit_layout.PREFER_FACTORY_KINDS missing: {missing_kit}"

    print(f"prefer_factory_registry_sync_ok kinds={len(ts)} stems={len(set(ts.values()))}")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except AssertionError as e:
        print("FAIL", e, file=sys.stderr)
        raise SystemExit(1)
