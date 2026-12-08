#!/usr/bin/env python3
"""Run Blender before/after destruction demos for A–H evidence pack (proxy, not PhysX)."""
from __future__ import annotations
import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
GEN = ROOT / "unity/Assets/BrawlArcano/Art/Generated/Buildings"
OUT = ROOT / "docs/unity/media"
BLENDER = "blender"

JOBS = [
    ("wall_stone_42", "A"),
    ("wall_stone_42", "B"),
    ("pillar_11", "C"),
    ("pillar_11", "E"),
    ("wizard_tower_99", "D"),
    ("wizard_tower_99", "E"),
    ("bridge_21", "C"),
    ("bridge_21", "F"),
    ("wall_wood_07", "G"),
    ("glass_03", "G"),
    ("house_55", "A"),
    ("house_55", "H"),
    ("gate_33", "A"),
    ("gate_33", "H"),
]


def main() -> int:
    results = []
    for stem, scenario in JOBS:
        fbx = GEN / f"{stem}.fbx"
        if not fbx.exists():
            results.append({"stem": stem, "scenario": scenario, "ok": False, "error": "missing_fbx"})
            continue
        cmd = [
            BLENDER,
            "--background",
            "--factory-startup",
            "--python",
            str(ROOT / "tools/asset_factory/render_destruction_demo.py"),
            "--",
            "--fbx",
            str(fbx),
            "--out-dir",
            str(OUT),
            "--scenario",
            scenario,
        ]
        cp = subprocess.run(cmd, cwd=str(ROOT), capture_output=True, text=True)
        # Last JSON line from script
        line = ""
        for ln in reversed(cp.stdout.splitlines()):
            if ln.strip().startswith("{"):
                line = ln.strip()
                break
        entry = {"stem": stem, "scenario": scenario, "exit": cp.returncode}
        if line:
            try:
                entry["report"] = json.loads(line)
                entry["ok"] = bool(entry["report"].get("ok")) and cp.returncode == 0
            except json.JSONDecodeError:
                entry["ok"] = False
                entry["raw"] = line[:500]
        else:
            entry["ok"] = False
            entry["stderr_tail"] = cp.stderr[-800:]
        results.append(entry)
        print(json.dumps({"stem": stem, "scenario": scenario, "ok": entry.get("ok"), "exit": cp.returncode}))

    summary = {
        "ok": all(r.get("ok") for r in results),
        "jobs": len(results),
        "passed": sum(1 for r in results if r.get("ok")),
        "results": results,
    }
    out = OUT / "destruction_demos_batch.json"
    out.write_text(json.dumps(summary, indent=2) + "\n")
    print(json.dumps({"ok": summary["ok"], "passed": summary["passed"], "jobs": summary["jobs"], "out": str(out)}))
    return 0 if summary["ok"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
