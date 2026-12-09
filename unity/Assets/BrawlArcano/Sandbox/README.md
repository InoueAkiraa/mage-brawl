# Destruction Laboratory

`DestructionLaboratory.unity` is versioned in this folder (AutoPopulate harness). Regenerate offline:

```bash
python3 tools/unity_pipeline/write_destruction_lab_scene.py
```

## Licensed Editor (full FBX props)

**Brawl Arcano → Destruction → Create / Refresh Laboratory Scene**

Replaces the scene with factory FBX props, harness (F/click impact, E element incl. chaos, R reconstruct, T suite A–M), bootstrap/audit.

## PlayMode / PhysX

`DestructionLabAutoPopulate` spawns a minimal Block_* harness at Awake when no `DestructibleBuilding` exists (incl. `LabTipTower` kit_footprint for suite D tip, plus LabTree / LabCrystal / LabStatue for suite G). After Personal `.ulf`:

```bash
python3 tools/asset_factory/batch_destruction_demos.py
python3 tools/asset_factory/goal_audit_report.py
python3 tools/unity_pipeline/destruction_physx_gate.py
```
