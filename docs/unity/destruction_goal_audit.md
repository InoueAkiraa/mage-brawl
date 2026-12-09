# Destruction Goal Audit (Headless Evidence)

- Generated at (UTC): `2026-12-09T04:41:52.691574+00:00`
- Overall headless OK: **True**

## Tests
- `✅` `python3 tools/asset_factory/tests/test_nl_request.py` (exit=0)
- `✅` `python3 tools/asset_factory/tests/test_bake_hierarchy.py` (exit=0)
- `✅` `python3 tools/asset_factory/tests/test_acceptance_am.py` (exit=0)
- `✅` `python3 tools/asset_factory/tests/test_structure_fidelity.py` (exit=0)
- `✅` `python3 tools/asset_factory/tests/test_structure_coverage.py` (exit=0)
- `✅` `python3 tools/asset_factory/tests/test_generators.py` (exit=0)
- `✅` `python3 tools/asset_factory/tests/test_fracture.py` (exit=0)
- `✅` `python3 tools/asset_factory/tests/test_factory_structural_parity.py` (exit=0)
- `✅` `python3 tools/asset_factory/tests/test_prefer_factory_registry_sync.py` (exit=0)
- `✅` `python3 tools/asset_factory/tests/test_export_damage_kits_covers_prefer_factory.py` (exit=0)
- `✅` `python3 tools/asset_factory/stress_destruction.py` (exit=0)
- `✅` `python3 tools/asset_factory/structure_coverage_report.py` (exit=0)
- `✅` `python3 tools/unity_pipeline/compile_references.py` (exit=0)
- `✅` `npx --prefix server tsx server/test/destruction-chunks.ts` (exit=0)
- `✅` `npx --prefix server tsx server/test/destruction-element.ts` (exit=0)
- `✅` `npx --prefix server tsx server/test/icewall-lifecycle.ts` (exit=0)
- `✅` `python3 tools/asset_factory/simulate_rigid_collapse.py --type wizard_tower --seed 99 --scenario both --out docs/unity/destruction_rigid_collapse.json` (exit=0)
- `✅` `python3 tools/unity_pipeline/write_factory_import_meta.py --check` (exit=0)
- `✅` `python3 tools/unity_pipeline/sync_damage_kits_to_resources.py --check` (exit=0)
- `✅` `python3 tools/unity_pipeline/sync_factory_buildings_to_resources.py --check` (exit=0)
- `✅` `python3 tools/asset_factory/tests/test_plan_layout_parity.py` (exit=0)
- `✅` `python3 tools/asset_factory/tests/test_kit_layout.py` (exit=0)
- `✅` `python3 tools/asset_factory/tests/test_factory_stem_resources.py` (exit=0)
- `✅` `python3 tools/asset_factory/kit_layout.py` (exit=0)
- `✅` `python3 tools/asset_factory/tests/test_blender_phys_collapse.py` (exit=0)
- `✅` `python3 tools/asset_factory/nl_demo_acceptance.py` (exit=0)
- `✅` `python3 tools/asset_factory/benchmark_generation.py` (exit=0)
- `✅` `python3 tools/unity_pipeline/check_physx_playmode_coverage.py` (exit=0)
- `✅` `python3 tools/asset_factory/write_lab_suite_t_proxy.py` (exit=0)
- `✅` `python3 tools/unity_pipeline/destruction_headless_gate.py` (exit=0)
- `✅` `python3 tools/unity_pipeline/tests/test_physx_gate_suite.py` (exit=0)

## Generated assets
- `✅` `wall_stone_42.fbx`
- `✅` `wall_stone_42.manifest.json`
- `✅` `wall_stone_42.hier.manifest.json`
- `✅` `wizard_tower_99.fbx`
- `✅` `wizard_tower_99.manifest.json`
- `✅` `wizard_tower_99.hier.manifest.json`
- `✅` `house_55.fbx`
- `✅` `bridge_21.fbx`
- `✅` `curtain_77.fbx`
- `✅` `ruins_88.fbx`

## Previews
- `✅` `wall_stone_42_preview.png`
- `✅` `wall_wood_07_preview.png`
- `✅` `wizard_tower_99_preview.png`
- `✅` `house_55_preview.png`
- `✅` `bridge_21_preview.png`
- `✅` `curtain_77_preview.png`
- `✅` `ruins_88_preview.png`
- `✅` `pillar_11_preview.png`
- `✅` `gate_33_preview.png`

## Documentation / Editor hooks
- `✅` `docs.acceptance_matrix`
- `✅` `docs.architecture`
- `✅` `docs.factory_guide`
- `✅` `docs.dependencies`
- `✅` `docs.agent_skill`
- `✅` `docs.structure_coverage`
- `✅` `docs.localized_visual_demo`
- `✅` `docs.localized_visual_report`
- `✅` `docs.collapse_pillar_e`
- `✅` `docs.collapse_tower_d`
- `✅` `docs.demos_batch`
- `✅` `docs.runtime_plans`
- `✅` `docs.arena_damage_kits`
- `✅` `docs.damage_column_fbx`
- `✅` `docs.plan_column_json`
- `✅` `docs.rigid_collapse_proxy`
- `✅` `docs.rigid_collapse_bridge_f`
- `✅` `docs.blender_bullet_collapse_e`
- `✅` `docs.blender_bullet_collapse_d`
- `✅` `docs.blender_bullet_collapse_bridge_f`
- `✅` `docs.blender_bullet_still_e_before`
- `✅` `docs.blender_bullet_still_e_after`
- `✅` `docs.blender_bullet_still_f_before`
- `✅` `docs.blender_bullet_still_f_after`
- `✅` `docs.blender_bullet_still_d_before`
- `✅` `docs.blender_bullet_still_d_after`
- `✅` `docs.damage_kits_resources`
- `✅` `docs.factory_buildings_resources`
- `✅` `docs.factory_runtime_spawn`
- `✅` `docs.nl_demo`
- `✅` `docs.plan_budget_m`
- `✅` `docs.kit_layouts`
- `✅` `docs.kit_layout_wall`
- `✅` `docs.demo_bridge_f`
- `✅` `docs.demo_wood_g`
- `✅` `docs.demo_glass_g`
- `✅` `docs.demo_house_h`
- `✅` `docs.spell_router`
- `✅` `docs.lab_suite_t_writer`
- `✅` `docs.physx_gate`
- `✅` `editor_hooks.building_studio`
- `✅` `editor_hooks.coverage_report_builder`
- `✅` `editor_hooks.structure_audit`
- `✅` `editor_hooks.laboratory_scene`
- `✅` `editor_hooks.laboratory_scene_writer`

## Import metas (factory Buildings)
- FBX metas: **29/29** (`✅`)

## Fidelity (eligible arena structures)
- `authored_damage_blocks`: **199**
- `factory_kit_layout_runtime`: **0**
- `factory_plan_runtime`: **0**
- `factory_prefab_available`: **0**
- `runtime_mesh_chunker_fallback`: **0**
- `true_ashlar_eligible_ratio`: **1.0** (398/398)
- `authored_ashlar_ratio`: **0.5**

## PhysX status
- Completed on this VM: **False**
- License: `missing`
- Report: `docs/unity/destruction_test_m_physx.json`
- Blocker: Unity Editor license entitlement unavailable
- Note: Headless graph/sim/Blender demos are not PhysX collapse proof. Personal: Hub → UnityEntitlementLicense.xml (MS Store Hub under %LOCALAPPDATA%\Packages\UnityTechnologies.UnityHub_*\LocalCache\Local\Unity\licenses\) + UNITY_EMAIL+UNITY_PASSWORD activate, or run_physx_gate_local.ps1. .ulf is legacy. Gate needs EditMode+PlayMode + suite T failed:0 + metrics destruction.test_m.physx.v1.

