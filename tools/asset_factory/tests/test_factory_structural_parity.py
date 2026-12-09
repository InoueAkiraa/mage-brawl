#!/usr/bin/env python3
"""PreferFactory hier.manifest structural ids must match server layoutChunks names."""
from __future__ import annotations

import json
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
FACTORY = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Factory"

CASES = (
    ("wizard_tower_99", "tower", 183),
    ("house_55", "house", 144),
    ("curtain_77", "curtain", 163),
    ("ruins_88", "ruin", 102),
    ("bridge_21", "bridge", 70),
    ("pillar_11", "column", 71),
    ("gate_33", "gate", 74),
    ("stairs_14", "stairs", 42),
    ("window_08", "window", 46),
    ("door_05", "door", 14),
    ("foundation_02", "foundation", 128),
    ("beam_17", "beam", 30),
    ("floor_27", "floor", 81),
    ("roof_19", "roof", 39),
    # PreferFactory hero / biome stems (server layoutChunks ≡ Factory hier structural ids)
    ("tree_201", "tree", 72),
    ("bigtree_202", "bigtree", 92),
    ("statue_303", "statue", 63),
    ("obelisk_404", "obelisk", 62),
    ("crystal_301", "crystal", 56),
    ("glass_03", "glass", 46),
    ("astral_buttress_501", "astral_buttress", 82),
    ("glacier_buttress_502", "glacier_buttress", 82),
    ("glacier_portal_511", "glacier_portal", 227),
    ("volcano_portal_512", "volcano_portal", 227),
    ("sanctuary_portal_513", "sanctuary_portal", 227),
    ("sky_winch_521", "sky_winch", 69),
    ("sanctuary_brazier_531", "sanctuary_brazier", 52),
)


def structural_names(stem: str) -> set[str]:
    hier = FACTORY / f"{stem}.hier.manifest.json"
    plain = FACTORY / f"{stem}.manifest.json"
    path = hier if hier.is_file() else plain
    assert path.is_file(), path
    data = json.loads(path.read_text(encoding="utf-8"))
    names: set[str] = set()
    for c in data.get("chunks") or []:
        # Same filter as server layoutFromSource: only drop structural === false.
        if c.get("structural") is False:
            continue
        n = (c.get("name") or c.get("id") or "").strip()
        if n:
            names.add(n)
    return names


def server_layout_names(kind: str) -> set[str]:
    src = f"""
import {{ layoutChunks }} from {json.dumps(str(ROOT / "server/src/destructionChunks.ts"))};
const sd = {{
  id: "parity",
  kind: {json.dumps(kind)},
  shape: {json.dumps("cyl" if kind == "tower" else "box")},
  x: 0, z: 0, h: 8, r: 1.2, w: 5.5, d: 4.8, hp: 200
}};
const cells = layoutChunks(sd);
process.stdout.write(JSON.stringify(cells.map((c) => c.name)));
"""
    with tempfile.NamedTemporaryFile("w", suffix=".mts", delete=False) as f:
        f.write(src)
        tmp = Path(f.name)
    try:
        out = subprocess.check_output(
            ["npx", "--prefix", str(ROOT / "server"), "tsx", str(tmp)],
            cwd=ROOT,
            text=True,
        ).strip()
    finally:
        tmp.unlink(missing_ok=True)
    return set(json.loads(out))


def main() -> int:
    for stem, kind, expect_n in CASES:
        struct = structural_names(stem)
        assert len(struct) == expect_n, f"{stem}: structural={len(struct)} expected {expect_n}"
        server = server_layout_names(kind)
        missing = sorted(struct - server)[:8]
        extra = sorted(server - struct)[:8]
        assert not missing, f"{stem}/{kind}: server missing structural ids {missing}"
        assert not extra, f"{stem}/{kind}: server extra ids {extra}"
        print(f"ok {stem} kind={kind} n={len(struct)}")
    print("factory_structural_parity_ok")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except AssertionError as e:
        print("FAIL", e, file=sys.stderr)
        raise SystemExit(1)
