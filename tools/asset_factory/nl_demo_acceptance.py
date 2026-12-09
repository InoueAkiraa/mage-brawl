#!/usr/bin/env python3
"""End-to-end NL demo evidence for the Destructible Asset Factory goal.

Runs: NL parse → plan (wizard tower) → simulate A/C/D/E → rigid tip proxy →
writes docs/unity/destruction_nl_demo.json. Does not claim PhysX completion.
"""
from __future__ import annotations

import json
import subprocess
import sys
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "docs/unity/destruction_nl_demo.json"
REQUEST = "torre de mago antiga, três andares, pedra irregular, seed 99"


def run(cmd: list[str]) -> dict:
    cp = subprocess.run(cmd, cwd=str(ROOT), capture_output=True, text=True)
    return {
        "cmd": " ".join(cmd),
        "exit_code": cp.returncode,
        "ok": cp.returncode == 0,
        "stdout_tail": (cp.stdout or "")[-1500:],
        "stderr_tail": (cp.stderr or "")[-800:],
    }


def main() -> int:
    steps = []
    steps.append(run(["python3", "tools/asset_factory/nl_request.py", REQUEST]))
    nl: dict = {"ok": steps[-1]["ok"]}
    raw = (steps[-1].get("stdout_tail") or "").strip()
    # nl_request prints pretty JSON; recover from last complete object if truncated tail.
    if raw.startswith("{"):
        try:
            nl = json.loads(raw)
        except json.JSONDecodeError:
            start = raw.find("{")
            end = raw.rfind("}")
            if start >= 0 and end > start:
                try:
                    nl = json.loads(raw[start : end + 1])
                except json.JSONDecodeError:
                    pass

    steps.append(
        run(
            [
                "python3",
                "tools/asset_factory/simulate_destruction.py",
                "--type",
                "wizard_tower",
                "--seed",
                "99",
                "--scenario",
                "all",
            ]
        )
    )
    steps.append(
        run(
            [
                "python3",
                "tools/asset_factory/simulate_rigid_collapse.py",
                "--type",
                "wizard_tower",
                "--seed",
                "99",
                "--scenario",
                "both",
                "--out",
                "docs/unity/destruction_rigid_collapse.json",
            ]
        )
    )

    asset = ROOT / "unity/Assets/BrawlArcano/Art/Generated/Buildings/wizard_tower_99.fbx"
    man = ROOT / "unity/Assets/BrawlArcano/Art/Generated/Buildings/wizard_tower_99.manifest.json"
    preview = ROOT / "unity/Assets/BrawlArcano/Art/Generated/Buildings/wizard_tower_99_preview.png"
    resources = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Factory/wizard_tower_99.fbx"

    report = {
        "generated_at_utc": datetime.now(timezone.utc).isoformat(),
        "request": REQUEST,
        "nl": nl,
        "steps": [{"cmd": s["cmd"], "ok": s["ok"], "exit_code": s["exit_code"]} for s in steps],
        "artifacts": {
            "fbx": asset.is_file(),
            "manifest": man.is_file(),
            "preview": preview.is_file(),
            "resources_factory": resources.is_file(),
            "rigid_collapse": (ROOT / "docs/unity/destruction_rigid_collapse.json").is_file(),
        },
        "physx_required": True,
        "physx_completed": False,
        "note": "Headless NL→plan→sim→tip proxy. Licensed PlayMode still required for PhysX A–M.",
        "ok": all(s["ok"] for s in steps) and asset.is_file() and man.is_file(),
    }
    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print("WROTE", OUT)
    print(json.dumps({"ok": report["ok"], "artifacts": report["artifacts"]}, indent=2))
    return 0 if report["ok"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
