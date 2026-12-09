# Destructible Asset Factory & Destruction Engine

Infraestrutura permanente para gerar construções Citadel-ready e destruí-las com buracos reais, grafo estrutural e física.

## Comandos funcionais

```bash
# Plano apenas (sem Blender)
python3 tools/asset_factory/generate_asset.py --type stone_wall --seed 42 --plan-only \
  --out unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42

# Geração headless + FBX + manifest
blender --background --factory-startup --python tools/asset_factory/generate_asset.py -- \
  --type stone_wall --seed 42 --out unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42

blender --background --factory-startup --python tools/asset_factory/generate_asset.py -- \
  --type wood_wall --seed 7 --out unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_wood_07

blender --background --factory-startup --python tools/asset_factory/generate_asset.py -- \
  --type pillar --seed 11 --height 4.2 --out unity/Assets/BrawlArcano/Art/Generated/Buildings/pillar_11
```

Tipos atuais: `stone_wall`, `wood_wall`, `pillar`, `wizard_tower`, `bridge`, `glass_panel`, `medieval_house`, `curtain_wall`, `ruins`, `gate`, `stairs`, `door`, `window`, `foundation`, `beam`, `roof`, `floor`. Mesma seed + params + `generator_version` ⇒ mesmo `input_hash` e geometria.

Lab: tecla **T** roda `DestructionLaboratory.RunAcceptanceSuite` (A–M; D tip + F tower→house via `LabTipTower` ao lado de `LabHouse` + `DebrisImpactRelay`).  
Sem prefabs do Editor, o lab usa `FactoryRuntimeSpawn` + `Resources/Destruction/Factory` (sync: `python3 tools/unity_pipeline/sync_factory_buildings_to_resources.py`).  
Auditoria de cobertura: tecla **Y** (`StructureDestructionAudit`) imprime quantas `StructureView` elegíveis estão efetivamente destrutíveis.

Matriz A–M: `docs/unity/DESTRUCTION_ACCEPTANCE.md`.  
Demo NL (evidência headless): `python3 tools/asset_factory/nl_demo_acceptance.py` → `docs/unity/destruction_nl_demo.json`.

Arena: `ArenaFactory.CreateStructure` + `StructureDestructibleBootstrap` / `StructureDestructionPolicy` tornam toda `StructureView` não-`fixed` destrutível (inclui ice walls temporárias em `arena.Cover`) com Block_* autorados ou `RuntimeMeshChunker`.

```bash
# Lote + cache incremental
python3 tools/asset_factory/batch_generate.py --plan-only --out-dir art-review/asset-factory/batch
blender --background --factory-startup --python tools/asset_factory/batch_generate.py -- \
  --out-dir unity/Assets/BrawlArcano/Art/Generated/Buildings

# Simulador headless de buraco/colapso (Test A/C/E)
python3 tools/asset_factory/simulate_destruction.py --type stone_wall --seed 42 --scenario all
python3 tools/asset_factory/simulate_destruction.py --type pillar --seed 11 --scenario all
```

```bash
# Assets externos → manifesto + validação (ready=false sem --roles-json)
blender --background --factory-startup --python tools/asset_factory/convert_external.py -- \
  --input path/model.fbx --out unity/Assets/BrawlArcano/Art/Generated/External/foo --seed 1
```

## Unity

- Runtime: `Assets/BrawlArcano/Destruction/`
  - `DestructibleBuilding` — buraco localizado, spatial hash, clusters dinâmicos
  - `StructuralGraph` — chunks / bonds / anchors / support
  - `DestructionImpact` — contrato magia → engine (`SpellCombat.DamageStructure` já encaminha)
  - `ExistingAssetAdapter` — liga `Block_*` existentes
  - `IFractureBackend` — OpenFracture opcional (null por padrão)
- Editor: **Building Studio** (`Brawl Arcano/Destruction/Building Studio`) + menus `Generate/*` (17 tipos Lab), NL, Bake hierarchy, `DestructiblePrefabBuilder`, `DestructionLabBuilder`, **Sync → Resources** / **Export Arena/Biome Damage Kits** / **Run Coverage Report (headless)** / **Run Goal Audit**
- Lab: `Brawl Arcano/Destruction/Create / Refresh Laboratory Scene` (Tree/Crystal/Statue para probes de magia)
- Softener online: server aplica prep (força + corte de bonds) **antes** de `predictBrokenChunks` — parity com `ApplyElementPrep` → `ApplyImpact`
- PreferFactory: tower/house/ruin/curtain/bridge/column/basalt/icepillar/gate/stairs/window/door/foundation/**beam/floor/roof** + tree/bigtree/statue/obelisk + crystal/glass + biome portals/buttresses/winch/brazier usam ashlar Factory denso antes dos DamageKits (Resources Factory **29** stems; `factory_kit_layout_runtime` **0**). `chunkBudgetFor` / `BudgetForKind` preservam o conjunto estrutural completo online (sem clip 64); adopt client filtra só `structural===false` (mantém structural shells). Regenerar stems: `export_factory_from_kit_layouts.py`; fallback DamageKits: `export_damage_kits_from_layouts.py`. `arcade` fica off PreferFactory — art key `damage_arcade` exige paridade layout↔FBX
- Wind cut: client `ApplyDirectionalCut` ≡ server `predictDirectionalCut` — ray-radial + AABB extent + pad 0.12 (não `Plane` distance≡|along|). Impacto FromSpell: radius/impulse iguais a `damageStructure` (0.035/1.8 e 0.22/14)
- Arte: `ArtStyleProfile` em `tools/asset_factory/art_style/citadel_profile.json`
- Arquitetura: `docs/unity/DESTRUCTION_ARCHITECTURE.md`
- Aceitação (EditMode graph): `DestructionAcceptanceTests` (A/C/E/G/J/K + load/poses)

## Novo gerador

1. Criar `tools/asset_factory/generators/<name>.py` com `plan_*` + `build_blender` emitindo `destruction.manifest.v1`.
2. Registrar em `generate_asset.py` (`--type`).
3. Consumir só cores/proporções de `citadel_profile.json` / ART_BIBLE.
4. Exportar malhas fechadas com espessura real; nomes `Block_Damage_###`.

## Integrar magia

`SpellCombat` e o Lab passam por `DestructionSpellRouter`:
- Softeners: ice / fire / water / thunder / chaos / **wind** (`ApplyElementPrep` + `applySoftenResidual` / bond cuts; wind residual leve pós-cut)
- Wind cut (+ OpenFracture opcional) quando `element=wind` ou `spellId` contém blade/slash
- Quake: `rock_quake`; telekinesis: `element=gravity` ou spellId com `tele`
- Fallback: `DestructionImpact.FromSpell` → `ApplyImpact`
- **Online:** `BrawlRoom` → `predictBrokenChunks(..., {spellId,dirX,dirZ})` — wind slab / quake foundations / tele rip com os mesmos ids autoritativos (`brokenChunkIds`)

Online: servidor manda `element` + `spellId` + `brokenChunkIds`; `DestructionNetApplicator` aplica buracos autoritativos + softener, senão o mesmo router. Não acoplar magias a fragmentos internos.

## Assets existentes

Adicionar `ExistingAssetAdapter` (ou menu **Bind Selected**) no root com filhos `Block_*` / `Chunk_*`.

## Pedido em linguagem natural → fábrica

Agentes devem usar o parser (sem LLM pago) e só então gerar:

```bash
# 1) NL → params JSON (+ comando Blender)
python3 tools/asset_factory/nl_request.py \
  "Crie uma torre de mago antiga, de três andares, com paredes de pedra irregular"

# 2) Plano rápido (validação)
python3 tools/asset_factory/nl_request.py "stone wall seed 42" --run-plan

# 3) Geração completa
python3 tools/asset_factory/nl_request.py "torre de mago três andares seed 99" --run-blender
```

Equivalente manual:

```bash
blender --background --factory-startup --python tools/asset_factory/generate_asset.py -- \
  --type wizard_tower --seed 99 --floors 3 \
  --out unity/Assets/BrawlArcano/Art/Generated/Buildings/wizard_tower_99
```

Depois no Unity: **Build Prefabs From Generated FBX** ou `DestructiblePrefabBuilder.BuildAll()`, colocar no lab/arena, magia → `DestructionImpact`.

## Validação

- `python3 tools/asset_factory/tests/test_generators.py`
- `python3 tools/asset_factory/tests/test_acceptance_am.py` — cobertura A–M (factory/grafo; PhysX no lab Unity)
- EditMode: `DestructionGraphTests`, `DestructionAcceptanceTests`
- PlayMode: `DestructionLabSmoke` (requer licença Unity)
- Repro: mesma seed ⇒ mesmo `input_hash`
- Lab: menu **Create / Refresh Laboratory Scene** (F/click impacto, E elemento, R reconstruir)
- Late join: `DestructionStateLog` + `ApplyBrokenChunkIds`
- Wind cut: `ApplyDirectionalCut` (+ OpenFracture opcional)

## Studio / agentes (parity)

```bash
# Batch plan + cache (+ optional hierarchy bake; stems match Lab: wall_stone_42, house_55…)
python3 tools/asset_factory/batch_generate.py --plan-only --with-hierarchy \
  --out-dir unity/Assets/BrawlArcano/Art/Generated/Buildings

# Hierarchy bake (L2→L3 or L3→L4 shards; writes *.hier.manifest.json)
python3 tools/asset_factory/bake_hierarchy.py \
  --manifest unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42.manifest.json \
  --max-chunks 12 --max-level 3

# Multi-building stress (graph only)
python3 tools/asset_factory/stress_destruction.py
```

No Editor: `DestructibleBuildingStudio.RunFactory` / `RunBatchPlanOnly` / `RunHierarchyBake`. Debug overlay: `DestructionDebugDraw`.

`HierarchyManifestBinder` prefere `*.hier.manifest.json`, spawna shards `Block_Frag_*` ausentes e desativa shells expandidos ao montar prefabs/lab.

Cobertura de arenas (todas as estruturas elegíveis): menu  
`Run Coverage Report (headless)` / Studio **Coverage** → `structure_coverage_report.py` → `docs/unity/destruction_structure_coverage.json` (fidelidade v6).  
`Generate Structure Bind Audit (Editor)` → `docs/unity/destruction_structure_bind_audit.json` (bind por prefab; schema distinto — não misturar).

## Fragmentação (bake)

```bash
# Perfis por material + fallback procedural (Cell Fracture quando a extensão existir)
cd tools/asset_factory && python3 - <<'PY'
from fracturing.cell_fracture import fracture_plan_chunk, profile_for
print(profile_for("wood"))
print(len(fracture_plan_chunk({"id":"c","center":[0,1,0],"size":[1,1,.5],"level":2,"material":"stone"}, seed=1)))
PY
```

```bash
# Preview visual headless
blender --background --factory-startup --python tools/asset_factory/render_preview.py -- \
  --fbx unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42.fbx \
  --out unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42_preview.png
```

Hierarquia de chunks: `level` 1 módulo → 2 grandes → 3 físicos → 4 cosméticos. A engine prioriza romper níveis finos no impacto.

## Contrato para agentes de IA

Skill dedicada: `.agents/skills/destructible-asset-factory/SKILL.md`.

1. Ler `citadel_profile.json` + este doc (não reinventar paleta).
2. Mapear pedido NL → `--type` + params (`floors`, `seed`, `width`…).
3. Rodar `generate_asset.py` (ou `batch_generate.py`); checar `report.json` / `ok`.
4. Import Unity: `DestructiblePrefabBuilder` / Studio **Generate**.
5. Validar: `simulate_destruction.py` (A/C/E) + `test_acceptance_am.py` + `structure_coverage_report.py`.
6. Magias novas: passar por `DestructionSpellRouter` (mesmo caminho do `SpellCombat` / Lab). Não acoplar magias a fragmentos internos.
7. Online: `ColyseusSession.JoinAsync` chama `OnlineDestructionBootstrap.NotifyJoined` automaticamente (struct_hit → buracos locais).
8. Cobertura de arenas (headless): `docs/unity/destruction_structure_coverage.json` lista todas as estruturas elegíveis (não-`fixed`) esperadas como destrutíveis.
9. Arenas sem Block_* autorados: `RuntimeMeshChunker` gera cantaria runtime; após bind, colliders de chunk abrem buracos (envelope StructureView desativado). Servidor: `brokenChunks` + `sweepStructureSolid`.
10. Ashlar `damage_*`: `Art/Generated/DamageKits` + sync para `Resources/Destruction/DamageKits` (`sync_damage_kits_to_resources.py`) — `ArtCatalog.Model` resolve sem rebuild do ProjectBuilder.

## Dependências

Ver `docs/DESTRUCTION_DEPENDENCIES.md`. Blender só no pipeline de produção — nunca no cliente.
