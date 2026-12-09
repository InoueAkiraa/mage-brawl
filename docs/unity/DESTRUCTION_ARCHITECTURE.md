# Destruction Architecture (Brawl Arcano)

## Investigation snapshot (2026-12-08)

| Item | Finding |
|---|---|
| Unity | **6000.3.30f1** |
| Pipeline | **URP** (`BrawlArcano.Runtime` → Universal RP) |
| Code | `unity/Assets/BrawlArcano/{World,Magic,VFX,Gameplay,Art,Networking}` + `server/` Colyseus |
| Magia | `SpellCombat` → `DestructionSpellRouter` → `DestructibleBuilding` / terrain; online `predictBrokenChunks` routes wind slab / quake foundations / tele (spellId+dir) like the router; elementos em `data/spells.json`; `ElementScale` ≡ `elementIntensityScale`; softener **prep→impact** + mortar cuts; successive hits accumulate (`MaterialWeakenZone.softenScale` ≡ `chunkSoften` `prev*(1-amount)`) |
| Dano estrutura | HP em `StructureView` + chunks `Block_*` no Destruction Engine |
| Destruição atual | Buracos jogáveis via chunks/colliders; `MasonryBreakaway` só cosmético quando não há engine bound |
| Arte | `docs/ART_BIBLE.md` — cantaria `#918479`, bronze, cristal; Blender Z-up |
| Arena | Procedural `ArenaFactory` / Citadel*; envelopes de colisão preservados |
| Multiplayer | Colyseus; HP no servidor; `element`+`spellId`+`brokenChunkIds`/`brokenCenters` + pose em `struct_hit` (icewall); cascade suporte no servidor (`finalizeBrokenHits` + `planMasonryCascadeSplash`); TTL→`wall_break`; late-join seed `walls` + sync sem fantasmas; sem mudar schema `StructureState` |
| Ferramentas | `tools/asset_factory/*`, `tools/unity_pipeline/*`, Blender headless |
| Limite atual | **PhysX PlayMode A–M** bloqueado sem entitlement Personal (`UnityEntitlementLicense.xml` / `UNITY_EMAIL`+`UNITY_PASSWORD`; `.ulf` é legado). Headless Bullet/proxy ≠ PhysX |

## Decisions

1. **Do not replace** `SpellCombat`, URP, Colyseus schema, or arena collision envelopes for cover HP.
2. **Factory** lives in `tools/asset_factory/` (Blender production only). **Engine** in `unity/Assets/BrawlArcano/Destruction/`.
3. **ArtStyleProfile** JSON mirrors ART_BIBLE; generators consume it — no scattered palette literals.
4. **Localized destruction** uses precomputed chunks + spatial hash; OpenFracture/CoACD optional later behind `IFractureBackend`.
5. **NVIDIA Blast concepts** (chunks, bonds, support, connected components) as *our* graph — no native Blast SDK.
6. **Cell Fracture** preferred when Blender extension works; else procedural grid/ashlar fracture (already validated path).
7. **All constructions destructible**: new factory assets always; existing staged FBX get adapter path; arena `StructureView` remains HP authority while Destruction Engine can attach for lab/cover modules.
8. **Gameplay vs cosmetic debris**: chunk removal opens collider holes; small shards may stay cosmetic (existing elemental Drive).

## Schema

Manifest `destruction.manifest.v1` (JSON next to FBX): seed, generator version, chunks[], bonds[], anchors[], materials[].
Parsed via `DestructionJson` (rewrites `center`/`size` `[x,y,z]` arrays for JsonUtility) → `DestructibleManifest.TryParse` / runtime plans.
Online: client prefers DamageKits FBX → **Factory Buildings FBX** → KitLayouts JSON → Plans → grid (`RuntimeMeshChunker`). `HierarchyManifestBinder` binds **structural only** (same filter as server `layoutFromSource`) so hier.manifest L4 fragments do not inflate client graphs past predict ids. Server KitLayouts emit stage ids (`Block_DamageLower_*`); `brokenCenters` maps when Factory/DamageKits names diverge.
With chunk gameplay collision, `StructureView.PresentStage` keeps Damage* bands active (no HP-stage vaporization of whole courses).

## Implementation status

| Phase | Status | Evidence |
|---|---|---|
| 1 Foundation | Done | `tools/asset_factory/*`, `citadel_profile.json`, Generated Buildings FBX+manifest |
| 2 Localized destruction | Done (code+visual) | `ApplyImpact` (radius/intensity only — no artificial maxBreak) + sim A/B/C/E; Blender demos + Bullet stills; PlayMode PhysX pending. Arena 100% eligible. Net: authoritative ids+centers **without** local cascade; softener prep; icewall pose/TTL; suite **F** `planMasonryCascadeSplash` (≥8 chunks → neighbor `debris_cascade`, depth 1). **Headless ≠ PhysX.** |
| 3 Structural graph | Done (code+visual) | Graph + clusters + tip torque; contact pad **0.12** = server `CHUNK_CONTACT_PAD`; Bullet D bonds+tip (`tip_deg`≥8) + E/F — PhysX PlayMode still required |
| 4 Factory generators | Done | walls, pillar, tower, bridge, house, curtain, ruins, gate, stairs, door, window, foundation, glass |
| 5 OpenFracture / advanced | Done (optional) | OpenFracture **6d0ddff** wind cut + neighbor release; telekinesis rip/fling; ice/fire/water/thunder/chaos/**wind** soften; CoACD deferred |
| 6 Building Studio | Done | UI Toolkit + prefab/lab + NL + Sync Resources + Coverage/Audit menus |
| 7 Perf / tests | Partial (PhysX) | Python A–M + Bullet D/E/F + demos A–H; EditMode (incl. `MasonryCascadeSplash` formula); PlayMode A–M + `TestF_TowerDebrisDamagesNeighborHouse` + `TestT`; Lab D tip + F tower→house (`LabTipTower`↔`LabHouse` + splash fallback); gate rejects `proxy:true` — **needs license** |
| 8 Art refine | Done (runtime budgets) | Citadel wear; previews; NL; pooled FX; Resources DamageKits + Factory 21/21 (incl. tree_201 / bigtree_202 / statue_303 / obelisk_404 PreferFactory heroes); KitLayouts; PreferFactory + `chunkBudgetFor` / `StructureDestructionPolicy.BudgetForKind` keep **full structural ashlar online** (tower 183 / curtain 163 / house 144 / ruin 102 / bridge 70 / column 71 / gate 74 / foundation 128 / stairs 42 / window 46 / door 14 / tree 72 / bigtree 92 / statue 63 / obelisk 62 — no silent 64-clip; no grid fallback for Factory-only stems); trees/statues hide hero monolith once Block_* spawn. PhysX visual polish still license-gated |

**All constructions destructible:** `ArenaFactory.CreateStructure` + `StructureDestructibleBootstrap` bind every non-`fixed` StructureView (incl. temporary ice walls / `arena.Cover`, forest `bigtree`, traps `obelisk`). Authored `Block_*` or `RuntimeMeshChunker`. Envelope colliders + HP authority unchanged. Headless: `structure_coverage_report.py`. Editor bind audit: `destruction_structure_bind_audit.json`. Skill: `.agents/skills/destructible-asset-factory/SKILL.md`.

**Authored ashlar ratio:** Citadel/biome heroes stay as art keys (`factory_kit_layout_runtime` + DamageKits FBX). Ratio sobe só com cover **não-hero** (`wall`/`ruin`/`parapet`/`arcade`/…) em `data/arenas/*.json` — não trocando heroes. Coverage includes **traps** + biome sanctuary props + perimeter trees; authored share targets ≥0.50 via added non-hero cover.

See `docs/DESTRUCTIBLE_ASSET_FACTORY.md` and `docs/DESTRUCTION_DEPENDENCIES.md`.


## Test M (partial, headless)

Plan generation budget sample: `docs/unity/destruction_test_m_plan_budget.json` via `python3 tools/asset_factory/benchmark_generation.py`. Full PhysX frametime/FPS requires licensed Unity PlayMode.
