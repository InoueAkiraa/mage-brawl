---
name: destructible-asset-factory
description: Gerar construções destrutíveis Citadel-ready (fábrica Blender/Python) e integrar o Destruction Engine Unity sem quebrar URP/magias/Colyseus.
---

# destructible-asset-factory

## Quando usar
Pedidos de muro, torre, casa, ponte, ruína, portão, parede cortina, conversão de mesh externo, lab de destruição, buracos localizados, colapso estrutural, Building Studio, cobertura de estruturas, ou testes A–M de destruição.

## Ler antes
1. `docs/DESTRUCTIBLE_ASSET_FACTORY.md` — contrato de agentes + comandos
2. `docs/unity/DESTRUCTION_ARCHITECTURE.md` — decisões e fases
3. `docs/unity/DESTRUCTION_ACCEPTANCE.md` — matriz A–M + blockers
4. `tools/asset_factory/art_style/citadel_profile.json` + `docs/ART_BIBLE.md`
5. `docs/DESTRUCTION_DEPENDENCIES.md` / `docs/DESTRUCTION_NETWORKING.md` se tocar deps ou net

## Processo (sem serviços pagos)
1. NL → params: `python3 tools/asset_factory/nl_request.py "…"`
2. Plano: `generate_asset.py --plan-only` ou `batch_generate.py --plan-only --with-hierarchy`
3. Mesh: Blender headless `generate_asset.py` / `batch_generate.py` / `bake_hierarchy.py`
4. Validar: `simulate_destruction.py`, `test_acceptance_am.py`, `stress_destruction.py`, `goal_audit_report.py`
5. Cobertura de arenas (headless): `python3 tools/asset_factory/structure_coverage_report.py`
6. Unity: Building Studio / menus `Generate/*` (Factory Resources 29 stems) / `DestructiblePrefabBuilder` / Lab; magias via `DestructionSpellRouter` → `DestructionImpact`
   - Router: prep ice/fire/water/thunder/chaos/**wind**; wind cut (+OpenFracture); quake `rock_quake`; tele gravity/`*tele*`; fallback FromSpell
   - Online authority: `predictBrokenChunks(..., {spellId,dirX,dirZ})` — wind → `predictDirectionalCut` **ray-radial** slab (along cut + AABB extent + `CHUNK_CONTACT_PAD`; intensity×`elementIntensityScale`; not `Plane.GetDistance≡|along|`); quake → foundation band; tele → gravity rip (ids via `ApplyAuthoritativeBreaks`)
   - Impact contract: `DestructionImpact.FromSpell` radius `clamp(amount*0.035+0.35, 0.35, 1.8)` + impulse `clamp(amount*0.22, 1.5, 14)` (= server `damageStructure`); `spellRadius` must not widen past that
   - Lab Shift+E cicla spellIds reais (`rock_quake`,`wind_gust`,`gravity_repulse`,…)
   - Sem ProjectBuilder: `sync_factory_buildings_to_resources.py` + `sync_damage_kits_to_resources.py` + `kit_layout.py`
   - Coverage fidelidade: menu **Run Coverage Report (headless)** (= `structure_coverage_report.py` → `destruction_structure_coverage.json`). Bind audit Editor: **Generate Structure Bind Audit (Editor)** → `destruction_structure_bind_audit.json` (não sobrescreve o headless). Perimeter `bigtree` e traps `obelisk` são destrutíveis (kit ashlar + HP finito).
   - Pad parity: Unity `ContactPad` == server `CHUNK_CONTACT_PAD` **0.12** (`server/test/destruction-element.ts` + chunks)
7. Online: `ColyseusSession.JoinAsync` → `OnlineDestructionBootstrap.NotifyJoined` (seed `state.walls`); late join `destruction_sync` aplica furos sem reviver walls mortas (ox-only); icewall: `wall_placed`/`struct_hit` (pose `x/w/h`) / TTL→`wall_break` — sem mudar schema `StructureState`
8. Evidência visual headless A/C/D/E: `batch_destruction_demos.py`; colapso Bullet D/E/F: `simulate_blender_phys_collapse.py --render-dir docs/unity/media`
9. Lab Unity: menu **Create / Refresh Laboratory Scene** (ver `unity/Assets/BrawlArcano/Sandbox/README.md`) — props Factory + DamageKits (`Tree`/`BigTree`/`Statue`/`Obelisk`/…); `FireAt` usa o mesmo router elemental do combate. PhysX: Building Studio **PhysX gate** ou `run_physx_gate_local.ps1` (Hub Personal entitlement, não `.ulf` legado). Suite T letter **G** passa só em fire×wood vs thunder×glass (como PlayMode); probes biome/prop são informativos (não AND). Letter **K** aceita splash F / relays / ClusterSecondary (evita FAIL quando F passou só via `MasonryCascadeSplash`). `LabGround` deve manter MeshCollider (D/E/F). `light` element scale ≡ rock (light_lance structure dmg).
10. Fidelidade de cover (`structure_coverage_report.py` v6): PreferFactory Factory ashlar + authored Damage* (dense = 1.0; `factory_kit_layout_runtime` deve ser **0**). `authored_ashlar_ratio` ≥0.50 via walls/parapets/arcade não-hero em `data/arenas/*.json`. Heroes Citadel/biome mantêm art key; ashlar bind PreferFactory. `factory_prefab_available=0` com stems Resources é esperado.

## Regras duras
- Não substituir `SpellCombat`, URP, Colyseus schema, nem envelopes de colisão de cover HP.
- Nomes `Block_*` / manifests `destruction.manifest.v1`; seed+params ⇒ `input_hash` estável.
- Cosmético (pó/chips) ≠ buraco jogável; buraco = chunk/collider removido.
- Com `DestructibleBuilding` bound, `StructureView.PresentStage` **não** esconde bandas Damage* por HP — ashlar localizado vive nos `Block_*`.
- Online: DamageKits FBX ashlar → KitLayouts → Plans → grid; ids `Block_DamageLower_*`; `brokenCenters` fallback.
- Layouts: `kit_layout.py` + `sync_damage_kits_to_resources.py` (FBX em Resources para bind sem ProjectBuilder).
- Colapso físico headless: `simulate_blender_phys_collapse.py` (Bullet, `--render-dir` → stills D/E/F) + proxy cinemático; **não** substitui PhysX PlayMode.
- Muros de gelo temporários (`icewall`): ashlar tintada no cliente + `brokenChunks`/`struct_hit` (com pose) no servidor; TTL emite `wall_break`; sync não cria fantasmas ox-only.
- PhysX PlayMode exige Unity Personal. Hub moderno guarda `UnityEntitlementLicense.xml` (Store: `...\UnityHub_*\LocalCache\Local\Unity\licenses\`), **não** `.ulf`. Nesta VM: secrets `UNITY_EMAIL`+`UNITY_PASSWORD` → `unity_personal_license.py activate` (ou `install-lic --file` no XML / secret `UNITY_LICENSE`). ALF→ULF não cobre Personal Hub. Pré-check: `destruction_physx_readiness.py`. Gate: `destruction_physx_gate.py` → EditMode+PlayMode + Lab suite T (`failed:0`) + metrics `destruction_test_m_physx_metrics.json` + summary `destruction_test_m_physx.json`.
- Runtime chunk order: PreferFactory → DamageKits FBX → Factory Buildings FBX → KitLayouts → Plans → grid (`RuntimeMeshChunker`). PreferFactory kinds: tower/house/ruin/curtain/bridge/column/basalt/icepillar/gate/stairs/window/door/foundation/**beam/floor/roof** + tree/bigtree/statue/obelisk + crystal/glass + astral_buttress/glacier_buttress + glacier/volcano/sanctuary_portal + sky_winch/sanctuary_brazier (keep registries in sync: server TS / C# / `structure_coverage_report.py` / `kit_layout.PREFER_FACTORY_KINDS` / `plan_layout.py`). Export stems: `export_factory_from_kit_layouts.py`. Budgets: `chunkBudgetFor` ≡ `BudgetForKind` — **never** silent 64-clip; PreferFactory adopt expands to full structural set. `HierarchyManifestBinder` + `LoadFactoryStructuralNames` drop only `structural===false` (**keep structural shells** / expanded). Rebuild fallback DamageKits: `export_damage_kits_from_layouts.py`. `arcade` off PreferFactory (damage_arcade). Trees/statues: hide hero mesh once Block_* spawn.
- Net holes: `brokenChunkIds` first; `brokenCenters` only resolves **nearest** if not already taken (do not steal 1m stack neighbors). Softener: `softenScales`/`severedBonds` skip local `ApplyElementPrep`.
- EditMode: no `DontDestroyOnLoad` / use `DestroyImmediate` off-play; tint via `MaterialPropertyBlock` (not `renderer.material`). Windows: only `destruction_blender_phys_collapse_D.json` (case collide with `_d`). `run_physx_gate_local.ps1` ASCII-only (PS 5.1).
- Softener online: server `applySoftenResidual` (força + corte de bonds) **antes** de `predictBrokenChunks` (parity `ApplyElementPrep` → `ApplyImpact`). Cliente `MaterialWeakenZone` acumula `softenScale = max(0.08, prev*(1-amount))` como `chunkSoften`. Wire: `softenScales` + `severedBonds` em `struct_hit`/`destruction_sync` → `ApplyAuthoritativeSoftener` (escala absoluta vs `originalStrength`).
- Suite F online: `planMasonryCascadeSplash` quando ≥8 `brokenChunkIds` — splash `debris_cascade` (rock) em cover vizinho (`splashDepth=1`); `DebrisImpactRelay` continua só PhysX/VFX local. Lab/EditMode: `MasonryCascadeSplash` espelha a fórmula do server quando PhysX não aterrou o relay.
- CoACD só se colliders de chunk forem insuficientes; OpenFracture atrás de `IFractureBackend` (corta o maior chunk legível na laje).

## Exemplo verificável
```sh
python3 tools/asset_factory/nl_request.py "torre de mago três andares seed 99" --run-plan
python3 tools/asset_factory/simulate_destruction.py --type wizard_tower --seed 99 --scenario D
python3 tools/asset_factory/structure_coverage_report.py
python3 tools/asset_factory/goal_audit_report.py
```

## Integração
`procedural-3d-modeling`, `game-asset-pipeline`, `game-asset-licensing`, `modular-level-design`, `game-magic-vfx`, `game-multiplayer`.
