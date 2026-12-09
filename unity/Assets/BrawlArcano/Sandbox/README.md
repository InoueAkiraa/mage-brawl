# Destruction Laboratory

`DestructionLaboratory.unity` is versioned in this folder (AutoPopulate harness). Regenerate offline:

```bash
python3 tools/unity_pipeline/write_destruction_lab_scene.py
```

## Licensed Editor (full FBX props)

**Brawl Arcano → Destruction → Create / Refresh Laboratory Scene**

Replaces the scene with factory FBX props + DamageKit heroes (`Tree`, `BigTree`, `Crystal`, `Statue`, `Obelisk`), harness (F/click impact, E element incl. chaos, R reconstruct, T suite A–M), bootstrap/audit.

## PlayMode / PhysX

`DestructionLabAutoPopulate` spawns a minimal Block_* harness at Awake when no `DestructibleBuilding` exists (incl. `LabTipTower` kit_footprint for suite D tip, plus LabTree / LabCrystal / LabStatue for suite G). 

Modern Hub Personal uses **`UnityEntitlementLicense.xml`** (Microsoft Store Hub path under `%LOCALAPPDATA%\Packages\UnityTechnologies.UnityHub_*\...`), not legacy `.ulf`.

On a machine with Hub Personal already active:

```bash
# Windows
powershell -ExecutionPolicy Bypass -File tools/unity_pipeline/run_physx_gate_local.ps1

# Linux / macOS
bash tools/unity_pipeline/run_physx_gate_local.sh
```

Or from Building Studio: **PhysX gate**. Or secrets `UNITY_EMAIL`+`UNITY_PASSWORD` then:

```bash
python3 tools/unity_pipeline/unity_personal_license.py activate
python3 tools/asset_factory/batch_destruction_demos.py
python3 tools/asset_factory/goal_audit_report.py
python3 tools/unity_pipeline/destruction_physx_gate.py
```

Gate must write `docs/unity/destruction_lab_suite_t.json` with `physx: true`, `proxy: false`, `failed: 0`, plus `destruction_test_m_physx_metrics.json`.
