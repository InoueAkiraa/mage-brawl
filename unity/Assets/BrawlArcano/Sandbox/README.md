# Destruction Laboratory

## Licensed Editor (full FBX props)

**Brawl Arcano → Destruction → Create / Refresh Laboratory Scene**

Writes `DestructionLaboratory.unity` with factory FBX props, harness (F/click impact, E element incl. chaos, R reconstruct, T suite A–M), bootstrap/audit.

## Sem cena / sem licença

`DestructionLabAutoPopulate` spawns a minimal Block_* harness at Awake when no `DestructibleBuilding` exists — enough to exercise PhysX/PlayMode once the Editor is licensed.

```bash
python3 tools/asset_factory/batch_destruction_demos.py
python3 tools/asset_factory/goal_audit_report.py
python3 tools/unity_pipeline/destruction_physx_gate.py   # after Personal .ulf
```
