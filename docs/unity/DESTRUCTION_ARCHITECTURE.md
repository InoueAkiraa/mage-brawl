# Destruction Architecture (Brawl Arcano)

## Investigation snapshot (2026-12-08)

| Item | Finding |
|---|---|
| Unity | **6000.3.30f1** |
| Pipeline | **URP** (`BrawlArcano.Runtime` → Universal RP) |
| Code | `unity/Assets/BrawlArcano/{World,Magic,VFX,Gameplay,Art,Networking}` + `server/` Colyseus |
| Magia | `SpellCombat` → `DamageStructure` / terrain; elementos em `data/spells.json` |
| Dano estrutura | HP + estágios `DamageTop/Middle/Lower` em `StructureView` |
| Destruição atual | `MasonryBreakaway` (cosmético; Block_* ashlar; **sem** colisão de buraco) |
| Arte | `docs/ART_BIBLE.md` — cantaria `#918479`, bronze, cristal; Blender Z-up |
| Arena | Procedural `ArenaFactory` / Citadel*; envelopes de colisão preservados |
| Multiplayer | Colyseus; autoridade de HP no servidor — FX local; novos buracos físicos devem ser **visuais+colisão client** ou eventos replicáveis sem mudar schema até Fase 7 |
| Ferramentas | `tools/unity_pipeline/*`, `tools/art_pipeline/models.py`, Blender headless |
| Limite atual | Estágio some como faixa; não abre buraco jogável no ponto de impacto |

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
Online: client prefers `Resources/Destruction/DamageKits/damage_{kind}` FBX (`Block_DamageLower_*` true ashlar fitted into the envelope), then KitLayouts JSON, then Plans, then grid. Server KitLayouts emit the same stage ids so `brokenChunkIds` match without centers when FBX binds.
`brokenCenters` still maps when names diverge. With chunk gameplay collision, `StructureView.PresentStage` keeps Damage* bands active (no HP-stage vaporization of whole courses).

## Implementation status

| Phase | Status | Evidence |
|---|---|---|
| 1 Foundation | Done | `tools/asset_factory/*`, `citadel_profile.json`, Generated Buildings FBX+manifest |
| 2 Localized destruction | Done (code+visual) | `ApplyImpact` + sim A/B/C/E; Blender demos + Bullet stills; PlayMode PhysX pending. Arena 100% eligible. Net+server: `brokenChunks` open `sweep`/`pushOut` holes (incl. temporary `icewall`); client envelope→chunks + `wall_placed` spawn. Trees trunk-only. Lab scene versioned. **Headless ≠ PhysX.** |
| 3 Structural graph | Done (code+visual) | Graph + clusters + tip torque; Blender demos; kinematic proxy + **Blender Bullet** `simulate_blender_phys_collapse.py` (real RB drop) — PhysX PlayMode still required |
| 4 Factory generators | Done | walls, pillar, tower, bridge, house, curtain, ruins, gate, stairs, door, window, foundation, glass |
| 5 OpenFracture / advanced | Partial | OpenFracture **6d0ddff** wind cut slices largest readable chunk in slab + detaches neighbors; telekinesis/ice; CoACD deferred |
| 6 Building Studio | Done (v1) | UI Toolkit + prefab/lab builders + AI `RunFactory` |
| 7 Perf / tests | Partial | Python A–M + sim; EditMode; PlayMode `DestructionLabSmoke` A–M + Lab suite T + `DestructionMetrics.ExportJson` — PhysX run needs license |
| 8 Art refine | Ongoing | Citadel wear chips; previews; NL→params; pooled FX; interior tint; `damage_*` also via Resources (`sync_damage_kits_to_resources.py`) without ProjectBuilder; `KitLayouts` JSON mirrors `Block_DamageLower_*` naming (`kit_layout.py`) |

**All constructions destructible:** `ArenaFactory.CreateStructure` + `StructureDestructibleBootstrap` bind every non-`fixed` StructureView (incl. temporary ice walls / `arena.Cover`). Authored `Block_*` or `RuntimeMeshChunker`. Envelope colliders + HP authority unchanged. Headless: `structure_coverage_report.py`. Skill: `.agents/skills/destructible-asset-factory/SKILL.md`.

See `docs/DESTRUCTIBLE_ASSET_FACTORY.md` and `docs/DESTRUCTION_DEPENDENCIES.md`.


## Test M (partial, headless)

Plan generation budget sample: `docs/unity/destruction_test_m_plan_budget.json` via `python3 tools/asset_factory/benchmark_generation.py`. Full PhysX frametime/FPS requires licensed Unity PlayMode.
