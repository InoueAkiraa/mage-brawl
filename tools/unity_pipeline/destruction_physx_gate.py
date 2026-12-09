#!/usr/bin/env python3
"""Run Destruction EditMode + PlayMode PhysX gate after Unity Personal is active.

Summary → docs/unity/destruction_test_m_physx.json
Metrics sample → docs/unity/destruction_test_m_physx_metrics.json (Lab/TestM)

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
METRICS = ROOT / "docs/unity/destruction_test_m_physx_metrics.json"
LICENSE = ROOT / "tools/unity_pipeline/unity_personal_license.py"
PIPELINE = ROOT / "tools/unity_pipeline/pipeline.py"


def license_ready() -> bool:
    return subprocess.run([sys.executable, str(LICENSE), "status"]).returncode == 0


def try_install_from_env() -> bool:
    """If credentials / UNITY_LICENSE / entitlement xml / .ulf appeared, activate first."""
    import os

    if license_ready():
        return True
    email = os.environ.get("UNITY_EMAIL", "").strip()
    password = os.environ.get("UNITY_PASSWORD", "").strip()
    if email and password:
        print("PHYSX_GATE: attempting online activate via UNITY_EMAIL")
        if subprocess.run([sys.executable, str(LICENSE), "activate"]).returncode == 0 and license_ready():
            return True
    env = os.environ.get("UNITY_LICENSE", "").strip()
    candidates = [
        Path("/opt/cursor/artifacts/UnityEntitlementLicense.xml"),
        Path("/opt/cursor/artifacts/Unity_lic.ulf"),
        Path("/agent/UnityEntitlementLicense.xml"),
        Path("/agent/Unity_lic.ulf"),
        Path("/tmp/UnityEntitlementLicense.xml"),
        Path("/tmp/Unity_lic.ulf"),
        Path.home() / ".config/unity3d/Unity/licenses/UnityEntitlementLicense.xml",
        Path.home() / ".local/share/unity3d/Unity/Unity_lic.ulf",
        ROOT / "UnityEntitlementLicense.xml",
        ROOT / "Unity_lic.ulf",
        ROOT / "secrets" / "UnityEntitlementLicense.xml",
        ROOT / "secrets" / "Unity_lic.ulf",
    ]
    artifacts = Path("/opt/cursor/artifacts")
    if artifacts.is_dir():
        candidates.extend(sorted(artifacts.glob("*.ulf")))
        candidates.extend(sorted(artifacts.glob("*Entitlement*.xml")))
    for folder in (Path("/tmp"), Path("/agent")):
        if folder.is_dir():
            candidates.extend(sorted(folder.glob("Unity*.ulf")))
            candidates.extend(sorted(folder.glob("*Entitlement*.xml")))
    lic = next((c for c in candidates if c.is_file()), None)
    if env or lic:
        print("PHYSX_GATE: attempting install-lic from UNITY_LICENSE /", lic or "env")
        cmd = [sys.executable, str(LICENSE), "install-lic"]
        if lic and not env:
            cmd.extend(["--file", str(lic)])
        code = subprocess.run(cmd).returncode
        return code == 0 and license_ready()
    return False


def load_json(path: Path) -> dict | None:
    if not path.is_file():
        return None
    try:
        return json.loads(path.read_text(encoding="utf-8"))
    except json.JSONDecodeError:
        return None


def suite_physx_ok(suite: dict | None) -> bool:
    """True only for Lab PhysX suite T — headless proxy (proxy:true) never qualifies."""
    if not suite:
        return False
    if suite.get("schema") != "destruction.lab_suite_t.v1":
        return False
    if int(suite.get("failed") or 0) != 0:
        return False
    return suite.get("physx") is True and suite.get("proxy") is False


def parse_nunit(xml_path: Path) -> dict:
    if not xml_path.is_file():
        return {"present": False, "passed": 0, "failed": 0, "total": 0, "cases": []}
    root = ET.parse(xml_path).getroot()
    cases = []
    passed = failed = 0
    for case in root.iter("test-case"):
        name = case.attrib.get("name") or case.attrib.get("fullname") or ""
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

    artifacts = {
        "lab_suite_t": "docs/unity/destruction_lab_suite_t.json",
        "metrics": "docs/unity/destruction_test_m_physx_metrics.json",
        "summary": "docs/unity/destruction_test_m_physx.json",
        "editmode": "art-review/unity-migration/editmode.xml",
        "playmode": "art-review/unity-migration/playmode.xml",
    }

    if not try_install_from_env():
        blocked = {
            "schema": 2,
            "method": "Unity Test Framework EditMode+PlayMode + Lab suite T after Personal license",
            "license": "missing",
            "overall_ok": False,
            "blocker": "Unity Editor license entitlement unavailable",
            "personal_path": "Hub Personal → UnityEntitlementLicense.xml (not .ulf) OR UNITY_EMAIL+UNITY_PASSWORD activate",
            "install": "python3 tools/unity_pipeline/unity_personal_license.py activate",
            "secret": "UNITY_EMAIL + UNITY_PASSWORD (preferred); or UNITY_LICENSE = entitlement XML / legacy .ulf",
            "windows_store_hub": "%LOCALAPPDATA%\\Packages\\UnityTechnologies.UnityHub_*\\LocalCache\\Local\\Unity\\licenses\\UnityEntitlementLicense.xml",
            "after_license": [
                "python3 tools/unity_pipeline/unity_personal_license.py status",
                "python3 tools/unity_pipeline/destruction_physx_gate.py",
                "OR local (Hub already logged in): tools/unity_pipeline/run_physx_gate_local.ps1",
            ],
            "artifacts": artifacts,
            "note": "Modern Hub Personal uses entitlement XML, not .ulf. Copying XML alone often fails headless without access token. Headless Bullet ≠ PhysX.",
        }
        OUT.parent.mkdir(parents=True, exist_ok=True)
        OUT.write_text(json.dumps(blocked, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print("WROTE", OUT)
        print(
            "PHYSX_GATE BLOCKED: set UNITY_EMAIL+UNITY_PASSWORD (activate) "
            "or UNITY_LICENSE / UnityEntitlementLicense.xml — .ulf is legacy. "
            "Local Hub: tools/unity_pipeline/run_physx_gate_local.ps1"
        )
        raise SystemExit(2)

    REVIEW.mkdir(parents=True, exist_ok=True)
    # Scope UTF tests to Destruction assemblies/filters — Chaos/UI PlayMode smokes must not fail A–M gate.
    edit_cmd = [
        sys.executable,
        str(PIPELINE),
        "editmode",
        "--test-filter",
        "Destruction",
    ]
    play_cmd = [
        sys.executable,
        str(PIPELINE),
        "playmode",
        "--assembly-names",
        "BrawlArcano.PlayModeTests",
        "--test-filter",
        "DestructionLabSmoke",
    ]
    if not a.skip_editmode:
        subprocess.run(edit_cmd, check=True)
    if not a.skip_playmode:
        subprocess.run(play_cmd, check=True)

    edit = parse_nunit(REVIEW / "editmode.xml")
    play = parse_nunit(REVIEW / "playmode.xml")
    suite = load_json(ROOT / "docs/unity/destruction_lab_suite_t.json")
    metrics = load_json(METRICS)
    if metrics and metrics.get("schema") != "destruction.test_m.physx.v1":
        metrics = None
    if metrics and "avgMs" not in metrics:
        metrics = None

    smoke = play.get("destruction_cases") or []
    smoke_failed = sum(1 for c in smoke if c.get("result") not in ("Passed", "Skipped", ""))
    suite_failed = int((suite or {}).get("failed") or 0)
    metrics_ok = bool(metrics and "avgMs" in metrics and metrics.get("schema") == "destruction.test_m.physx.v1")
    suite_ok = suite_physx_ok(suite)
    edit_ok = a.skip_editmode or (bool(edit.get("present")) and edit.get("failed", 1) == 0)
    play_ok = a.skip_playmode or (bool(play.get("present")) and play.get("failed", 1) == 0 and smoke_failed == 0)
    overall = edit_ok and play_ok and suite_ok and metrics_ok
    report = {
        "schema": 2,
        "method": "Unity Test Framework EditMode+PlayMode + Lab suite T after Personal license",
        "license": "ok",
        "skip_editmode": a.skip_editmode,
        "skip_playmode": a.skip_playmode,
        "editmode": edit,
        "playmode": play,
        "destruction_lab_smoke": smoke,
        "lab_suite_t": suite,
        "metrics": metrics if metrics_ok else None,
        "metrics_path": str(METRICS.relative_to(ROOT)),
        "metrics_ok": metrics_ok,
        "suite_ok": suite_ok,
        "edit_ok": edit_ok,
        "play_ok": play_ok,
        "overall_ok": overall,
        "smoke_failed": smoke_failed,
        "suite_failed": suite_failed,
        "artifacts": artifacts,
        "note": "Requires PhysX PlayMode; headless Bullet/proxy demos are not substitutes.",
    }
    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("WROTE", OUT)
    print("PHYSX_GATE", "PASS" if report["overall_ok"] else "FAIL")
    raise SystemExit(0 if report["overall_ok"] else 1)


if __name__ == "__main__":
    main()
