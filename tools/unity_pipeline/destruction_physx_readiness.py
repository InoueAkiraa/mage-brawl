#!/usr/bin/env python3
"""Score PhysX A–M readiness without a Unity license.

Writes docs/unity/destruction_physx_readiness.json. overall_ready is True only when
license is OK AND gate artifacts would be expected; without license, lists blockers.
"""
from __future__ import annotations

import json
import subprocess
import sys
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "docs/unity/destruction_physx_readiness.json"
LICENSE = ROOT / "tools/unity_pipeline/unity_personal_license.py"


def ok(cmd: list[str]) -> bool:
    try:
        return subprocess.run(cmd, cwd=str(ROOT), capture_output=True, text=True).returncode == 0
    except OSError:
        return False


def file_ok(rel: str) -> bool:
    return (ROOT / rel).is_file()


def main() -> int:
    license_ok = ok([sys.executable, str(LICENSE), "status"])
    checks = {
        "coverage_v6_true_ashlar": False,
        "goal_audit_headless": False,
        "bullet_d_tip": False,
        "reference_compile_script": file_ok("tools/unity_pipeline/compile_references.py"),
        "lab_scene": file_ok("unity/Assets/BrawlArcano/Sandbox/DestructionLaboratory.unity"),
        "lab_smoke_playmode": file_ok(
            "unity/Assets/BrawlArcano/Tests/PlayMode/DestructionLabSmoke.cs"
        ),
        "gate_script": file_ok("tools/unity_pipeline/destruction_physx_gate.py"),
        "metrics_path_const": False,
        "lab_suite_artifact": file_ok("docs/unity/destruction_lab_suite_t.json"),
        "metrics_artifact": file_ok("docs/unity/destruction_test_m_physx_metrics.json"),
        "editmode_xml": file_ok("art-review/unity-migration/editmode.xml"),
        "playmode_xml": file_ok("art-review/unity-migration/playmode.xml"),
        "unity_license": license_ok,
    }

    cov_path = ROOT / "docs/unity/destruction_structure_coverage.json"
    if cov_path.is_file():
        cov = json.loads(cov_path.read_text(encoding="utf-8"))
        s = cov.get("summary") or {}
        checks["coverage_v6_true_ashlar"] = (
            cov.get("schema") == "destruction.structure_coverage.v6"
            and float(s.get("true_ashlar_eligible_ratio") or 0) >= 1.0
            and int(s.get("eligible") or 0) >= 131
        )

    audit_path = ROOT / "docs/unity/destruction_goal_audit.json"
    if audit_path.is_file():
        audit = json.loads(audit_path.read_text(encoding="utf-8"))
        checks["goal_audit_headless"] = bool(audit.get("overall_headless_ok"))

    bullet_d = ROOT / "docs/unity/destruction_blender_phys_collapse_D.json"
    if bullet_d.is_file():
        d = json.loads(bullet_d.read_text(encoding="utf-8"))
        tip = float(d.get("tip_deg_approx") or 0)
        lever = float(d.get("lever_m") or 0)
        drop = float(d.get("com_drop_m") or 0)
        checks["bullet_d_tip"] = bool(d.get("ok")) and (
            tip >= 8 or lever >= 0.35 or drop >= 0.8
        )

    metrics_cs = ROOT / "unity/Assets/BrawlArcano/Destruction/DestructionMetrics.cs"
    if metrics_cs.is_file():
        text = metrics_cs.read_text(encoding="utf-8")
        checks["metrics_path_const"] = "destruction_test_m_physx_metrics.json" in text

    headless_ready = all(
        checks[k]
        for k in (
            "coverage_v6_true_ashlar",
            "goal_audit_headless",
            "bullet_d_tip",
            "reference_compile_script",
            "lab_scene",
            "lab_smoke_playmode",
            "gate_script",
            "metrics_path_const",
        )
    )
    physx_artifacts = all(
        checks[k]
        for k in ("lab_suite_artifact", "metrics_artifact", "editmode_xml", "playmode_xml")
    )
    overall = headless_ready and license_ok and physx_artifacts

    blockers = []
    if not license_ok:
        blockers.append(
            "Hub Personal already logged in (Microsoft Store ok): "
            "powershell -ExecutionPolicy Bypass -File tools/unity_pipeline/run_physx_gate_local.ps1 "
            "(UnityEntitlementLicense.xml — not .ulf). "
            "Optional cloud: UNITY_EMAIL+UNITY_PASSWORD activate."
        )
    if license_ok and not physx_artifacts:
        blockers.append(
            "Run: python3 tools/unity_pipeline/destruction_physx_gate.py "
            "(or run_physx_gate_local.ps1 on Windows Hub)"
        )
    for k, v in checks.items():
        if not v and k not in ("lab_suite_artifact", "metrics_artifact", "editmode_xml", "playmode_xml", "unity_license"):
            blockers.append(f"failed check: {k}")

    next_steps = [
        "powershell -ExecutionPolicy Bypass -File tools/unity_pipeline/run_physx_gate_local.ps1",
        "commit docs/unity/destruction_lab_suite_t.json + destruction_test_m_physx*.json",
    ]
    if not license_ok:
        next_steps = [
            "On Windows with Hub Personal signed in: "
            "powershell -ExecutionPolicy Bypass -File tools/unity_pipeline/run_physx_gate_local.ps1",
            "Entitlement path (Store Hub): "
            "%LOCALAPPDATA%\\Packages\\UnityTechnologies.UnityHub_*\\LocalCache\\Local\\Unity\\licenses\\UnityEntitlementLicense.xml",
        ]

    report = {
        "schema": "destruction.physx_readiness.v1",
        "generated_at_utc": datetime.now(timezone.utc).isoformat(),
        "headless_ready": headless_ready,
        "license_ok": license_ok,
        "physx_artifacts_present": physx_artifacts,
        "overall_ready": overall,
        "checks": checks,
        "blockers": blockers,
        "next": next_steps,
    }
    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("WROTE", OUT)
    print("HEADLESS_READY", headless_ready, "LICENSE", license_ok, "OVERALL", overall)
    for b in blockers:
        print("BLOCKER:", b)
    return 0 if headless_ready else 1


if __name__ == "__main__":
    raise SystemExit(main())
