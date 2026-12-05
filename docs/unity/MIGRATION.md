# Engineering diagnosis — Godot → Unity
**Reference commit:** `403b3dc` (PR #1 merged). **Working branch:** `migration/unity6-foundation`; validated checkpoints published to `main` by explicit maintainer authorization via non-force fast-forward (first publication: `12fb248`). Original Godot client, TypeScript server and content remain intact.

## 1. Decision and risk
The existing game is not a blank prototype: 24 spells, 6 arenas, 3 rituals, 3 presets, rigged nonhuman familiar, four player FFA/2v2, reactive destructible scenery and a documented art pipeline. Godot's current tests pass. The case for Unity is a broader commercial ecosystem (URP, mature importers, editor automation, prefab/ScriptableObject workflows, C# tooling, profiling and integrations); it is **not** a claim that Unity alone improves FPS or graphics. Godot already has a healthy deterministic art pipeline. A full engine replacement has high porting/test cost, game-feel regressions and target-GPU uncertainty. Proceed with a reversible vertical slice, compare both engines at the same camera, arena, package budget and real target GPU before promoting Unity to production. No destructive structural change to the existing build.

## 2. Reverse engineering / inventory and port matrix
| Godot reference | Observed architecture | Unity decision and present state |
|---|---|---|
| `client/project.godot`, `scenes/main.tscn`, `main.gd` | Godot 4.7.2 Mobile; Data/Net autoloads; single root builds Game, canvas layers and dynamic scenes; preview, joins, capture CLI. | Separate Unity 6.3 LTS project; assemblies, native scene & prefab authoring via Editor API, offline TrainingSession, CLI capture harness. Unity engine execution gate. |
| `data.gd`, `data/spells.json`, `data/arenas/*.json` | Canonical 24 spells, 8 slots, 3 recipes, 3 ritual definitions, shared server/client JSON. | Same values / IDs; typed C# pure DTOs and tests; generated ScriptableObject catalog. Spawn tuples normalized only for Unity serialization. |
| `game.gd`, `wizard.gd`, `camera_rig.gd` | WASD, mouse FPS, 1.62m, FOV 78, jump/dash, local movement, status/impulse, remote interpolation, cast recovery; alternate orbit/follow. | CharacterController 0.45/1.8m, Input System actions, motor 25m/s², match clock, bob/kick, camera after death, familiar rig poses. Remote interpolation and online correction still pending. |
| `server/src/BrawlRoom.ts`, `schema.ts`, `data.ts`, `floors.ts`, `structures.ts` | Colyseus 0.18 room at 30Hz; authoritative casts, effects, structures, scoring, cooldown/teams; client position reports, server knock, bots and phase. | Preserve server byte-for-byte. Reuse Colyseus SDK C# 0.18.11 and generated schema 5.0.52. Local training simulation separate with typed network boundary; online state render/lobby integration is next, not complete. |
| `arcane_familiar.glb`, `wizard.gd`, `familiar_ragdoll.gd` | Original 17-bone rig; procedural gait, blink, gestures, socket staff, funny physical ragdoll. | FBX actual import/export with 17 matching bone names + original skin; Generic rig and procedural pose; bounded cosmetic joint ragdolls, no gameplay collider. In-engine deformation, socket orientation and joint review pending. |
| `arena.gd`, `structure.gd`, `ice_wall.gd`, `arena_reactions.gd` | 37 Island structures; 6 layouts / 190 total structures, circular/box floor, moving pads, lava, ice friction, turret trap patterns, crystal chain reaction, 30 s restore. | Native arena prefab builder for all six and exact canonical layouts, floor mesh/box colliders, Island visual dressing, destructible cover/chain/temporary wall, moving platform scheduler. First training map Island only. Lava/trap presentation/behavior, other-map parity and cover precision remain gates. |
| `citadel_art.gd`, `tools/art_pipeline`, 43 GLB | Original authored Blender procedural library, PBR textures by name, familiar/props source .blend; separate visual/collision envelopes. | Reuse 43 FBX, shared URP materials, normal and smoothness import, license+hash inventory. Avoid GLB plugin by Blender FBX conversion. Additional parametric spawn seal. No extra external 3D packs. |
| `vfx.gd`, `arcane_vfx.gd`, `spell_signatures.gd`, `cataclysm_effects.gd`, `client/shaders` | Unique projectile/area/cast/impact, overlays, climate, ambient motes, floor shaders; optional pack only if present. | URP Lit/HLSL, spatial effect audio pool, particle pool, hit tints, impact rings and trajectories. Ritual telegraphs, descending meteors, map-wide tint and gravity/friction changes implemented; ascending astral particles, eclipse sphere and snowfall/ash are authored; bespoke 24-signature polish, frost geometry and complete animated atmosphere still need native visual validation. No restricted pack. |
| `world_finish.gd`, `citadel_floor.gdshader` | Permanent grain/tonal dither below HUD, per-map lighting + economical preset, custom flagstone height/tile. | Permanent URP full-screen pass AfterRenderingPostProcessing, overlay UI unaffected; shared floor textures & URP PBR. Preserve floor relief maps; exact artistic shader and economy profile tuning remain parity work. |
| `menu.gd`, `menu_preferences.gd`, `hud.gd`, `arcano_menu/` | Physical grimoire, supplied logo, 24 paintings, own font and HUD relics, audio, settings/lobby. | Native uGUI with original art, title/body fonts, one spell/family, presets, rituals, combat HUD, pause/result. Remote lobby, options, accessibility and full responsiveness require engine review. |
| `arcane_audio.gd` | Synthesized original sounds: 19 WAVs; pooled spatial hits, footsteps, sky. | 19 reimported assets and spatial playback pool for casts/impact/ritual/crystal/fracture; local steps, landing and wind loop implemented; mixing and animation-timing parity need engine review. |
| Enemies | Existing enemies are rival familiars/bots, not a PvE campaign. | Four training combatants and simple bots; do not invent enemies or cooperative campaign before user decision. |
| Voice casting | No recognition in project; current spells are key/mouse driven. | Do not add dependency now. If approved, evaluate whisper.cpp (MIT, CPU/Metal/GPU local), small keyword recognizer (e.g. sherpa-onnx; inspect model licenses), measure latency and false positives on Portuguese utterances. |
| Tests/build | Godot headless regressions, visual review scenes & real server smoke; Windows BAT export. | Retain; add C# pure tests, Roslyn syntax, actual adapter smoke, Unity Test Framework Edit/Play Mode and native player screenshot timing. |

Counts from canonical source: 37 Island, 12 Glacier, 18 Volcano, 17 Sky, 88 Forest, 18 Traps structures; six maps total 190. Model palettes and source assets in `docs/ART_BIBLE.md`, `ART_PIPELINE.md`, `ASSET_LICENSES.md`, `COMBAT_DESIGN.md`, `ARENA_LIVE.md`. No assets from YAPYAP or proprietary reference titles.

## 3. Architecture
```
client/data/*.json (canonical) ── schema/data bridge ── Unity ScriptableObjects
             │                                          │
             └── Node Colyseus server (unchanged)       ├── Offline training authority
                    │                                    │     ├── Core CombatState / ArenaMath
                    └── real ColyseusSession / typed state ──┐  ├── motor/PhysX
                            (transport validated separately) │  └── view events
                                            future online presenter ┘
                                                          ↓
                                              prefab/controller + VFX/HUD
```
Client rendering must never claim authoritative hit. Local authority exists only offline. The online version must consume server snapshots/events, use interpolation/prediction as appropriate, and preserve existing movement reporting/knock protocol. Validate with one Godot and one Unity client, then two Unity clients and FFA/2v2. Keep UI independent from transport and domain. ScriptableObjects store immutable definitions; session owns ephemeral state. Physics queries use explicit cover and hit layers; visual debris cannot affect hit decisions. Future cooperative/PvE rooms can extend server state, not the first slice.

## 4. Network comparison
| Solution | Benefit | Cost/constraint and decision |
|---|---|---|
| **Colyseus 0.18 + official C# SDK MIT** | Existing proven Node authority, matchmaking, binary schema and data, open SDK, can coexist with original client. | **Adopt.** Git package pinned to `b7e379db6b57d91295047306f49c5d51fbb8a272` (UPM packaging 0.18.11 with native WebSocket), .NET package same version. Codegen uses schema 5.0.52 and isolated TS6 (server TS7 lacks JS compiler API). |
| FishNet | Unity-native dedicated server, prediction and lag compensation, free core with optional Pro. | Full rewrite of room, schema, bot/damage, cross-engine parity; inspect [repository license](https://github.com/FirstGearGames/FishNet/blob/main/LICENSE) and paid feature boundary before any adoption. Not installed. |
| Mirror (MIT) | Mature Unity transport/SyncVars, room/server authority, KCP. | Server Unity rewrite, migration of all existing protocol and behavior. Not installed. [Source/licence](https://github.com/MirrorNetworking/Mirror). |
| Netcode for GameObjects | First-party GameObject networking and Unity transport, optional Relay/Lobby ecosystem. | Unity package license and optional services separate; rewrite existing tested backend; avoid recurring service cost. [Docs](https://docs-multiplayer.unity3d.com/netcode/current/about/). Not installed. |

Keep application networking independent of prefabs. No unnecessary third-party framework. The user can continue on local LAN/private dedicated Node room, and later deploy to self-hosted service after security/performance review.

## 5. Phases and release gates
1. **Diagnóstico — complete:** inventory and reference test logs.
2. **Fundação — native Editor validated:** versioned Unity project, isolated assemblies, packages, Editor builder, editor/CLI automation and material/import policy; Unity Personal activated with authorization; native builder and Linux player run.
3. **Migração — first slice:** authored offline Citadel FFA with all 24 choices and three rituals, C# adapter/schema, six map layouts. Native scene, physics and local casts validated. Next: connect online client and reconcile Unity-only ground/architecture with server authority, hazards/traps, remote animation/score/lobby.
4. **Arte — first pipeline:** Blender FBX roundtrip, original PBR/illustrations/19 WAVs, generator and review, CC0 pavement texture, progressive fracture kit and two concept-led architectural modules; future modular dungeon kit, asset variants and thumbnail catalog based on actual needs.
5. **Refino — first Citadel art pass delivered:** three original concept sheets, irregular ground with physical holes, 12 added pieces of cover, eight elemental VFX families, improved rig animation and first-person staff; continue concept-to-mesh fidelity, audio and user playtesting.
6. **Validação — native baseline passed, release gated:** actual Unity compilation, EditMode/PlayMode and desktop player are working. Visual comparison is documented; online parity, all six maps and 2v2 still pending. Profile GPU hardware (initial MX350 target) before release. Submit build and provenance review.

Release requires: no engine errors, deterministic test gates, real human playtest (movement/camera, spell timing and counters, audio, readable UI), parity checks with server, memory/draw calls/frame-time on actual target, complete licensing/Steam disclosure. Do not present offline scaffold as production multiplayer or Steam-ready.
