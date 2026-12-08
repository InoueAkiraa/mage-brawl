#!/usr/bin/env python3
"""Run Destruction EditMode + PlayMode PhysX gate after Unity Personal is active.

Writes docs/unity/destruction_test_m_physx.json summary from test results when possible.
Blocked without a valid Editor license — use unity_personal_license.py first.
"""
from __future__ import annotations

import argparse
import json
import re
import subprocess
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
REVIEW = ROOT / "art-review/unity-migration"
OUT = ROOT / "docs/unity/destruction_test_m_physx.json"
LICENSE = ROOT / "tools/unity_pipeline/unity_personal_license.py"
PIPELINE = ROOT / "tools/unity_pipeline/pipeline.py"


def license_ready() -> bool:
    return subprocess.run([sys.executable, str(LICENSE), "status"]).returncode == 0


def try_install_from_env() -> bool:
    """If UNITY_LICENSE / artifact .ulf appeared, install before declaring blocked."""
    import os

    if license_ready():
        return True
    env = os.environ.get("UNITY_LICENSE", "").strip()
    candidates = [
        Path("/opt/cursor/artifacts/Unity_lic.ulf"),
        Path.home() / ".local/share/unity3d/Unity/Unity_lic.ulf",
    ]
    if env or any(c.is_file() for c in candidates):
        print("PHYSX_GATE: attempting install-lic from UNITY_LICENSE / artifacts")
        code = subprocess.run([sys.executable, str(LICENSE), "install-lic"]).returncode
        return code == 0 and license_ready()
    return False


def parse_nunit(xml_path: Path) -> dict:
    if not xml_path.is_file():
        return {"present": False, "passed": 0, "failed": 0, "total": 0, "cases": []}
    root = ET.parse(xml_path).getroot()
    cases = []
    passed = failed = 0
    for case in root.iter("test-case"):
        name = case.attrib.get("name") or case.attrib.get("fullname") or ""
        if "Destruction" not in name and "DestructionLabSmoke" not in name:
            # Keep all cases but tag destruction ones for summary focus.
            pass
        result = case.attrib.get("result", "")
        if result == "Passed":
            passed += 1
        elif result in ("Failed", "Inconclusive", "Error"):
            failed += 1
        cases.append({"name": name, "result": result})
    return {
        "present": True,
        "passed": passed,
        "failed": failed,
        "total": passed + failed,
        "destruction_cases": [c for c in cases if re.search(r"Destruction", c["name"])],
        "cases": cases,
    }


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--skip-editmode", action="store_true")
    p.add_argument("--skip-playmode", action="store_true")
    a = p.parse_args()

    if not try_install_from_env():
        blocked = {
            "schema": 1,
            "method": "Unity Test Framework EditMode+PlayMode after Personal license",
            "license": "missing",
            "overall_ok": False,
            "blocker": "Unity Editor license entitlement unavailable",
            "personal_path": "Unity Hub → Personal → copy Unity_lic.ulf → install-lic",
            "install": "python3 tools/unity_pipeline/unity_personal_license.py install-lic --ulf /caminho/Unity_lic.ulf",
            "note": "Unity 6 Personal is Hub-only; ALF→ULF is not for Personal",
        }
        OUT.parent.mkdir(parents=True, exist_ok=True)
        OUT.write_text(json.dumps(blocked, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print("WROTE", OUT)
        print("PHYSX_GATE BLOCKED: Unity Personal via Hub → Unity_lic.ulf → install-lic")
        raise SystemExit(2)

    REVIEW.mkdir(parents=True, exist_ok=True)
    if not a.skip_editmode:
        subprocess.run([sys.executable, str(PIPELINE), "editmode"], check=True)
    if not a.skip_playmode:
        # PlayMode needs a display; pipeline playmode is used as-is.
        subprocess.run([sys.executable, str(PIPELINE), "playmode"], check=True)

    edit = parse_nunit(REVIEW / "editmode.xml")
    play = parse_nunit(REVIEW / "playmode.xml")
    report = {
        "schema": 1,
        "method": "Unity Test Framework EditMode+PlayMode after Personal license",
        "license": "ok",
        "editmode": edit,
        "playmode": play,
        "destruction_lab_smoke": play.get("destruction_cases") or [],
        "overall_ok": edit.get("failed", 1) == 0 and play.get("failed", 1) == 0 and play.get("present"),
    }
    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("WROTE", OUT)
    print("PHYSX_GATE", "PASS" if report["overall_ok"] else "FAIL")
    raise SystemExit(0 if report["overall_ok"] else 1)


if __name__ == "__main__":
    main()
