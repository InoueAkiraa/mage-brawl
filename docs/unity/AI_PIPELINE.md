# AI-first production and tool selection

## Destructible Asset Factory (required for structure destruction work)
Before changing destructible buildings, ashlar kits, Lab suite A–M, or structure net holes, read:
- `.agents/skills/destructible-asset-factory/SKILL.md`
- `docs/DESTRUCTIBLE_ASSET_FACTORY.md`
- `docs/unity/DESTRUCTION_ACCEPTANCE.md`
- Headless gates: `python3 tools/asset_factory/goal_audit_report.py` (incl. PlayMode A–M surface check) and `python3 tools/unity_pipeline/destruction_physx_gate.py`.
- PhysX: Hub Personal entitlement XML (MS Store Hub under `UnityHub_*\...\licenses\`; `.ulf` legacy). Prefer local `run_physx_gate_local.ps1` when Hub is already logged in; cloud activate via `UNITY_EMAIL`+`UNITY_PASSWORD`.
- Factory Resources PreferFactory stems: **29** (`factory_kit_layout_runtime` **0**; authored ashlar ≥0.50).

## Baseline, tooling and capability
Blender 4.3.2 Python API/background mode, Python 3.12, Pillow, Git LFS, Node 24, existing Unity CLI and the installed free .NET 10 SDK are real. The cloud has 5 CPU cores, 17 GiB RAM, 32 GiB filesystem, no GPU or VRAM, no active display initially, unrestricted outbound access. Unity 6.3 LTS 6000.3.30f1 is pinned from the official [release API](https://services.api.unity.com/unity/editor/release/v1/releases?limit=1&version=6000.3.30f1), revision 2fdaaa454674. Unity 6.3 is supported until Dec 2027 ([support](https://unity.com/releases/unity-6/support)); URP 17.3 is the matching core version. No paid services or credentials committed. A Unity Personal license is available only to eligible users/entities; verify the current [eligibility and terms](https://unity.com/products/unity-personal) and activate through Unity Hub. Do not copy a license or assume commercial eligibility. This machine is Debian 13, while Unity's officially supported Linux hosts are the versions in its system requirements; compatibility must be verified. No GPU results extrapolated from CPU.

## Operator loop (automation actually implemented)
`preflight → prepare → verify → build → inspect → editmode → playmode → player → review → correct`. The bridge verifies source hashes, derives cross-engine RGB and linear smoothness maps, converts WebP to PNG (native importer), exports every original model via Blender and reimports FBX to compare geometry, UV, material set, skeleton, bounds. The editor script creates/updates native URP renderer, post profile, S/O data, material catalog, prefabs and scene and writes inspection JSON. Every shader/asset source is versioned. Unity player review emits PNG / frame-time JSON; logs and generated assets excluded from Git. CLI executes the atomic steps, no manual click-by-click asset setup.

For a free deterministic new prop, `blender -b --factory-startup --python tools/unity_pipeline/procedural_marker.py -- <output_dir> 1.1` generates editable .blend, FBX and report. It is integrated into the Island as a noncolliding compass seal. More modular kits use existing `tools/art_pipeline/models.py` primitives (profiles, blocks, tubes, chisel), `textures.py`, `familiar.py`, and `audio.py`; Geometry Nodes useful for parametric chains, lattice and vines if baked/exported deterministically. **Use procedural for architectural props/cajados/livros/portas/cofres/potions, sculpt/generative only for organic shapes that benefit.** Game-ready gate must inspect normals, triangles, pivots/scale, UV overlap (lightmap UV2 only when baked lighting), skin weights and deformation, material/texture size, collision, LODs and GPU profiling. Not all engine gates can be decided from a mesh roundtrip.

### Editor and Blender agent integrations
| Tool | Evaluation | Decision |
|---|---|---|
| Native Unity CLI/batch `-batchmode -executeMethod`, editor scripts | Repeatable, logs, compiles, scene/material/prefab API, tests; headless cannot prove rendering. | Default. Build and inspect are implemented. |
| [Official Unity CLI / Pipeline](https://docs.unity.com/en-us/unity-cli/replace-mcp-server-unity-cli) | As of late 2026 official in-editor AI MCP deprecated in favor of Unity CLI; `unity command`/`unity eval` drive editor, `unity mcp` bridges. | Prefer official CLI/Pipeline if free for account. From licensed project install official CLI, `unity pipeline install`, `unity mcp configure --list`, select agent, `unity skill install <agent>`. Do not turn on paid AI assistant. **Installed:** Hub 4.0.2 and CLI 1.0.1, Pipeline 1.0.1 added through the official CLI, analytics opted out. MCP initialize/list handshake passed (only unity-cli-status until editor runs). Project-local config example provided; did not allow tool to relax Codex sandbox. Unity Personal was legitimately activated after user approval; native Builder and test commands now run. |
| [CoplayDev/unity-mcp](https://github.com/CoplayDev/unity-mcp) MIT | Community C# package + Python server; version 10 supports Unity 6.x, scenes/components/assets/tests. | Optional local-only, pin reviewed tag `https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.0.0`. Do not install both gateways by default. Add only after editor is operational. |
| [Blender MCP](https://github.com/ahujasid/mcp-for-blender) | Community local bridge; code MIT, some add-on distributions GPL, verify exact component/tag; external tools like asset services may use API. | Blender CLI already works without MCP, more reproducible. Optional reviewed local-only addon and stdio MCP, no remote port/public listener, no paid generations. |
| Python Blender API, geometry nodes, Inspector/profilers | Strong deterministic asset editing, Blender rendered previews, URP frame debugger, Unity Profiler. | Adopt source CLI now; native Editor and desktop-player capture executed after license activation. |

The MCP config example is opt-in. Never execute arbitrary code downloaded by an MCP without reviewing its tool/pin. Keep editor tools loopback only and scoped to this project. Use CLI for reliable CI; use editor tools for visual tasks then save authored changes to sources.

## AI 3D generation evaluation (no weights downloaded, no generations claimed)
| Tool | Geometry / texture / topology | GPU / speed/export | Commercial/legal decision |
|---|---|---|---|
| [TRELLIS.2 4B](https://github.com/microsoft/TRELLIS.2) | High fidelity structured latent geometry, detailed PBR textures; meshes still require retopo, UV/rig and performance check. | Official ≥24 GB NVIDIA VRAM, CUDA; GLB textured mesh. Generation plus postprocess variable; not benchmarked here. | Repo explicitly MIT code/model; verify linked dependency/checkpoint notices for version and input rights. Good first candidate on compatible workstation, not this CPU cloud. |
| [TRELLIS](https://github.com/microsoft/TRELLIS) | Text/image 3D structured latents, textured mesh and other representations. More postprocess/material work than .2. | Official ≥16 GB NVIDIA, CUDA, GLB. | Model and majority code MIT; inspect other component licenses. Consider lesser hardware than .2. |
| [Hunyuan3D-2.1](https://github.com/Tencent-Hunyuan/Hunyuan3D-2.1) | High-quality shape & PBR texture stages, not intrinsically game-ready. | NVIDIA CUDA, memory varies by shape/texture workflow; example geometry+texture needs roughly 29 GB per published recommendations, not measured. | **Blocked for worldwide Steam until separately cleared**: Hunyuan Community license excludes EU, UK and South Korea from territory, plus other constraints. Do not assume outputs are unconditionally worldwide; no download/import. |
| [TripoSR](https://github.com/VAST-AI-Research/TripoSR) | Very fast single-image mesh, vertex color/texture through bake option, less robust hidden geometry and topology, no native game rig/PBR. | Official default ~6 GB VRAM per image; CPU mode can be slow. OBJ/mesh, Blender postprocess/FBX. Existing Windows setup retained. | MIT includes code + pretrained weights per repo. Prefer for small controlled prototypes if actual CPU latency acceptable; no new generation this delivery. |
| [ComfyUI](https://github.com/comfyanonymous/ComfyUI) | Graph orchestrator, quality depends on underlying model and custom nodes. | Runs locally; GPU requirements inherited from checkpoint, VRAM budget; export via reviewed workflow. | GPL-3.0 tool does not automatically license its outputs; individual nodes/checkpoints and source image rights must be checked. No unreviewed workflow or paid node. |

Process for future character: original orthographic concept, approved licensed checkpoint, generate candidate, evaluate silhouette/defects, retopology with Blender, UV seams, PBR maps/bake, skin & animation after anatomy, LOD, profile in scene; record model/checkpoint SHA and prompt/input provenance. Never publish raw output just because render looks attractive. For non-humanoid familiars custom 17-bone rig is better than generic humanoid auto-rig. For humanoids Mixamo may be used **only** under Adobe's terms; no asset redistribution as stand-alone. [Steam content survey](https://partner.steamgames.com/doc/gettingstarted/contentsurvey) requires disclosure of applicable pre-generated AI content; live runtime generation not implemented. Maintain input/output rights and survey record for worldwide Steam distribution.

## Free sources — research before importing
The existing custom kit already covers architecture and character; importing a generic pack now creates asset-flip risk and unnecessary license review. Use these candidates only for a missing resource. Every actual import requires URL, version/hash, original author, license text, attribution, distribution rights, dimensions/performance and modification record in catalog. The later Citadel pass imports only the CC0 Poly Haven Stone Floor maps, after source/license and MD5 verification; see CITADEL_ART_DIRECTION.md and the asset inventory.

| Source | Best use | Rights gate |
|---|---|---|
| [Kenney](https://kenney.nl/assets), [KayKit](https://kaylousberg.itch.io/) | Modular dungeon props, UI symbols, animation reference; recolor/material/pivot adaptation. | Check the individual archive license. Many CC0, not every external hosted resource. |
| [Quaternius](https://quaternius.com/) | Rigged animations, low-poly anatomy reference, modular items. | Older packs CC0, newer packs may use [own license](https://quaternius.com/). Verify source redistribution and worldwide game use independently. |
| [Poly Haven](https://polyhaven.com/license), [ambientCG](https://ambientcg.com/index.php) | CC0 HDRI/PBR base texture/bake, stylize to same palette; 512–1024². | CC0 official, keep downloaded version/hash; don't mirror unnecessary large files. |
| [OpenGameArt](https://opengameart.org/), [itch.io](https://itch.io/game-assets/free), [Freesound](https://freesound.org/help/faq/#licenses) | Per-asset animations/ambient/impacts. | Individual CC0/CC BY license and credit; exclude NC, ND, unclear/asset pack redistribution constraints. |
| [Unity Asset Store](https://assetstore.unity.com/), [Mixamo](https://www.mixamo.com/) | Optional tools/anims and base models. | Free price ≠ CC0. Standard EULA normally prohibits redistribution as stand-alone source; restricted items or user-seat constraints require review, never place source in public repo unless permitted. |
| GitHub | MIT-compatible tools and source shaders. | Repository public ≠ permission; inspect LICENSE, shader samples, dependencies, data and weights separately. |

Existing originals use project-specific LicenseRef; no new repo LICENSE imposed. Fonts have OFL notices, MenuKit is user-supplied, keep attribution. Restricted Obssidian source must not be republished; conversion allowlist excludes it entirely. No external pack included. Git LFS is installed; use for large new editable source binaries after quota/owner review, not for reproducible outputs. Never rewrite original history to introduce LFS.

## Art direction / engine transfer
Use the original [Art Bible](../ART_BIBLE.md): warm weathered sandstone, cold slate, oxidized bronze, restrained amber/turquoise emission, purple cloth; thick octagonal silhouettes, heroic arcane architecture with believable layers, unique mineral familiars, no school vibe. Shared textures, hand-painted roughness, 1m scale, 1.8m capsule; visual fit inside cover envelope. Unity Y-up and FBX meter scale, coordinates x/y/z and yaw preserved by the server convention; check rig axis/hand visually. Preserve golden hour Citadel and separate map moods, don't global-darken everything. Screen-space pigment finish remains a permanent art feature. URP Lit materials, shared normal/smoothness, soft shadows and HDR bloom; start with renderer Forward (not HDRP). GPU-dependent VFX Graph and procedural Shader Graph variants later only when justified; custom HLSL fine for one full-screen pass. Aim readability and impact: visual anticipation, flight shape, element color, confirm impact/particles/audio, physical response, recovery. No fake damage.

### Regeneração localizada de um biome
Depois de `prepare` completo, `python tools/unity_pipeline/pipeline.py refresh_volcano` executa a mesma receita de modelagem e materiais do Vulcão em staging separado (21 saídas). Verifica o lock das fontes CC0 e os hashes dos scripts antes/depois; a associação de arquivos ao catálogo não pode mudar nesta operação. Regenera somente o grupo e os dois catálogos, verifica toda a biblioteca e preserva a configuração de importação/GUI. Use `prepare` completo ao introduzir/remover recursos. Em seguida, `build` atualiza os prefabs reais e `player` gera o executável. O ganho é reduzir iterações artísticas sem editar caches ou prefabs ignorados à mão.

### Validação física independente da arte

O comando `inspect` agora registra `terrainFingerprint` por arena: hash determinístico dos buffers de posições e índices dos MeshColliders de terreno/terraços, com a flag de reforço dos setores. Capture a inspeção do prefab anterior antes de regenerar e compare as seis impressões depois do build; mudanças deliberadas de física exigem revisão própria, enquanto uma alteração de cantaria/vegetação deve deixá-las iguais. `visualSlabs` registra células da tesselação visual (na Floresta algumas são solo, não pedras). O modo `traps-camera` executa o disparo neutro real e registra três frames de contato em primeira pessoa; não use um quadro sem combate como prova de legibilidade de impacto.

## Iteração incremental e perfil nativo

O ponto de entrada para a rotina de desenvolvimento é `tools/unity_pipeline/dev.py` (a partir da raiz). Ele usa hashes de conteúdo dos inputs versionados e dos novos arquivos locais, valida o catálogo gerado, conserva um cache **local** em `art-review/dev-cache.json` e reconstrói somente as etapas necessárias. Não versionar o cache, Baked, Generated, Library ou executáveis.

| Tarefa | Comando |
|---|---|
| Ver o que está atualizado | `python tools/unity_pipeline/dev.py status` |
| Preparar biblioteca e reconstruir fundação se necessário | `python tools/unity_pipeline/dev.py sync` |
| Produzir executável desktop atualizado | `python tools/unity_pipeline/dev.py build` |
| Core, API C#, EditMode e PlayMode | `python tools/unity_pipeline/dev.py test` |
| Preview rápido (960×540, 20 frames) | `python tools/unity_pipeline/dev.py preview --arena forest --mode forest-path` |
| Preview de um perfil | `python tools/unity_pipeline/dev.py preview --arena traps --quality potato` |
| Perfil comparável, três qualidades | `python tools/unity_pipeline/dev.py profile --arena island --arena forest --arena sky --arena traps --out art-review/performance-pass` |

Use `--force-prepare`, `--force-foundation` ou `--force-player` para invalidar a etapa correspondente. `--reuse-prepared` adota explicitamente uma biblioteca já existente, após verificação SHA-256 dos originais/derivados, quando o cache foi perdido; por padrão uma receita nova passa pela preparação completa. Mudanças de scripts, shaders, settings ou catálogo invalidam a fundação conservadoramente; a próxima repetição sem mudanças reutiliza o player. Os perfis aceitam `--frames`, `--width`, `--height`, `--mode`, `--quality` e `--glcore`. Em Linux sem desktop, o script usa Xvfb se estiver disponível (ou `XVFB=/caminho/para/Xvfb`), nunca simula a renderização. Verifique o dispositivo registrado no JSON, pois um contexto GL de software não mede uma GPU de jogo.

`BRAWL_BUILD_PATH` altera a saída; `BRAWL_BUILD_COMPRESSION=none|lz4|lz4hc` altera a compressão (LZ4HC é o padrão). Cada build gera `art-review/unity-migration/native-build-report.json`. A captura `--profile` inclui contadores nativos disponíveis, tempos de inicialização, orçamento de apresentação e frame timing; contadores não suportados são explicitamente listados, não preenchidos com zeros. Consulte [PERFORMANCE.md](PERFORMANCE.md) e a ferramenta `performance_report.py` para a comparação auditável.

A comparação incremental de dois checkpoints de profiling pode ser gerada sem montar planilhas manualmente:

```bash
python tools/unity_pipeline/review_comparison.py \
  --before art-review/performance-pass \
  --after art-review/performance-pass-2 \
  --out art-review/performance-diff.json \
  --gallery art-review/performance-diff.webp
```

O relatório só compara contadores comuns e casos equivalentes (dispositivo, resolução, câmera, modo e número de frames); novos casos mantêm a indicação de ausência de baseline.

### Profiling de carga real e variantes de build

```bash
# Comparar o caminho antigo e novo, mesmo executável e workload de combate
python tools/unity_pipeline/dev.py profile --mode stress --arena island --quality high --out art-review/stress-indexed
python tools/unity_pipeline/dev.py profile --mode stress --arena island --quality high --legacy-physics --out art-review/stress-linear
# Isolar batching de sombra e retenção de CPU (não são opções de estética)
python tools/unity_pipeline/dev.py profile --arena island --quality high --original-shadows --out art-review/original-shadows
python tools/unity_pipeline/dev.py profile --arena island --quality high --retain-visual-cpu --out art-review/retain-cpu
# Player com instrumentação de desenvolvimento ou player de iteração LZ4
python tools/unity_pipeline/dev.py profile --development --mode stress --arena island --quality high
python tools/unity_pipeline/dev.py preview --fast-build --arena traps --quality potato
```

O modo stress não usa `Time.captureFramerate`: coleta tempos reais durante oito segundos de simulação por padrão (use `--stress-seconds` para ajustar entre 4–30). Os casts e impactos aceitos são registrados, assim como a duração em ticks; compare operações/tick quando a duração variar pela cadência de renderização. `--development` e `--fast-build` geram players separados em `Builds/Development` e `Builds/Iteration`, LZ4 por padrão, sem sobrescrever o player de release LZ4HC. O cache v2 conserva um relatório de todos os arquivos por configuração de build e hash, permitindo alternar entre as versões sem reconstruí-las. O build de desenvolvimento serve para diagnóstico e não deve ser distribuído como release ou comparado diretamente a ele.

### Edição rápida do observatório e ilhas da Cidadela

`pipeline.py refresh_citadel_hero` usa o mesmo gerador do preparo completo, mas reconstrói somente as onze entradas já existentes de `hero_observatory.py` / `citadel_monuments.py`. O catálogo continua com a mesma quantidade de assets; verifica todos os SHA-256 e dependências antes de considerar o grupo preparado. Em seguida, `dev.py build --reuse-prepared --fast-build` gera o player incremental LZ4. Os modos reais `citadel-crown` e `citadel-district` isolam os novos modelos no contexto do cenário; `review_citadel_districts.py` constrói as pranchas e relatório a partir de capturas verificadas.

### Incremental: Ruínas Celestes

`python tools/unity_pipeline/pipeline.py refresh_sky_geometry` regenera e verifica apenas os onze FBX da família Céu, com a mesma receita do preparo integral, preservando a identidade do catálogo. Modos nativos `sky-district`, `sky-drain` e `light-study` permitem revisar geometria distante, conexão da água e origem da luz. Consulte [Sky districts](SKY_DISTRICTS.md) e [luz celeste](CELESTIAL_LIGHTING.md).

### Revisão de fenômenos ao vivo

`python tools/unity_pipeline/review_live_events.py capture --glcore` executa as três variantes de gráficos e seis fases por evento implementado, com display virtual real quando necessário. `report` valida arquivos nativos, perfil, restauração e inspeção dos seis prefabs, e compõe galerias. Opções `--quality`, `--mode`, `--width`, `--height`, `--frames` permitem um piloto curto do player Iteration. [Escopo e comandos](LIVE_SKY_EVENTS.md).

A mesma ferramenta aceita `--arena island` para os três eventos da Cidadela, escolhe automaticamente o relatório de inspeção anterior como baseline e valida o céu temporário, deslocamento das dez ilhas, quatro variantes e inspeção de artefatos (incluindo três imagens extras por preset). [Revisão da Cidadela](LIVE_CITADEL_EVENTS.md).

### Revisão de fenômenos em matriz

`review_phenomena.py --events --rituals --classic --frames 8 --width 960 --height 540` executa um player nativo em série por arena, acontecimento, preset e ult. Reuso exige que JSON/imagens atendam aos gates **e** que o hash SHA-256 do executável, arquivo de dados e assemblies Core/Runtime coincida com a prova anterior. Falhas individuais são registradas sem impedir as outras combinações, e `--force` recaptura a seleção. `--arena`, `--quality`, `--ritual-arena`, `--citadel-all`, `--stop-on-failure` permitem ciclos menores. `review_live_events.py report`, `review_rituals.py report` e `review_festival.py` geram galerias e relatórios a partir das fases reais, não de renders offline. Em software llvmpipe, limitar a amostra para revisão rápida não equivale a medir percentis robustos de hardware físico.

Após a matriz, `review_phenomena_index.py` agrega as medições e a cobertura dos checkpoints, preservando a resolução distinta das capturas anteriores. `review_rituals_world.py` valida a rodada extra em Alto das três ults nas seis arenas, com o mesmo fingerprint. O índice não substitui inspeção visual nem profiling em GPU física.

### Revisão de anomalias opt-in e contexto

`python tools/unity_pipeline/review_chaos.py capture` percorre os seis mapas, três presets e dois equipamentos fictícios no player real. Use `--arena`, `--variant`, `--quality` para um piloto. A prova por combinação inclui hash do player/assemblies, inspeção, ação aceita/pose, dano real e retorno da conjuração; `report` valida todas as 36 e gera galerias de fases e presets. O modo nativo `lobby-chaos` captura o seletor ligado, distinto de `lobby` desligado.

`review_context_refinement.py capture --phase before/after` faz pares reais de 1280×720 (20 frames) nos três presets, incluindo vista ampla e fonte celeste em Alto. Não usar a ação before com um player que já contém a alteração. `report` verifica os fingerprints e os pares físicos, direção da luz e metadados de build antes de montar as pranchas.

### Catálogo global ampliado

`review_chaos_switch.py capture` revisa as duas direções de seleção, ataques aceitos e origem óptica real dos modelos fictícios, sem alterar o resultado da autoridade. `review_chaos_world.py capture` percorre a permutação do grimório e a troca de posições: congela apenas o relógio do ensaio, usa atores/colisores reais, prova conjuração durante e depois e registra os estados. Cada matriz tem seis arenas × duas variantes × três presets. Ambas exigem o mesmo fingerprint real e `report` produz as galerias e os JSONs.

### Revisão nativa do grimório e HUD

Os comandos review_grimoire.py, review_hud_matrix.py, review_hud_phenomena.py, review_grimoire_arenas.py e review_grimoire_performance.py produzem provas nativas e medições reais vinculadas a fingerprint/hash. O helper de foco opera somente em Xvfb privado criado por dev.py. [Checkpoint, comandos e dados](GRIMOIRE_HUD.md). Não executar matrizes gráficas em paralelo.
