#!/usr/bin/env python3
"""License-neutral destruction gate: Suite T proxy + key headless checks.

Does NOT replace destruction_physx_gate.py (EditMode/PlayMode PhysX).
Exit 0 only when headless Suite T proxy reports failed:0 and proxy:true.
"""
from __future__ import annotations

import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SUITE = ROOT / "docs/unity/destruction_lab_suite_t.json"


def main() -> int:
    cmd = [sys.executable, str(ROOT / "tools/asset_factory/write_lab_suite_t_proxy.py")]
    print("+", " ".join(cmd), flush=True)
    code = subprocess.call(cmd, cwd=ROOT)
    if code != 0:
        print("HEADLESS_GATE FAIL suite_t_proxy_exit", code)
        return code
    if not SUITE.is_file():
        print("HEADLESS_GATE FAIL missing", SUITE)
        return 1
    data = json.loads(SUITE.read_text(encoding="utf-8"))
    failed = int(data.get("failed") or 0)
    proxy = bool(data.get("proxy"))
    physx = bool(data.get("physx"))
    print(
        "HEADLESS_GATE",
        "passed",
        data.get("passed"),
        "failed",
        failed,
        "proxy",
        proxy,
        "physx",
        physx,
    )
    if failed != 0:
        print("HEADLESS_GATE FAIL lines:", data.get("report") or data.get("lines"))
        return 1
    if not proxy or physx:
        print("HEADLESS_GATE FAIL expected proxy:true physx:false for this gate")
        return 1
    print("HEADLESS_GATE OK (PhysX still requires UNITY_LICENSE + destruction_physx_gate.py)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
