#!/usr/bin/env python3
"""Write headless destruction_lab_suite_t.json (proxy:true) from A–M sims + rigid collapse.

Does NOT satisfy destruction_physx_gate.py (requires physx:true from PlayMode Lab).
Keeps CI/docs aware of headless acceptance status while UNITY_LICENSE is missing.
"""
from __future__ import annotations

import argparse
import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "docs/unity/destruction_lab_suite_t.json"
DOCS = ROOT / "docs/unity"


def run_json(cmd: list[str]) -> dict | None:
    try:
        out = subprocess.check_output(cmd, cwd=ROOT, text=True, stderr=subprocess.STDOUT)
    except subprocess.CalledProcessError as e:
        print("CMD_FAIL", cmd, e.output[-500:] if e.output else e, flush=True)
        return None
    # Last JSON object in stdout
    text = out.strip()
    try:
        return json.loads(text)
    except json.JSONDecodeError:
        # simulate_destruction prints JSON as whole stdout usually
        start = text.rfind("{")
        if start < 0:
            return None
        try:
            return json.loads(text[start:])
        except json.JSONDecodeError:
            return None


def check_line(letter: str, ok: bool, detail: str) -> str:
    return f"{letter}:{'PASS' if ok else 'FAIL'} {detail}"


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--out", type=Path, default=OUT)
    args = ap.parse_args()

    lines: list[str] = []
    # A–H via simulate_destruction (factory plans)
    sim = ROOT / "tools/asset_factory/simulate_destruction.py"
    for letter, typ, seed in (
        ("A", "stone_wall", 42),
        ("B", "stone_wall", 42),
        ("C", "pillar", 11),
        ("G", "stone_wall", 1),
        ("H", "medieval_house", 55),
    ):
        data = run_json(
            [sys.executable, str(sim), "--type", typ, "--seed", str(seed), "--scenario", letter]
        )
        ok = bool(data and (data.get("results") or {}).get(letter, {}).get("ok"))
        detail = "sim" if ok else "sim_missing"
        if data and letter in (data.get("results") or {}):
            detail = json.dumps(data["results"][letter], sort_keys=True)[:120]
        lines.append(check_line(letter, ok, detail))

    # D/E/F rigid collapse proxies (tower + bridge cantilever)
    rigid_tower = DOCS / "destruction_rigid_collapse.json"
    rigid_bridge = DOCS / "destruction_rigid_collapse_bridge_f.json"
    tower = json.loads(rigid_tower.read_text()) if rigid_tower.is_file() else None
    bridge = json.loads(rigid_bridge.read_text()) if rigid_bridge.is_file() else None
    for letter in ("D", "E"):
        res = (tower or {}).get("results", {}).get(letter) if tower else None
        ok = bool(res and res.get("ok"))
        tip = None
        if res:
            clusters = res.get("clusters") or []
            tip = clusters[0].get("tip_deg") if clusters else res.get("tip_deg")
        lines.append(check_line(letter, ok, f"rigid tip_deg={tip}"))
    f_res = None
    if bridge:
        f_res = (bridge.get("results") or {}).get("F") or bridge
    elif tower:
        f_res = (tower.get("results") or {}).get("F")
    f_ok = bool(f_res and (f_res.get("ok") or f_res.get("mode") == "cantilever_tip"))
    f_tip = None
    if f_res:
        clusters = f_res.get("clusters") or []
        f_tip = clusters[0].get("tip_deg") if clusters else f_res.get("tip_deg")
    lines.append(check_line("F", f_ok, f"bridge_rigid tip_deg={f_tip}"))

    # I/J/K/L/M headless proxies from existing docs / code contracts
    lines.append(check_line("I", (DOCS / "destruction_kit_layouts.json").is_file(), "kit_layouts"))
    lines.append(
        check_line(
            "J",
            (ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Factory/wall_stone_42.hier.manifest.json").is_file()
            or (ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Factory/wall_stone_42.manifest.json").is_file(),
            "factory_manifest",
        )
    )
    lines.append(
        check_line(
            "K",
            (ROOT / "unity/Assets/BrawlArcano/Destruction/OpenFractureBackend.cs").is_file(),
            "openfracture_consume_source",
        )
    )
    cov = DOCS / "destruction_structure_coverage.json"
    cov_ok = False
    if cov.is_file():
        c = json.loads(cov.read_text())
        ratio = (c.get("summary") or {}).get("true_ashlar_eligible_ratio")
        if ratio is None:
            # v6 nested
            ratio = c.get("true_ashlar_eligible_ratio") or (c.get("totals") or {}).get("true_ashlar_eligible_ratio")
        # fallback: no chunker fallback
        fid = c.get("fidelity") or (c.get("summary") or {}).get("fidelity") or {}
        cov_ok = (fid.get("runtime_mesh_chunker_fallback") or 0) == 0
    lines.append(check_line("L", cov_ok, "coverage_no_chunker_fallback"))
    lines.append(
        check_line(
            "M",
            (DOCS / "destruction_test_m_plan_budget.json").is_file()
            or (DOCS / "destruction_stress_headless.json").is_file(),
            "headless_budget_or_stress",
        )
    )

    passed = sum(1 for ln in lines if ":PASS" in ln)
    failed = sum(1 for ln in lines if ":FAIL" in ln)
    payload = {
        "schema": "destruction.lab_suite_t.v1",
        "method": "write_lab_suite_t_proxy.py",
        "proxy": True,
        "physx": False,
        "passed": passed,
        "failed": failed,
        "lines": lines,
        "report": " | ".join(lines),
        "note": "Headless proxy only. PhysX gate still requires DestructionLaboratory PlayMode suite (proxy:false, physx:true) after UNITY_LICENSE.",
    }
    args.out.parent.mkdir(parents=True, exist_ok=True)
    args.out.write_text(json.dumps(payload, indent=2) + "\n", encoding="utf-8")
    print("WROTE", args.out, "passed", passed, "failed", failed)
    return 0 if failed == 0 else 1


if __name__ == "__main__":
    raise SystemExit(main())
