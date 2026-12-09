#!/usr/bin/env python3
"""Parity: Python plan_layout mirrors server destructionChunks.layoutChunksWithSize."""
from __future__ import annotations

import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tools/asset_factory"))

from plan_layout import layout_from_plan, plan_key_for  # noqa: E402


CASES = [
    {"id": "w1", "kind": "wall", "shape": "box", "x": 0, "z": 0, "h": 3, "w": 4, "d": 0.6, "hp": 100},
    {"id": "c1", "kind": "column", "shape": "cyl", "x": 2, "z": -1, "h": 4, "r": 0.4, "hp": 100},
    {"id": "t1", "kind": "tower", "shape": "box", "x": 5, "z": 3, "h": 6, "w": 2.2, "d": 2.2, "hp": 120},
    {"id": "h1", "kind": "house", "shape": "box", "x": 4, "z": -2, "h": 4.2, "w": 5.5, "d": 4.8, "hp": 160},
    {"id": "r1", "kind": "ruin", "shape": "box", "x": -3, "z": 5, "h": 2.4, "w": 5.0, "d": 0.8, "hp": 110},
]


def server_layouts(cases: list[dict]) -> dict:
    script = Path("/tmp/mage_brawl_plan_layout_dump.mts")
    script.write_text(
        "import { layoutChunksWithSize } from '"
        + str(ROOT / "server/src/destructionChunks.ts")
        + "';\n"
        f"const cases = {json.dumps(cases)};\n"
        "const out: Record<string, unknown> = {};\n"
        "for (const sd of cases) out[sd.id] = layoutChunksWithSize(sd as any);\n"
        "console.log(JSON.stringify(out));\n",
        encoding="utf-8",
    )
    cp = subprocess.run(
        ["npx", "tsx", str(script)],
        cwd=str(ROOT / "server"),
        capture_output=True,
        text=True,
        check=True,
    )
    line = [ln for ln in cp.stdout.splitlines() if ln.strip().startswith("{")][-1]
    return json.loads(line)


def max_delta(a: list[dict], b: list[dict]) -> float:
    m = 0.0
    for i in range(min(len(a), len(b))):
        for k in ("x", "y", "z", "hx", "hy", "hz", "strength"):
            m = max(m, abs(float(a[i][k]) - float(b[i][k])))
        if a[i]["name"] != b[i]["name"]:
            raise AssertionError(f"name mismatch {a[i]['name']} vs {b[i]['name']}")
    return m


def main() -> int:
    assert plan_key_for("curtain") == "curtain"
    assert plan_key_for("bridge") == "bridge"
    assert plan_key_for("glass") == "crystal"
    server = server_layouts(CASES)
    for sd in CASES:
        py = layout_from_plan(sd)
        assert py is not None and len(py) >= 4, sd["kind"]
        ts = server[sd["id"]]
        assert len(py) == len(ts), (sd["kind"], len(py), len(ts))
        delta = max_delta(py, ts)
        assert delta < 1e-6, (sd["kind"], delta, py[0], ts[0])
        print(f"ok {sd['kind']} chunks={len(py)} delta={delta}")
    print("plan_layout_parity_ok")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
