# Brawl Arcano — Unity 6 LTS Foundation

**Experimental migration, independent of the production Godot client.**
Unity 6.3 LTS `6000.3.30f1` · URP 17.3 · C# · Input System · Blender · existing Colyseus 0.18 room.

This directory is the authored Unity project. The current Godot game in `client/`, its balance/map JSON and `server/` are the functional reference. No files are moved or removed. Unity Editor 6.3.30f1, Hub 4.0.2 and official CLI 1.0.1 are already installed in the current Cloud; Unity Personal was activated in Cloud with the user’s permission; native Unity tests and a Linux desktop player were built and rendered. The playable target is an **offline FFA training match in any of the six selectable arenas** with four familiars, a pre-match grimoire (24 spells / 8 families / 3 presets), ring-outs, progressive destructible masonry, physical holes in uneven stone terrain, concept-led observatory, animated crystal crown, mineral paving and sector-clipped ritual inlays, four physically walkable terrace steps, a curated CC0 environment library, an original monumental observatory with four staged central buttresses, two sculpted guardians, continuous rock strata, a new sculpted first-person crystal staff, a glacial sanctuary and eroded alpine massifs with two detail levels, a volcanic temple with two physically supported colonnades, stratified basalt and animated molten flow, a woodland temple with two destructible ancient oaks, physical arches and grouped CC0-derived grove models, suspended sandstone ruins with moving physical islands, sector-owned walkable gate stairs and animated bronze winches, hanging ivy, animated water and depth-clipped volumetric clouds with ritual weather, a monumental gothic sanctuary with destructible braziers and distinct authority-driven warnings for all eight obelisks, eight distinct volumetric elemental VFX families, 24 spell variants, a native glacial wall model, and three map-changing ritual skies/weather. Unity online **transport** is implemented separately, but the online presentation/room flow is not connected to this training scene yet.

## Start locally

Install Unity Hub and **Unity 6.3 LTS 6000.3.30f1** (desktop target module for your platform), and activate an eligible Unity license. Install [Blender](https://www.blender.org/download/) 4.3+ and Python 3.11+ with Pillow and NumPy (pinned in the requirements). From the repository root:

```sh
python3 -m venv tools/unity_pipeline/.venv
# macOS/Linux:
source tools/unity_pipeline/.venv/bin/activate
python -m pip install -r tools/unity_pipeline/requirements.txt
# For macOS if necessary:
export BLENDER="/Applications/Blender.app/Contents/MacOS/Blender"
python tools/unity_pipeline/pipeline.py bootstrap
```

On Windows activate with `tools\unity_pipeline\.venv\Scripts\Activate.ps1` and optionally set `$env:BLENDER` / `$env:UNITY_EDITOR`. If Unity is not detected, point `UNITY_EDITOR` at its executable (Mac: `/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app/Contents/MacOS/Unity`).

`bootstrap` verifies source hashes, converts original GLBs into native FBX (including the rig), stages the PBR textures, CC0 weathered paving, portraits, audio and data, and produces damage-stage and original concept-based architecture modules, then Unity creates URP settings, ScriptableObjects, 6 arena prefabs, familiar prefab and the training scene. It is repeatable without repeating manual editor work. Open `unity/` via Hub; open `Assets/BrawlArcano/Baked/Scenes/Training.unity` and press Play. When prompted, enable the new Input System and restart the Editor. Alternatively use **Brawl Arcano → Build Foundation** after `prepare`.

> Generated and Baked are reproducible outputs, not source. Do not edit Baked prefabs as your only record of a change. Edit catalog data or builder / authored assets, and regenerate. The initial checkout doesn't contain a baked scene pretending to have been saved by an unavailable engine.

## Training controls

WASD, mouse look, hold LMB to cast, 1–8 / Q/E / mouse wheel to select, Space to jump, Shift to dash, R to perform the equipped ritual after three credited enemy eliminations, Tab for score, G to open a panel / return to the grimoire, Esc to release the mouse. Match: 180 seconds or 10 kills. The prototype's bots, hit rules, movement and effects use the same data as the reference. Select the arena with the arrows in the grimoire. All six arenas have physical destructible sectors and distinctive terrain art. The precisely clipped volcanic lava and sanctuary obelisks now resolve their canonical hazards in the offline authority; the online presentation remains parity work.

## Automation

```sh
python tools/unity_pipeline/pipeline.py preflight
python tools/unity_pipeline/pipeline.py prepare
python tools/unity_pipeline/pipeline.py verify
python tools/unity_pipeline/pipeline.py coretest     # .NET 10, actual C# pure gameplay tests
python tools/unity_pipeline/pipeline.py syntax       # Roslyn syntax check, not engine compilation
python tools/unity_pipeline/pipeline.py reference_compile # real Unity DLL references (requires installed SDK/editor and restored network test)
python tools/unity_pipeline/pipeline.py schema       # verifies generated C# schema matches server
python tools/unity_pipeline/pipeline.py networktest  # actual Node room and two .NET SDK clients
python tools/unity_pipeline/pipeline.py build        # requires licensed Unity
python tools/unity_pipeline/pipeline.py inspect
python tools/unity_pipeline/pipeline.py editmode
python tools/unity_pipeline/pipeline.py playmode
python tools/unity_pipeline/pipeline.py player
```

Run the generated desktop player with `--review=lobby --capture=/absolute/path/lobby.png` or `--review=combat --capture=/absolute/path/combat.png`. Citadel-specific review modes `--review=composition`, `--review=ground-detail`, `--review=edge` and `--review=edge-glyph` show the playable approach, paving and technical cliff view; see [monument production](../docs/unity/CITADEL_MONUMENTS.md). Glacier-specific review modes `--review=glacier-bridge`, `--review=glacier-edge` and `--review=glacier-break` verify passage, ice strata and physical damage. Other deterministic review modes are `--review=reference` (close view without HUD), `--review=overview`, `--review=destruction`, `--review=impact-fire` and `--review=impact-gravity` and `--review=elements` (eight confirmed elemental casts). `--review=spellbook` captures 24 confirmed spells and `--review=rituals` captures warning, impact, and world weather for all three rituals. Use `--review=trap --arena=traps` for the neutral ice nova. `python tools/unity_pipeline/review_magic.py --glcore` runs these graphical reviews and writes the real contact sheets. The fixed review clock is not a performance benchmark. Use `--arena=forest`, `--arena=sky`, `--arena=glacier`, `--arena=volcano`, `--arena=traps` or `--arena=island`. Element/destruction closeups currently use the Citadel technical target. `python tools/unity_pipeline/review_arenas.py --mode reference --mode overview` automates real capture for the six maps. They use the real generated scene/confirmed local impact path and record a PNG and JSON frame-time report. The development destruction review deliberately applies damage via the training authority; it is not an edited screenshot. Do not use `-nographics` for screenshots. Unity test XML, logs and reports are under `art-review/unity-migration/`.

## Source map

- `Core/`: engine-independent balance/arena/elemental logic, same C# compiled by the CLI tests.
- `Data/`: typed ScriptableObjects and canonical spell data.
- `Gameplay/`, `Player/`, `Magic/`, `World/`: training authority, CharacterController, Input System, original rig, collision, projectile sweep, temporary cover, reactions and rituals.
- `UI/`, `Art/`, `VFX/`: original brand/illustrations/fonts, URP art catalog and permanent pigment shader, spell presentation and spatial audio pool.
- `Networking/`: generated Colyseus schema 5.0.52 and actual SDK 0.18.11 adapter; no fake local network.
- `Editor/`, `Tests/`: native import and scene/prefab authoring, validation, build, EditMode/PlayMode tests.
- `../tools/unity_pipeline/`: headless asset preparation, roundtrip validation, procedural marker, Blender render, test runners.

[Migration diagnosis and roadmap](../docs/unity/MIGRATION.md) · [Tools / licenses](../docs/unity/AI_PIPELINE.md) · [CC0 environment library / kitbash](../docs/unity/ENVIRONMENT_LIBRARY.md) · [Citadel concept and art direction](../docs/unity/CITADEL_ART_DIRECTION.md) · [Hero observatory and real elemental captures](../docs/unity/HERO_OBSERVATORY.md) · [New forest/sky production library](../docs/unity/BIOME_ART.md) · [Glacier, volcano and sanctuary art/authority](../docs/unity/EXTREME_BIOMES.md) · [Spell and ritual VFX](../docs/unity/SPELL_VFX.md) · [Elemental trajectories and surface reactions](../docs/unity/ELEMENTAL_SURFACES.md) · [Citadel monumental architecture and comparison](../docs/unity/CITADEL_MONUMENTS.md) · [Citadel relief, weathered stone and minerals](../docs/unity/CITADEL_RELIEF.md) · [Glacier alpine terrain, original ice architecture and review](../docs/unity/GLACIER_ALPINE.md) · [Volcanic crust and geological relief](../docs/unity/VOLCANIC_CRUST.md) · [Sanctuary masonry, floor scale and impact visibility](../docs/unity/SANCTUARY_DEPTH.md) · [Six-arena fidelity rubric](../docs/unity/FIDELITY_TARGETS.md) · [Validation evidence](../docs/unity/VALIDATION.md) · [Asset inventory](../docs/unity/asset_inventory.json)

### Iluminação integrada
[Perfis por arena, reflexos, SSAO, perspectiva aérea e comparação nativa](../docs/unity/INTEGRATED_LIGHTING.md). O acabamento pigmentado permanece permanente; a iluminação segue a arena e o clima ritual.

### Floresta orgânica
[Trilhas, materiais CC0, raízes físicas, degraus e dossel](../docs/unity/FOREST_ORGANIC.md). As fontes de material 1k, gerador, shader e revisão real estão no repositório.

### Ruínas no Céu — volume e mecanismos
[Mar de nuvens tridimensional, arenito CC0, novas ruínas e guinchos físicos](../docs/unity/SKY_VOLUMETRIC.md). A atmosfera volumétrica é parte da identidade da arena, não uma opção estética a desabilitar. As escadas e os mecanismos respondem à destruição dos setores e estruturas reais.

### Familiar e cajado astrolábio
[Adaptação do Wizard Creation CC0, cabeça não humana, 22 ossos e física de ragdoll](../docs/unity/FAMILIAR_PRODUCTION.md). O Goblin CC0 está guardado como fonte futura para inimigos, não como avatar jogável.

### Primeira pessoa e HUD
[Relicário do Guardião — cajado artesanal, mão articulada, câmera e instrumentos](../docs/unity/FIRST_PERSON_PRODUCTION.md). A nova peça usa dois scans CC0, uma ótica de cristal própria, gestos confirmados por autoridade. O HUD reflete estado real, e o acabamento pictórico permanente é aplicado uma vez à composição final.

### Performance e fluxo incremental

No grimório e no menu de pausa, escolha **Batata**, **Médio** ou **Alto**. A escolha é salva no dispositivo; Alto é o padrão. O acabamento pigmentado, a atmosfera, os telegráficos e as colisões continuam em todos os perfis. A qualidade controla resolução interna, sombras, mipmaps e orçamento cosmético — não o gameplay.

A partir da raiz do repositório:

```bash
python tools/unity_pipeline/dev.py build
python tools/unity_pipeline/dev.py test
python tools/unity_pipeline/dev.py preview --arena forest --quality medium
python tools/unity_pipeline/dev.py profile --arena island --arena forest --arena sky --arena traps
```

[Dados de performance, capturas e critérios de validação](../docs/unity/PERFORMANCE.md) · [Cache incremental e automação](../docs/unity/AI_PIPELINE.md#iteração-incremental-e-perfil-nativo)


### Cidadela — coroa e cidade exterior

[Produção dos modelos, preservação física e comparações nativas com a concept](../docs/unity/CITADEL_DISTRICTS.md) · [Revisão de perto da coroa](../docs/unity/media/citadel-districts-citadel-crown.webp). Os dez distritos distantes têm três massas/arquiteturas distintas; as galerias exteriores pertencem aos seus setores destrutíveis. O acabamento artístico e o orçamento dos três perfis continuam ativos.

### Ruínas Celestes e luz coerente

[Escarpas, distritos, cascatas e travessia real](../docs/unity/SKY_DISTRICTS.md) · [Auditoria do céu e da direção de sombra](../docs/unity/CELESTIAL_LIGHTING.md) · [Diagnóstico das ults e direção de produção dos eventos ao vivo](../docs/unity/LIVE_EVENTS_DESIGN.md). Os [três eventos das Ruínas Celestes](../docs/unity/LIVE_SKY_EVENTS.md), os [três da Cidadela](../docs/unity/LIVE_CITADEL_EVENTS.md) e os [doze das quatro outras arenas](../docs/unity/WORLD_PHENOMENA.md) estão integrados ao duelo local: **18/18**, três por arena. Na [Feira v2](../docs/unity/FESTIVAL_V2.md), I / D-pad acima inspeciona oito artefatos em duas famílias, sem interferir na conjuração. As [três ults refinadas](../docs/unity/ULTIMATES_V2.md) transformam a atmosfera e a arena durante sua antecipação e clímax, com efeitos reais e restauração. [Índice de testes, capturas e métricas](../docs/unity/PHENOMENA_VALIDATION.md).

### Anomalias opcionais e profundidade ambiental

Ative **ANOMALIAS DE CAOS** no grimório para permitir surpresas globais aleatórias no duelo normal; a opção começa desligada. O catálogo sorteia uma de três assinaturas: Curto-circuito da Realidade, Grimório Embaralhado e Troca de Destinos. No Curto-circuito, **1/2, Q/E ou roda** alternam aparatos fictícios, mouse esquerdo executa a ação virtual temporária e **I** / D-pad acima inspeciona. A conjuração normal retorna após a fase ativa. [Regras, arte, capturas e medições](../docs/unity/CHAOS_EXPANSION.md) · [Geleira e Santuário](../docs/unity/CONTEXT_REFINEMENT.md).

### Grimório físico e HUD de combate

O lobby é uma encadernação 3D real com folha curva. Capítulos Duelo, Magias, Rituais e Ajustes; mouse, PageUp/PageDown e Tab/Shift+Tab para navegar. No combate, instrumentos e avisos usam o estado real; G abre pausa. [Checkpoint com provas nativas e comparação](../docs/unity/GRIMOIRE_HUD.md). O checkpoint contém oito dos doze fluxos de aspectos/presets; os quatro restantes foram interrompidos a pedido do colaborador.
