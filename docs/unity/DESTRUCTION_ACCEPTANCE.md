# Destruction acceptance matrix (A–M)

Evidence sources: headless Python (`simulate_destruction`, factory tests), EditMode graph tests, PlayMode lab (requires Unity license), Blender previews.

| ID | Requirement | Headless evidence | Unity evidence |
|---|---|---|---|
| **A** | Localized hole at impact | `simulate_destruction … --scenario A` → `localized`+`hole_probe`; EditMode no artificial maxBreak | PlayMode `TestA_*`; Lab fire at WallStone |
| **B** | Successive hits accumulate | `test_b_successive_hits` + sim `--scenario B`; EditMode `TestB_*` | Lab suite B / PlayMode `TestB_*` (PhysX) |
| **C** | Support removal drops upper | sim C (wall/pillar/tower/bridge/house); server `predictBrokenChunks` cascade | PlayMode `TestC_*` |
| **D** | Asymmetric base → tombamento | sim D + rigid + Bullet D bonds/tip; EditMode `TestD_*` graph | PlayMode `TestD_*` (PhysX tip motion) |
| **E** | Full foundation loss → collapse | sim E + Blender Bullet `simulate_blender_phys_collapse.py --scenario E` | Lab |
| **F** | Chain / secondary | sim F + rigid/Bullet bridge F + `bridge_21` demo F still; server `planMasonryCascadeSplash` (≥8 chunks → neighbor `debris_cascade`); `DebrisImpactRelay` local; `MasonryCascadeSplash` formula parity (EditMode) | Lab/PlayMode tower→house (`LabTipTower` beside `LabHouse` + relay + splash fallback); PhysX collision when licensed |
| **G** | Materials differ | factory acceptance + wood/glass G stills (`wall_wood_07`/`glass_03`) | Lab WallWood vs Glass (PhysX) |
| **H** | Playable opening | house door clear ≥1.1×2.05; EditMode `HouseDoorCavity*`; H stills | Lab walkthrough / PlayMode `TestH_*` (PhysX) |
| **I** | Seeds / visual identity | generators + citadel_profile + previews; EditMode `TestI_*` | Studio batch (PhysX import) |
| **J** | Repro same seed | `input_hash` stable; acceptance J | — |
| **K** | Secondary split no mass dupe | EditMode `TestK_*`; `ClusterSecondaryFracture` proportional mass | PlayMode cluster hit |
| **L** | Intact stable | EditMode `TestL_*` + sim no spontaneous | PlayMode `TestL_*` / Lab idle (PhysX) |
| **M** | Performance | `benchmark_generation.py` + `stress_destruction.py` → JSON | `DestructionMetrics` → `destruction_test_m_physx_metrics.json`; gate summary → `destruction_test_m_physx.json` |

## Commands

```bash
python3 tools/asset_factory/tests/test_acceptance_am.py
python3 tools/asset_factory/tests/test_fracture.py
python3 tools/asset_factory/tests/test_bake_hierarchy.py
python3 tools/asset_factory/stress_destruction.py
python3 tools/asset_factory/simulate_destruction.py --type stone_wall --seed 42 --scenario all
python3 tools/asset_factory/simulate_destruction.py --type wizard_tower --seed 99 --scenario D
python3 tools/asset_factory/simulate_destruction.py --type bridge --seed 21 --scenario F
python3 tools/asset_factory/benchmark_generation.py
blender --background --factory-startup --python tools/asset_factory/render_preview.py -- \
  --fbx unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42.fbx \
  --out unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42_preview.png
```

Editor bind audit (sem PlayMode): `Brawl Arcano/Destruction/Generate Structure Bind Audit (Editor)`  
→ `docs/unity/destruction_structure_bind_audit.json` (`total/eligible/bound/failed` por prefab).  
Fidelidade headless (schema v6): `Run Coverage Report (headless)` / `structure_coverage_report.py` → `docs/unity/destruction_structure_coverage.json` (não sobrescrever com o audit Editor).

**Escopo “todas as construções”:** toda estrutura de cover nas arenas (incl. `bigtree` perimetral e `obelisk` de traps) tem ashlar localizado e HP finito — nenhuma fica `fixed`/indestrutível por padrão.

Auditoria consolidada (headless):
```bash
python3 tools/asset_factory/structure_coverage_report.py
python3 tools/asset_factory/batch_destruction_demos.py   # A/C/D/E Blender before/after pack
python3 tools/unity_pipeline/sync_damage_kits_to_resources.py --check
python3 tools/unity_pipeline/sync_factory_buildings_to_resources.py --check
python3 tools/asset_factory/kit_layout.py
blender --background --factory-startup --python tools/asset_factory/simulate_blender_phys_collapse.py -- \
  --type wizard_tower --seed 99 --scenario E --out docs/unity/destruction_blender_phys_collapse.json
python3 tools/asset_factory/goal_audit_report.py
```
Gera:
- `docs/unity/destruction_structure_coverage.json` (todas as estruturas elegíveis por arena)
- `docs/unity/media/*_destruction_*_{before,after}.png` (buraco A + colapso C/D/E)
- `docs/unity/media/destruction_demos_batch.json`
- `docs/unity/destruction_goal_audit.json` / `.md`
- `docs/unity/destruction_kit_layouts.json` + Resources `Destruction/KitLayouts` (`Block_DamageLower_*`)
- Resources: `Destruction/DamageKits` + `Destruction/Factory` (heroes lab sem ProjectBuilder)

## Blockers on cloud VM

Unity EditMode/PlayMode PhysX: **no Editor license entitlement** on this agent. Code + PlayMode tests are in-repo; run locally with Personal/Plus license to close A–M PhysX columns.

### Ativar Unity Personal (elegível)

Não versionar licenças/tokens (estão no `.gitignore`). Personal só se a conta for elegível ([termos](https://unity.com/products/unity-personal)).

**Unity 6 + Hub moderno:** a licença Personal fica em `UnityEntitlementLicense.xml` (entitlement). O `.ulf` é o formato **legado** (serial / ativação manual). Hub da Microsoft Store **não** cria `C:\ProgramData\Unity\Unity_lic.ulf`.

1. **No desktop:** Unity Hub → Sign in → Licenses → **Unity Personal** (já ativo).
2. Onde o Hub guarda a licença:
   - **Windows Store Hub:** `%LOCALAPPDATA%\Packages\UnityTechnologies.UnityHub_*\LocalCache\Local\Unity\licenses\UnityEntitlementLicense.xml`
   - **Windows Hub clássico:** `%LOCALAPPDATA%\Unity\licenses\UnityEntitlementLicense.xml`
   - **Linux:** `~/.config/unity3d/Unity/licenses/UnityEntitlementLicense.xml`
   - Legacy `.ulf` (só se existir): `C:\ProgramData\Unity\Unity_lic.ulf` / macOS `/Library/Application Support/Unity/Unity_lic.ulf`
3. Entregue à VM Cloud Agent (não cole no chat):
   - **Preferido (online):** secrets `UNITY_EMAIL` + `UNITY_PASSWORD` (+ `UNITY_SERIAL` se houver)
     ```sh
     python3 tools/unity_pipeline/unity_personal_license.py activate
     python3 tools/unity_pipeline/unity_personal_license.py status   # LICENSE OK
     ```
   - **Arquivo:** secret `UNITY_LICENSE` = XML entitlement (ou `.ulf` legado), ou copie para `/opt/cursor/artifacts/UnityEntitlementLicense.xml`
     ```sh
     python3 tools/unity_pipeline/unity_personal_license.py install-lic --file /caminho/UnityEntitlementLicense.xml
     ```
   - Só copiar o XML **sem** token de acesso costuma falhar headless — por isso email/senha é o caminho mais confiável nesta VM.
4. Readiness (sem licença): `python3 tools/unity_pipeline/destruction_physx_readiness.py` → `docs/unity/destruction_physx_readiness.json` (`headless_ready`).
5. Gate PhysX A–M: `python3 tools/unity_pipeline/destruction_physx_gate.py` → EditMode+PlayMode + `destruction_lab_suite_t.json` (`failed: 0`, **`physx: true`**, **`proxy: false`**) + metrics `destruction.test_m.physx.v1` em `docs/unity/destruction_test_m_physx_metrics.json` (summary em `destruction_test_m_physx.json`). O proxy headless (`write_lab_suite_t_proxy.py`) **não** satisfaz o gate.
6. **Caminho preferido no Windows com Hub já logado (Microsoft Store ok):** não precisa de `.ulf` nem de secrets na cloud — rode `powershell -ExecutionPolicy Bypass -File tools/unity_pipeline/run_physx_gate_local.ps1` (o script localiza `UnityEntitlementLicense.xml` em `%LOCALAPPDATA%\Packages\UnityTechnologies.UnityHub_*\...`) e faça commit dos artefatos gerados. No Linux: `run_physx_gate_local.sh`.

Enterprise/Industry/serial legado: `alf` + https://license.unity3d.com/manual ainda vale (`python3 tools/unity_pipeline/unity_personal_license.py alf`).
