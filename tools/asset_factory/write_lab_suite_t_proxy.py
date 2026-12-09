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

    # D/E/F: prefer Blender Bullet evidence; rigid kinematic tip is fallback only.
    bullet = {
        "D": DOCS / "destruction_blender_phys_collapse_D.json",
        "E": DOCS / "destruction_blender_phys_collapse_E.json",
        "F": DOCS / "destruction_blender_phys_collapse_F.json",
    }
    rigid_tower = DOCS / "destruction_rigid_collapse.json"
    rigid_bridge = DOCS / "destruction_rigid_collapse_bridge_f.json"
    tower = json.loads(rigid_tower.read_text()) if rigid_tower.is_file() else None
    bridge = json.loads(rigid_bridge.read_text()) if rigid_bridge.is_file() else None

    def load_bullet(letter: str) -> dict | None:
        path = bullet[letter]
        if not path.is_file() and letter == "D":
            path = DOCS / "destruction_blender_phys_collapse_d.json"
        if not path.is_file() and letter == "F":
            path = DOCS / "destruction_blender_phys_collapse_bridge_f.json"
        if not path.is_file() and letter == "E":
            path = DOCS / "destruction_blender_phys_collapse.json"
        if not path.is_file():
            return None
        try:
            return json.loads(path.read_text())
        except json.JSONDecodeError:
            return None

    for letter, min_fallen, min_drop, min_tip in (
        ("D", 2, 0.3, 8.0),
        ("E", 10, 0.5, 0.0),
        ("F", 4, 0.5, 0.0),
    ):
        b = load_bullet(letter)
        if b and b.get("ok"):
            fallen = int(b.get("fallen") or 0)
            drop = float(b.get("com_drop_m") or 0)
            tip = float(b.get("tip_deg_approx") or 0)
            ok = fallen >= min_fallen and drop >= min_drop and tip >= min_tip
            lines.append(
                check_line(
                    letter,
                    ok,
                    f"blender_bullet fallen={fallen} com_drop_m={drop:.3f} tip_deg={tip:.2f}",
                )
            )
            continue
        # Fallback: rigid kinematic proxy (weaker evidence).
        if letter in ("D", "E"):
            res = (tower or {}).get("results", {}).get(letter) if tower else None
            ok = bool(res and res.get("ok"))
            tip = None
            if res:
                clusters = res.get("clusters") or []
                tip = clusters[0].get("tip_deg") if clusters else res.get("tip_deg")
            lines.append(check_line(letter, ok, f"rigid_fallback tip_deg={tip}"))
        else:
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
            lines.append(check_line("F", f_ok, f"bridge_rigid_fallback tip_deg={f_tip}"))

    # I/J/K/L/M — behavioral headless proxies (still not PhysX)
    kit_layouts = DOCS / "destruction_kit_layouts.json"
    i_ok = False
    i_detail = "kit_layouts_missing"
    if kit_layouts.is_file():
        try:
            kl = json.loads(kit_layouts.read_text())
            layouts = kl.get("layouts") or []
            kinds = {row.get("kind") for row in layouts if isinstance(row, dict)}
            need = {"wall", "column", "tower", "arcade", "tree"}
            i_ok = need.issubset(kinds) and len(layouts) >= 20
            i_detail = f"kinds={len(kinds)} layouts={len(layouts)}"
        except json.JSONDecodeError:
            i_detail = "kit_layouts_bad_json"
    lines.append(check_line("I", i_ok, i_detail))

    factory_dir = ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Factory"
    wall_man = factory_dir / "wall_stone_42.hier.manifest.json"
    if not wall_man.is_file():
        wall_man = factory_dir / "wall_stone_42.manifest.json"
    j_ok = False
    j_detail = "factory_manifest_missing"
    if wall_man.is_file():
        try:
            man = json.loads(wall_man.read_text())
            h = man.get("input_hash") or (man.get("params") or {}).get("input_hash")
            fbx_n = len(list(factory_dir.glob("*.fbx")))
            j_ok = bool(h) and fbx_n >= 17
            j_detail = f"hash={h} factory_fbx={fbx_n}"
        except json.JSONDecodeError:
            j_detail = "factory_manifest_bad_json"
    lines.append(check_line("J", j_ok, j_detail))

    of_cs = ROOT / "unity/Assets/BrawlArcano/Destruction/OpenFractureBackend.cs"
    cluster_cs = ROOT / "unity/Assets/BrawlArcano/Destruction/ClusterSecondaryFracture.cs"
    building_cs = ROOT / "unity/Assets/BrawlArcano/Destruction/DestructibleBuilding.cs"
    k_ok = of_cs.is_file() and cluster_cs.is_file()
    k_detail = "openfracture_or_cluster_missing"
    if k_ok:
        btxt = building_cs.read_text(encoding="utf-8", errors="replace") if building_cs.is_file() else ""
        # Acceptance K: secondary split must not invent mass (halves / proportional).
        mass_ok = ("mass" in btxt.lower()) and (
            "Halves" in btxt or "proportional" in btxt.lower() or "ClusterSecondaryFracture" in btxt
        )
        k_ok = mass_ok
        k_detail = "openfracture+cluster_mass_split" if mass_ok else "mass_split_contract_missing"
        frac_test = ROOT / "tools/asset_factory/tests/test_fracture.py"
        if frac_test.is_file():
            try:
                # File is not a package (no __init__.py); run as script.
                subprocess.check_call(
                    [sys.executable, str(frac_test)],
                    cwd=ROOT,
                    stdout=subprocess.DEVNULL,
                    stderr=subprocess.DEVNULL,
                )
                k_detail += "+test_fracture"
            except subprocess.CalledProcessError:
                k_ok = False
                k_detail = "test_fracture_failed"
    lines.append(check_line("K", k_ok, k_detail))

    cov = DOCS / "destruction_structure_coverage.json"
    cov_ok = False
    l_detail = "coverage_missing"
    if cov.is_file():
        c = json.loads(cov.read_text())
        summary = c.get("summary") or {}
        fid = summary.get("fidelity") or c.get("fidelity") or {}
        ratio = summary.get("true_ashlar_eligible_ratio")
        if ratio is None:
            ratio = c.get("true_ashlar_eligible_ratio")
        fallback = fid.get("runtime_mesh_chunker_fallback") or 0
        cov_ok = fallback == 0 and (ratio is None or float(ratio) >= 0.999)
        l_detail = f"true_ashlar={ratio} chunker_fallback={fallback}"
    lines.append(check_line("L", cov_ok, l_detail))

    m_ok = False
    m_detail = "budget_or_stress_missing"
    budget = DOCS / "destruction_test_m_plan_budget.json"
    stress = DOCS / "destruction_stress_headless.json"
    if budget.is_file():
        b = json.loads(budget.read_text())
        avg = b.get("avg_plan_ms")
        jobs = b.get("jobs") or 0
        m_ok = bool(b.get("ok")) and jobs >= 10 and (avg is None or float(avg) < 250)
        m_detail = f"budget avg_plan_ms={avg} jobs={jobs}"
    if stress.is_file():
        s = json.loads(stress.read_text())
        buildings = s.get("buildings") or 0
        stress_ok = bool(s.get("ok")) and buildings >= 10
        if not m_ok:
            m_ok = stress_ok
            m_detail = f"stress buildings={buildings}"
        elif stress_ok:
            m_detail += f"; stress buildings={buildings}"
    # Suite F authoritative splash present in server (net path).
    splash_src = ROOT / "server/src/destructionChunks.ts"
    if splash_src.is_file() and "planMasonryCascadeSplash" in splash_src.read_text(encoding="utf-8", errors="replace"):
        m_detail += "; f_splash=ok"
    lines.append(check_line("M", m_ok, m_detail))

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
