#!/usr/bin/env python3
"""Generate reproducible goal-audit evidence report (JSON + Markdown).

This aggregates objective evidence from:
- headless factory tests
- generated artifacts/manifests/previews
- docs and Unity editor hooks present in repo

It does not claim PlayMode PhysX completion; that remains blocked without Unity
license entitlement on this VM.
"""
from __future__ import annotations

import argparse
import json
import subprocess
import sys
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
GEN = ROOT / "unity/Assets/BrawlArcano/Art/Generated/Buildings"
DOCS = ROOT / "docs/unity"


def run(cmd: list[str]) -> dict:
    cp = subprocess.run(cmd, cwd=str(ROOT), capture_output=True, text=True)
    return {
        "cmd": " ".join(cmd),
        "exit_code": cp.returncode,
        "ok": cp.returncode == 0,
        "stdout_tail": cp.stdout[-1200:],
        "stderr_tail": cp.stderr[-1200:],
    }


def file_exists(path: Path) -> bool:
    return path.exists() and path.is_file()


def gather() -> dict:
    tests = [
        run(["python3", "tools/asset_factory/tests/test_nl_request.py"]),
        run(["python3", "tools/asset_factory/tests/test_bake_hierarchy.py"]),
        run(["python3", "tools/asset_factory/tests/test_acceptance_am.py"]),
        run(["python3", "tools/asset_factory/tests/test_structure_fidelity.py"]),
        run(["python3", "tools/asset_factory/tests/test_structure_coverage.py"]),
        run(["python3", "tools/asset_factory/tests/test_arena_bind_resources.py"]),
        run(["python3", "tools/asset_factory/tests/test_generators.py"]),
        run(["python3", "tools/asset_factory/tests/test_fracture.py"]),
        run(["python3", "tools/asset_factory/tests/test_factory_structural_parity.py"]),
        run(["python3", "tools/asset_factory/tests/test_prefer_factory_registry_sync.py"]),
        run(["python3", "tools/asset_factory/tests/test_export_damage_kits_covers_prefer_factory.py"]),
        run(["python3", "tools/asset_factory/stress_destruction.py"]),
        run(["python3", "tools/asset_factory/structure_coverage_report.py"]),
        run(["python3", "tools/unity_pipeline/compile_references.py"]),
        run(["npx", "--prefix", "server", "tsx", "server/test/destruction-chunks.ts"]),
        run(["npx", "--prefix", "server", "tsx", "server/test/destruction-element.ts"]),
        run(["npx", "--prefix", "server", "tsx", "server/test/icewall-lifecycle.ts"]),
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
        ),
        run(["python3", "tools/unity_pipeline/write_factory_import_meta.py", "--check"]),
        run(["python3", "tools/unity_pipeline/sync_damage_kits_to_resources.py", "--check"]),
        run(["python3", "tools/unity_pipeline/sync_factory_buildings_to_resources.py", "--check"]),
        run(["python3", "tools/asset_factory/tests/test_plan_layout_parity.py"]),
        run(["python3", "tools/asset_factory/tests/test_kit_layout.py"]),
        run(["python3", "tools/asset_factory/tests/test_factory_stem_resources.py"]),
        run(["python3", "tools/asset_factory/kit_layout.py"]),
        run(["python3", "tools/asset_factory/tests/test_blender_phys_collapse.py"]),
        run(["python3", "tools/asset_factory/nl_demo_acceptance.py"]),
        run(["python3", "tools/asset_factory/benchmark_generation.py"]),
        # PlayMode A–M + T surface present (does not run PhysX; licensed Editor still required).
        run(["python3", "tools/unity_pipeline/check_physx_playmode_coverage.py"]),
        # Headless Suite T proxy (proxy:true) — not PhysX; keeps A–M evidence current without license.
        run(["python3", "tools/asset_factory/write_lab_suite_t_proxy.py"]),
        run(["python3", "tools/unity_pipeline/destruction_headless_gate.py"]),
        run(["python3", "tools/unity_pipeline/tests/test_physx_gate_suite.py"]),
    ]
    all_test_ok = all(t["ok"] for t in tests)

    required_generated = [
        "wall_stone_42.fbx",
        "wall_stone_42.manifest.json",
        "wall_stone_42.hier.manifest.json",
        "wizard_tower_99.fbx",
        "wizard_tower_99.manifest.json",
        "wizard_tower_99.hier.manifest.json",
        "house_55.fbx",
        "bridge_21.fbx",
        "curtain_77.fbx",
        "ruins_88.fbx",
    ]
    previews = [
        "wall_stone_42_preview.png",
        "wall_wood_07_preview.png",
        "wizard_tower_99_preview.png",
        "house_55_preview.png",
        "bridge_21_preview.png",
        "curtain_77_preview.png",
        "ruins_88_preview.png",
        "pillar_11_preview.png",
        "gate_33_preview.png",
    ]
    generated = {name: file_exists(GEN / name) for name in required_generated}
    preview_ok = {name: file_exists(GEN / name) for name in previews}

    coverage = {}
    cov_path = ROOT / "docs/unity/destruction_structure_coverage.json"
    if cov_path.is_file():
        try:
            # Full summary (v6 includes true_ashlar_*); fidelity counts nested under "fidelity".
            coverage = json.loads(cov_path.read_text()).get("summary", {}) or {}
        except json.JSONDecodeError:
            coverage = {}

    docs = {
        "acceptance_matrix": file_exists(ROOT / "docs/unity/DESTRUCTION_ACCEPTANCE.md"),
        "architecture": file_exists(ROOT / "docs/unity/DESTRUCTION_ARCHITECTURE.md"),
        "factory_guide": file_exists(ROOT / "docs/DESTRUCTIBLE_ASSET_FACTORY.md"),
        "dependencies": file_exists(ROOT / "docs/DESTRUCTION_DEPENDENCIES.md"),
        "agent_skill": file_exists(ROOT / ".agents/skills/destructible-asset-factory/SKILL.md"),
        "structure_coverage": file_exists(ROOT / "docs/unity/destruction_structure_coverage.json"),
        "localized_visual_demo": file_exists(ROOT / "docs/unity/media/wall_stone_42_destruction_after.png"),
        "localized_visual_report": file_exists(ROOT / "docs/unity/media/wall_stone_42_destruction_demo.json"),
        "collapse_pillar_e": file_exists(ROOT / "docs/unity/media/pillar_11_destruction_e_after.png"),
        "collapse_tower_d": file_exists(ROOT / "docs/unity/media/wizard_tower_99_destruction_d_after.png"),
        "demos_batch": file_exists(ROOT / "docs/unity/media/destruction_demos_batch.json"),
        "runtime_plans": file_exists(ROOT / "docs/unity/destruction_runtime_plans.json"),
        "arena_damage_kits": file_exists(ROOT / "docs/unity/destruction_arena_damage_kits.json"),
        "damage_column_fbx": file_exists(
            ROOT / "unity/Assets/BrawlArcano/Art/Generated/DamageKits/damage_column.fbx"
        ),
        "plan_column_json": file_exists(
            ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Plans/column.json"
        ),
        "rigid_collapse_proxy": file_exists(ROOT / "docs/unity/destruction_rigid_collapse.json"),
        "rigid_collapse_bridge_f": file_exists(ROOT / "docs/unity/destruction_rigid_collapse_bridge_f.json"),
        "blender_bullet_collapse_e": file_exists(ROOT / "docs/unity/destruction_blender_phys_collapse.json")
        or file_exists(ROOT / "docs/unity/destruction_blender_phys_collapse_E.json"),
        # Uppercase _D only — Windows cannot keep _d.json and _D.json side by side.
        "blender_bullet_collapse_d": file_exists(ROOT / "docs/unity/destruction_blender_phys_collapse_D.json"),
        "blender_bullet_collapse_bridge_f": file_exists(
            ROOT / "docs/unity/destruction_blender_phys_collapse_bridge_f.json"
        )
        or file_exists(ROOT / "docs/unity/destruction_blender_phys_collapse_F.json"),
        "blender_bullet_still_e_before": file_exists(
            ROOT / "docs/unity/media/wizard_tower_99_E_before.png"
        ),
        "blender_bullet_still_e_after": file_exists(
            ROOT / "docs/unity/media/wizard_tower_99_E_after.png"
        ),
        "blender_bullet_still_f_before": file_exists(ROOT / "docs/unity/media/bridge_21_F_before.png"),
        "blender_bullet_still_f_after": file_exists(ROOT / "docs/unity/media/bridge_21_F_after.png"),
        "blender_bullet_still_d_before": file_exists(
            ROOT / "docs/unity/media/wizard_tower_99_D_before.png"
        ),
        "blender_bullet_still_d_after": file_exists(
            ROOT / "docs/unity/media/wizard_tower_99_D_after.png"
        ),
        "damage_kits_resources": file_exists(
            ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/DamageKits/damage_column.fbx"
        ),
        "factory_buildings_resources": file_exists(
            ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/Factory/wall_stone_42.fbx"
        ),
        "factory_runtime_spawn": file_exists(
            ROOT / "unity/Assets/BrawlArcano/Destruction/FactoryRuntimeSpawn.cs"
        ),
        "nl_demo": file_exists(ROOT / "docs/unity/destruction_nl_demo.json"),
        "plan_budget_m": file_exists(ROOT / "docs/unity/destruction_test_m_plan_budget.json"),
        "kit_layouts": file_exists(ROOT / "docs/unity/destruction_kit_layouts.json"),
        "kit_layout_wall": file_exists(
            ROOT / "unity/Assets/BrawlArcano/Resources/Destruction/KitLayouts/wall.json"
        ),
        "demo_bridge_f": file_exists(ROOT / "docs/unity/media/bridge_21_destruction_f_after.png")
        or file_exists(ROOT / "docs/unity/media/bridge_21_F_after.png"),
        "demo_wood_g": file_exists(ROOT / "docs/unity/media/wall_wood_07_destruction_g_after.png"),
        "demo_glass_g": file_exists(ROOT / "docs/unity/media/glass_03_destruction_g_after.png"),
        "demo_house_h": file_exists(ROOT / "docs/unity/media/house_55_destruction_h_after.png"),
        "spell_router": file_exists(
            ROOT / "unity/Assets/BrawlArcano/Destruction/DestructionSpellRouter.cs"
        ),
        "lab_suite_t_writer": file_exists(
            ROOT / "unity/Assets/BrawlArcano/Destruction/DestructionLaboratory.cs"
        ),
        "physx_gate": file_exists(ROOT / "tools/unity_pipeline/destruction_physx_gate.py"),
    }
    # Count factory FBX metas (import readiness)
    fbx_metas = list(GEN.glob("*.fbx.meta"))
    fbx_files = list(GEN.glob("*.fbx"))
    import_meta = {
        "fbx_count": len(fbx_files),
        "fbx_meta_count": len(fbx_metas),
        "all_fbx_have_meta": len(fbx_files) > 0 and len(fbx_metas) >= len(fbx_files),
    }

    editor_hooks = {
        "building_studio": file_exists(
            ROOT / "unity/Assets/BrawlArcano/Editor/Destruction/BuildingStudioWindow.cs"
        ),
        "coverage_report_builder": file_exists(
            ROOT
            / "unity/Assets/BrawlArcano/Editor/Destruction/DestructionCoverageReportBuilder.cs"
        ),
        "structure_audit": file_exists(
            ROOT / "unity/Assets/BrawlArcano/Destruction/StructureDestructionAudit.cs"
        ),
        "laboratory_scene": file_exists(
            ROOT / "unity/Assets/BrawlArcano/Sandbox/DestructionLaboratory.unity"
        ),
        "laboratory_scene_writer": file_exists(
            ROOT / "tools/unity_pipeline/write_destruction_lab_scene.py"
        ),
    }

    readiness_script = ROOT / "tools/unity_pipeline/destruction_physx_readiness.py"
    if readiness_script.is_file():
        try:
            subprocess.run(
                [sys.executable, str(readiness_script)],
                cwd=str(ROOT),
                capture_output=True,
                text=True,
                check=False,
            )
        except OSError:
            pass

    physx_report = ROOT / "docs/unity/destruction_test_m_physx.json"
    physx_metrics = ROOT / "docs/unity/destruction_test_m_physx_metrics.json"
    physx_payload = {}
    if physx_report.is_file():
        try:
            physx_payload = json.loads(physx_report.read_text(encoding="utf-8"))
        except json.JSONDecodeError:
            physx_payload = {}
    readiness_path = ROOT / "docs/unity/destruction_physx_readiness.json"
    readiness_payload = {}
    if readiness_path.is_file():
        try:
            readiness_payload = json.loads(readiness_path.read_text(encoding="utf-8"))
        except json.JSONDecodeError:
            readiness_payload = {}
    physx = {
        "playmode_required": True,
        "completed_on_this_vm": bool(physx_payload.get("overall_ok")),
        "report": str(physx_report.relative_to(ROOT)) if physx_report.is_file() else None,
        "metrics": str(physx_metrics.relative_to(ROOT)),
        "metrics_present": physx_metrics.is_file(),
        "lab_suite_t": "docs/unity/destruction_lab_suite_t.json",
        "readiness": str(readiness_path.relative_to(ROOT)),
        "headless_ready": bool(readiness_payload.get("headless_ready")),
        "license": physx_payload.get("license", "unknown"),
        "blocker": physx_payload.get("blocker")
        or "Unity Editor license entitlement unavailable",
        "note": "Headless graph/sim/Blender demos are not PhysX collapse proof. "
        "Personal: Hub → UnityEntitlementLicense.xml (MS Store Hub under "
        "%LOCALAPPDATA%\\Packages\\UnityTechnologies.UnityHub_*\\LocalCache\\Local\\Unity\\licenses\\) "
        "+ UNITY_EMAIL+UNITY_PASSWORD activate, or run_physx_gate_local.ps1. .ulf is legacy. "
        "Gate needs EditMode+PlayMode + suite T failed:0 + metrics destruction.test_m.physx.v1.",
    }

    return {
        "generated_at_utc": datetime.now(timezone.utc).isoformat(),
        "tests": tests,
        "tests_ok": all_test_ok,
        "generated_assets": generated,
        "generated_assets_ok": all(generated.values()),
        "previews": preview_ok,
        "previews_ok": all(preview_ok.values()),
        "docs": docs,
        "docs_ok": all(docs.values()),
        "editor_hooks": editor_hooks,
        "editor_hooks_ok": all(editor_hooks.values()),
        "import_meta": import_meta,
        "fidelity_summary": coverage,
        "physx_status": physx,
        "overall_headless_ok": (
            all_test_ok
            and all(generated.values())
            and all(preview_ok.values())
            and all(docs.values())
            and all(editor_hooks.values())
            and import_meta["all_fbx_have_meta"]
        ),
    }


def to_markdown(report: dict) -> str:
    lines = []
    lines.append("# Destruction Goal Audit (Headless Evidence)")
    lines.append("")
    lines.append(f"- Generated at (UTC): `{report['generated_at_utc']}`")
    lines.append(f"- Overall headless OK: **{report['overall_headless_ok']}**")
    lines.append("")
    lines.append("## Tests")
    for t in report["tests"]:
        lines.append(f"- `{'✅' if t['ok'] else '❌'}` `{t['cmd']}` (exit={t['exit_code']})")
    lines.append("")
    lines.append("## Generated assets")
    for k, v in report["generated_assets"].items():
        lines.append(f"- `{'✅' if v else '❌'}` `{k}`")
    lines.append("")
    lines.append("## Previews")
    for k, v in report["previews"].items():
        lines.append(f"- `{'✅' if v else '❌'}` `{k}`")
    lines.append("")
    lines.append("## Documentation / Editor hooks")
    for group in ("docs", "editor_hooks"):
        for k, v in report[group].items():
            lines.append(f"- `{'✅' if v else '❌'}` `{group}.{k}`")
    lines.append("")
    lines.append("## Import metas (factory Buildings)")
    im = report.get("import_meta") or {}
    lines.append(
        f"- FBX metas: **{im.get('fbx_meta_count', 0)}/{im.get('fbx_count', 0)}** "
        f"(`{'✅' if im.get('all_fbx_have_meta') else '❌'}`)"
    )
    lines.append("")
    lines.append("## Fidelity (eligible arena structures)")
    fid = report.get("fidelity_summary") or {}
    # coverage summary may nest fidelity counts under "fidelity"
    counts = fid.get("fidelity") if isinstance(fid.get("fidelity"), dict) else fid
    for k in (
        "authored_damage_blocks",
        "factory_kit_layout_runtime",
        "factory_plan_runtime",
        "factory_prefab_available",
        "runtime_mesh_chunker_fallback",
    ):
        if isinstance(counts, dict) and k in counts:
            lines.append(f"- `{k}`: **{counts[k]}**")
    if "true_ashlar_eligible_ratio" in fid:
        lines.append(
            f"- `true_ashlar_eligible_ratio`: **{fid['true_ashlar_eligible_ratio']}** "
            f"({fid.get('true_ashlar_eligible_count', '?')}/{fid.get('eligible', '?')})"
        )
    if "authored_ashlar_ratio" in fid:
        lines.append(f"- `authored_ashlar_ratio`: **{fid['authored_ashlar_ratio']}**")
    lines.append("")
    lines.append("## PhysX status")
    px = report["physx_status"]
    lines.append(f"- Completed on this VM: **{px['completed_on_this_vm']}**")
    lines.append(f"- License: `{px.get('license', 'unknown')}`")
    if px.get("report"):
        lines.append(f"- Report: `{px['report']}`")
    lines.append(f"- Blocker: {px['blocker']}")
    lines.append(f"- Note: {px.get('note', '')}")
    lines.append("")
    return "\n".join(lines) + "\n"


def main() -> int:
    p = argparse.ArgumentParser()
    p.add_argument("--json-out", type=Path, default=DOCS / "destruction_goal_audit.json")
    p.add_argument("--md-out", type=Path, default=DOCS / "destruction_goal_audit.md")
    args = p.parse_args()

    report = gather()
    args.json_out.parent.mkdir(parents=True, exist_ok=True)
    args.md_out.parent.mkdir(parents=True, exist_ok=True)
    args.json_out.write_text(json.dumps(report, indent=2) + "\n")
    args.md_out.write_text(to_markdown(report))
    print(json.dumps({"ok": True, "json": str(args.json_out), "md": str(args.md_out), "overall_headless_ok": report["overall_headless_ok"]}, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

