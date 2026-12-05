# Validação da migração — evidência real e limites

Data: 04/12/2026. Referência Godot: `403b3dc`. A branch de migração não modifica `client/` nem `server/`.

## Resultados executados (não simulados)

| Gate | Estado | Evidência |
|---|---|---|
| Godot e servidor originais | ✅ PASS | Godot 4.7.2: ART, EXTENDED ART, MENU KIT, LIVING ARENA, COMBAT RITUAL regressions — zero falhas; validação 87 assets originais e 24 pinturas. TypeScript typecheck, combat-balance, smoke FFA/2v2/hazards e ritual-network passaram. |
| Ponte de assets Blender | ✅ PASS | 43 GLB importados, exportados FBX e reimportados, geometria/tris e materiais correspondentes. Normais/UV finitas, sem triângulos degenerados detectados. Familiar: 6.984 tri, 17 ossos, 7.770 vértices de skin examinados, nenhum sem peso. Objeto extra de exibição de ossos do Blender foi detectado e removido da exportação. |
| Catálogo Unity | ✅ PASS | 156 entradas derivadas verificadas por SHA-256: 54 modelos (43 reaproveitados, 8 versões de alvenaria, 2 módulos novos e selo procedural), 36 texturas, 19 áudios, 24 pinturas, 4 adornos de HUD, 2 pinturas de grimório, 4 arquivos de fonte/avisos, 6 de marca, 7 JSON. Sem pacote restrito. |
| Novo recurso procedural | ✅ PASS | Selo de spawn 784 tri, 2,2 m de diâmetro, 1,9 cm de altura, UV, bronze e runas; .blend editável e FBX realmente gerados. Reimportado/renderizado no Blender. Não é collider. |
| Novas estruturas e estágios | ✅ PASS | Dez FBX novos/derivados, quatro grupos de dano por peça, reimport Blender com UV, normais finitas, materiais e número de triângulos preservados; zero triângulos degenerados em todos os 10. Portal novo e ala de muralha modelados por Python/Blender a partir da prancha; corrigida uma face degenerada detectada na revisão do portal. |
| C# Core | ✅ PASS | .NET 10.0.404 compilou/reexecutou **241 asserções**: todas as arenas, floor/box/cyl, plataforma móvel, slots/presets, mana/recarga global, queimadura, molhado/raio, congelamento, vapor, cura, escudo, imunidade, ring-out/ritual state. Corrigida premissa incorreta de quatro spawns para a Geleira (seis) e tick de dano de 0,5 s. |
| C# API real da Unity | ✅ PASS | Roslyn compilou 6 assemblies (Core, Runtime, Editor, Networking, EditMode e PlayMode) contra **DLLs oficiais da versão 6000.3.30f1 instalada**, referências da template URP oficial, .NET Standard 2.1 e Colyseus 0.18.11. Valida C# e resolução de tipos/APIs; não é import de assets, execução da engine nem compilação de shader. |
| Schema do servidor | ✅ PASS | Codegen 5.0.52 / TypeScript 6.0.3 isolado: 7 classes C# iguais ao contrato do TS (whitespace normalizado). TS7 do servidor não oferece API do compilador JSON/codegen; servidor não alterado. |
| Conexão multiplayer real | ✅ PASS | Dois clientes .NET com as mesmas classes de transporte do Unity, sala Node real, parede replicada, projétil bloqueado, fogo derreteu, fase de partida, água molhou, 3 ring-outs creditados, marcas do ritual e multiplicador da gravidade em ambos, 4 jogadores com bots em outra sala. Último ensaio: 429 patches / 6 impactos (variável por timing). Não equivale a cliente Unity online completo. |
| Instalação Unity | ✅ PASS | Editor 6000.3.30f1 baixado do CDN oficial (4,56 GB; MD5 conferido com API de release), extraído (~8,3 GiB); `Unity -version` devolveu 6000.3.30f1. Hub 4.0.2 instalado de DEB oficial (SHA256 conferido), CLI 1.0.1 executa. |
| Infraestrutura AI-first | ✅ PASS parcial | CLI oficial adicionou `com.unity.pipeline` 1.0.1 ao manifesto. MCP stdio respondeu `initialize`, `tools/list` retornou `unity-cli-status` (sem Editor aberto). Analytics opt-out. Configuração opcional por projeto. |
| Unity Editor batch | ✅ PASS | Unity Personal ativada legitimamente após autorização. Corrigida a dependência UnityWebRequestModule do SDK; Editor real gera e inspeciona 6 arenas, 202 estruturas (190 originais + 12 locais), 54 modelos, 120 setores (20 reforçados), 53 estruturas de estágios e rig de 17 ossos. |
| Unity EditMode/PlayMode | ✅ PASS | 3 testes EditMode e 3 PlayMode nativos. Teste de campo amostra 177 posições com piso íntegro, variação de altura física >1,1 m, valida perda gradual de alvenaria/altura/colisão, buraco real e queda de CharacterController, proteção de spawns e restauração. Todos os oito elementos realizam cast, impacto confirmado e geram sua assinatura visual. Campo gravitacional persistente verificado. |
| Unity runtime e revisão visual | ✅ PASS parcial | Player Linux real e capturas OpenGLCore 1280×720 no display virtual privado do Cloud. Sem GPU dedicada; desempenho medido via llvmpipe software não representa o hardware alvo. Áudio não pôde ser ouvido no ambiente sem dispositivo de saída; logs indicaram fallback de FMOD. |

### Evidência visual de assets — Blender Cycles CPU, export FBX reimportado

| Familiar original (rig preservado) | Torre original | Selo novo (procedural) |
|---|---|---|
| ![Familiar](media/familiar-blender.webp) | ![Torre](media/tower-blender.webp) | ![Selo](media/spawn_marker-blender.webp) |

Os três modelos foram renderizados e inspecionados visualmente. Não são renders da Unity ou screenshots de jogo. Materiais nomeados e mapas originais reconectados no estúdio para conferência; as capturas Unity da seção seguinte são a avaliação independente dentro da engine.

## Evidência visual real — Cidadela em Unity (player Linux)

**Não são as pranchas de concept art.** Estas imagens foram capturadas do executável compilado a partir da cena Training, 1280×720, OpenGLCore, Xvfb privado/llvmpipe. Foram passadas por revisão visual e a segunda iteração do chão substituiu o padrão de quadrícula da primeira por placas poligonais irregulares, relevo, juntas e estratos. As imagens de arte continuam sendo o alvo máximo de qualidade ([prancha de chão](../reference/citadel-ground-production-sheet.png)).

| Vista geral | Primeira pessoa |
|---|---|
| ![Arena real](media/citadel-runtime-overview.webp) | ![Piso e cajado reais](media/citadel-runtime-combat.webp) |

| Colapso real demonstrado pela autoridade de treino | Impacto de fogo confirmado |
|---|---|
| ![Destruição](media/citadel-runtime-destruction.webp) | ![Fogo](media/citadel-runtime-impact-fire.webp) |

![Gravidade persistente após impacto confirmado](media/citadel-runtime-impact-gravity.webp)

A revisão de destruição injeta dano via a mesma autoridade local (não edita a imagem), o restante usa a cena real. A captura de gravidade conjura o feitiço pelo harness enquanto o slot padrão do HUD continua selecionado; o evento de impacto confirma o ID do feitiço. Testes PlayMode exercitam o caminho de cast das oito famílias; nenhum screenshot finge provar todos os 24 feitiços individuais.

- Executável Linux compilado: 157.445.876 bytes (não versionado).
- 90 frames por modo, relatórios [JSON](media/citadel-runtime-report.json): mediana overview 151,2 ms, primeira pessoa 179,5 ms, colapso 156,4 ms, fogo 169,7 ms, gravidade 172,2 ms. CPU em software, portanto **não são FPS-alvo**. A geometria e iluminação ficaram mais custosas que a primeira base nesse backend; revisar draw calls, sombras e GPU no hardware-alvo antes de liberar.
- Arte ainda não final: referência exige maior monumentalidade, transições detalhadas de escadas/terraços, vegetação e silhueta geológica mais orgânicas. A primeira implementação entrega estrutura, textura, inclinação e destruição reais, não fidelidade completa à pintura. Iluminação por mapa permanece configurável por atmosfera. Multiplayer autoritativo e refinamento dos outros cinco mapas ainda pendentes.

## Reproduzir

Na raiz:
```sh
python3 tools/art_pipeline/pipeline.py validate
python3 tools/art_pipeline/pipeline.py check-game
npm --prefix server test
python3 tools/unity_pipeline/pipeline.py prepare
python3 tools/unity_pipeline/pipeline.py verify
python3 tools/unity_pipeline/pipeline.py coretest
python3 tools/unity_pipeline/pipeline.py schema
python3 tools/unity_pipeline/pipeline.py networktest
python3 tools/unity_pipeline/pipeline.py syntax
python3 tools/unity_pipeline/pipeline.py reference_compile
```
Os logs completos da sessão ficaram em `art-review/unity-migration/`. Arquivos derivados gerados ficam em `unity/Assets/BrawlArcano/Generated/` e não são duplicados no Git. O inventário versionado guarda origem, SHA da fonte, licença, métricas e caminho de saída.

## Ativação e execução da Unity na nuvem
Editor instalado: `~/Unity/Hub/Editor/6000.3.30f1/Editor/Unity`
Unity Hub: `~/.local/bin/unityhub` · CLI: `~/.local/bin/unity`

A licença Unity Personal foi ativada após autorização do usuário nesta máquina, usando o CLI oficial e o armazenamento seguro de sessão. Nenhum segredo ou licença foi versionado. Em outra máquina, faça login oficial e ative uma licença elegível no Hub/CLI. Para reproduzir após a ativação:

```sh
python3 tools/unity_pipeline/pipeline.py build
python3 tools/unity_pipeline/pipeline.py inspect
python3 tools/unity_pipeline/pipeline.py editmode
python3 tools/unity_pipeline/pipeline.py playmode
python3 tools/unity_pipeline/pipeline.py player
```

Abra o Editor, reinicie se o Input System exigir, e capture o lobby e combate via executável com `--review=lobby --capture=/path/lobby.png` / `--review=combat --capture=/path/combat.png`, sem `-nographics`. Revise controles, física, rig/FBX orientation/hand socket, HUD e clima de cada mapa. Se o teste falhar, corrija e reexecute; não promova a branch por causa de uma compilação isolada. Compare com `client/tests/visual_review.tscn` e partida Godot real; teste desempenho no hardware alvo e faça playtest. Migração integral e release Steam somente após essas etapas e ligação da apresentação multiplayer/6 arenas.

## Critérios de aceite de próxima etapa
- Editor gera/inspeciona os seis prefabs, 190 estruturas canônicas + 12 locais e o familiar; PlayMode efetivamente reproduz física e callbacks.
- Treino offline da Cidadela: grimoire/presets corretos, pelo menos um cast de cada tipo, dano e destruição verdadeira, gelo bloqueia e fogo derrete, respawn, vitória e rituais visíveis; comparar efeitos com originais.
- Multiplayer: apresentação sincronizada, movimentação local, interpolação remota, reconexão/saída, erro do servidor, FFA/2v2; dois clientes Unity e combinação Godot+Unity para o mesmo servidor.
- Mapas especiais: lava, obeliscos, plataformas, fricção, spawns, céu e perfis; catálogo de regras único.
- Medidas de frame time mediano/p90/p99, draws, triângulos, memória em Unity Profiler; perfil normal/econômico, hardware real. No Cloud sem GPU, não há comparação de FPS válida.

## Atualização — biblioteca externa e segunda passagem da Cidadela

A seção anterior documenta a primeira passagem e suas capturas históricas. A [segunda passagem](ENVIRONMENT_LIBRARY.md) importou e converteu a biblioteca CC0, gerou o pedestal navegável e substituiu o painel arqueado fechado por arcos curvos abertos, após comparação visual real. Novo inventário: 270 entradas (112 modelos, 92 texturas); 58 FBX de biblioteca reimportados e validados no Blender, zero degenerações; 120 setores (28 reforçados, 92 destrutíveis), 240 colocações de biblioteca, quatro colliders de degraus.

- Unity 6000.3.30f1: Builder, inspeção, 3/3 EditMode, 4/4 PlayMode, build Linux nativo (196.879.220 bytes).
- Núcleo C#: 241 asserções aprovadas.
- Capturas reais 1280×720 e comparação: [ver galeria e relatório atual](ENVIRONMENT_LIBRARY.md#revisão-real-da-segunda-passagem).
- Software llvmpipe, sem GPU dedicada; não extrapolar FPS-alvo. Áudio e multiplayer final continuam pendências de validação.

## Atualização — terceira passagem da Cidadela

A [terceira passagem](HERO_OBSERVATORY.md) substituiu o observatório por uma fachada autoral com cantaria, cristais, lanterna, rosácea e coroa móvel; adicionou materiais minerais PBR e quatro compassos integrados ao mesmo mesh de destruição. Blender: 29.332 + 2.476 triângulos nesses dois FBX, reimportação validada. Inventário atualizado: 278 entradas (114 modelos, 98 texturas). 228 colocações de biblioteca, 120 setores (28 protegidos), 53 estruturas com estágios; a contagem anterior era histórica.

- Unity 6000.3.30f1: Builder/inspect, 3/3 EditMode, 5/5 PlayMode, build Linux (210.572.516 bytes), 241 asserções do núcleo C#.
- [Vista da fachada](media/citadel-hero-reference.webp), [destruição](media/citadel-hero-destruction.webp), [oito elementos confirmados](media/citadel-hero-elements.webp) e [JSON da sessão](media/citadel-hero-report.json).
- Capturas reais em llvmpipe. VFX ainda requer nova passagem artística, especialmente a leitura de impactos em distância; áudio não foi ouvido na nuvem. O aceite de arte, GPU-alvo e demais mapas permanece aberto.

## Atualização — seis arenas selecionáveis, Floresta e Ruínas no Céu

A [passagem de biomas](BIOME_ART.md) trouxe seis novas fontes de modelo e quatro panoramas CC0, 26 FBX otimizados e 44 texturas/panoramas. O preparador verificou 348 entradas (140 modelos, 142 texturas, 84 modelos de biblioteca). Foram executados Blender 4.3.2, Unity 6000.3.30f1, Editor Builder e build Linux de 260.505.700 bytes.

- 4/4 EditMode, 8/8 PlayMode, 241 asserções C# do núcleo. Novos testes verificam os seis spawns/arenas, uma arena ativa por vez, início de partida e bloqueio da troca em combate; dano da árvore ancestral, arcos vinculados a ambos os suportes, solo florestal; movimento e dano do setor/decoração na plataforma.
- 215 estruturas (145 com estágio); 366 setores físicos (139 reforçados), repartidos em 120 na Cidadela, 170 na Floresta e 76 nas Ruínas no Céu. Os quatro transportadores móveis preservados. Conteúdo novo local à Unity; JSON canônico e projeto Godot intactos.
- Capturas reais dos seis ambientes: [comparação da prancha com o executável](media/six-arena-comparison.webp), [Floresta](media/biome-forest-reference.webp), [Ruínas no Céu](media/biome-sky-reference.webp), [relatório de captura](media/biome-review-report.json). As três últimas arenas ainda têm geometria de base e não atendem ao alvo artístico.
- Processamento visual real por software llvmpipe; as métricas de tempo são de revisão, não FPS de hardware-alvo. Áudio e equivalência de hazards/armadilhas ainda não aprovados.

## Atualização — terceira passagem de biomas e perigos canônicos

A [Geleira, o Vulcão e o Santuário](EXTREME_BIOMES.md) recebem terreno desnível/destrutível, portais autorais, modelos geológicos CC0, nova atmosfera, materiais PBR e shaders de gelo/magma/erupção. Inventário atualizado: **408 recursos, 150 modelos, 192 texturas, 88 modelos externos adaptados**. Seis hero FBX originais e quatro FBX de biblioteca reimportados, dentro dos orçamentos de triângulos e UV/normais finitos.

- Unity 6000.3.30f1: Editor Builder, 5/5 EditMode, 11/11 PlayMode, build Linux nativo de 352.068.868 bytes; 245 asserções C# do núcleo. Compilação e inspeção reais.
- 222 estruturas (181 com estágios); 589 setores físicos, 223 reforçados: Cidadela 120, Floresta 170, Céu 76, Geleira 76, Vulcão 60, Santuário 87. 366 setores destrutíveis. Os 10 pisos/desníveis da Geleira, fendas e passagens rotacionadas foram testados; as nove piscinas de lava aplicam 12 DPS e 1,5 s de queimadura com dono neutro; os oito obeliscos armam por 0,9 s.
- Teste novo mede o raio do círculo de aviso do obelisco de gelo: corresponde ao raio real da nova. [Captura real](media/extreme-trap-warning.webp) e confirmação de [impacto neutro](media/extreme-trap-warning-impact.webp); [JSON da revisão](media/extreme-review-report.json).
- [Comparação das seis arenas após as passagens](media/six-arena-production-comparison.webp). A captura de cada arena usa o player Unity real, sem retoque ou imagens de geração substituindo o jogo. Métricas em llvmpipe, não performance de GPU-alvo. Ainda há diferença artística e falta de refinamento do VFX dos feitiços/rituais, além de áudio e multiplayer online.

## Passagem de produção — feitiços, status e rituais (Unity real)

- Catálogo regenerado e hashes conferidos: **409 recursos**, 151 modelos, 192 texturas, 88 modelos externos adaptados. Blender 4.3.2 criou e reimportou `fx_ice_wall.fbx`: 2.188 triângulos, UV, normais finitas, zero degenerações.
- Unity 6000.3.30f1: Editor Builder/Inspect real, build Linux nativo de **352.314.088 bytes**; compilação HLSL de `SpellField`, `SpellVolume` e `RitualSky` no build. 5/5 EditMode, **15/15 PlayMode**, 245 asserções do núcleo C#.
- Novos testes: geometria e normais finitas nos dez meshes, sem colisores de VFX, limites de emissores/impactos, muro com collider e HP canônicos; 18 combinações arena/ritual (seis × três), gate de eliminação, selo projetado, céu/geada e restauração de atmosfera; onda larga não atinge o piso da origem; apresentação acompanha queima, água, gelo e escudo reais.
- O ciclo de revisão identificou o impacto da onda aparecendo erroneamente em origem mundial quando a varredura iniciava dentro do piso, excesso de branco no fogo, costura na amostragem da longitude do céu e uma potência fracionária de seno negativo no último vértice da onda (NaN / Invalid worldAABB). Corrigidos, sem ignorar logs de erro; o teste nativo final passou.
- [Relatório de produção de VFX](SPELL_VFX.md), [galeria de impactos de todos os feitiços](media/spellbook-vfx.webp), [galeria dos três rituais](media/ritual-vfx.webp) e [JSON real](media/spell-vfx-report.json). O obelisco de gelo continua sinalizando e acertando com dono neutro.
- Capturas 1280×720 em OpenGLCore/llvmpipe. Relógio de captura determinístico de 15 Hz nos dois modos de magia, sem pretensão de FPS real. Áudio não pôde ser ouvido (dispositivo de saída indisponível na sessão gráfica isolada); GPU-alvo, partidas humanas e integração multiplayer da apresentação ainda não validadas.

## Quarta passagem da Cidadela — arquitetura monumental, materiais e leitura física

- 418 recursos no inventário validado, incluindo 160 modelos (88 CC0 adaptados), 192 texturas, 24 ilustrações e demais arte/áudio/dados. Nove novos FBX originais (61.422 triângulos combinados) e dois FBX hero revisados (37.944 triângulos), exportados/reimportados de verdade no Blender 4.3.2: UV, normais finitas e zero degenerações. A contagem é de assets, não de instâncias em cena.
- Unity 6000.3.30f1: Builder/Inspect e build desktop Linux nativo de **362.388.948 bytes**. 5/5 EditMode, **16/16 PlayMode**, 245 asserções C# do núcleo. Inspeção: 226 estruturas (185 com estágios), 589 setores (223 reforçados), quatro colliders de patamar, seis arenas, rig de 17 ossos, 701 renderers e 624.444 triângulos na Cidadela. A cena de produção preserva as 37 coberturas canônicas da Ilha; os 16 volumes locais são identificados separadamente.
- Testes novos verificam o envelope e dano progressivo dos quatro contrafortes e quatro guardiões (incluindo restauração), 32 pontos de passagem de uma cápsula 0,84 m no circuito externo e quatro acessos diagonais, dono físico dos 20 blocos de escarpa, ausência de collider nas dez ilhas distantes, geometria de vegetação e seleção do material de gema. O pulso da coroa fica ativo com o shader novo, e os panoramas usam U periódico, V clamp e um nível de mip.
- [Comparação antes/depois e conceito](media/citadel-monument-comparison.webp), [6 arenas capturadas com o build atual](media/six-arena-current-comparison.webp), [capturas técnicas de física e escarpa](media/citadel-monument-physics.webp) e [relatório de produção](CITADEL_MONUMENTS.md). Os doze enquadramentos são capturas nativas 1280×720 (sete Cidadela + cinco demais arenas), não imagens produzidas por geração ou render isolado de Blender. O catálogo de Blender separado só documenta a geometria dos assets.
- Evidência de desempenho é estritamente da execução em llvmpipe; não estima frame rate de uma GPU gamer. A direção de arte dos demais mapas, validação visual de multiplayer e perfil de hardware-alvo seguem pendentes.

## Segunda passagem da Geleira — topografia, gelo estratificado e custo de cena

- 433 recursos inventariados e verificados (171 modelos, 196 texturas, 88 modelos externos CC0). 11 FBX originais, 52.932 triângulos combinados, exportados/reimportados no Blender 4.3.2 com UV, normais finitas e zero degenerações. Quatro mapas PBR derivados de gelo/neve CC0. O pipeline verifica hashes, incluindo as fontes de material.
- Unity 6000.3.30f1: Editor Builder/Inspect e build Linux de **372.440.800 bytes**. 5/5 EditMode, 17/17 PlayMode, 245 asserções do núcleo. Inspeção: 228 estruturas (187 com estágio), 589 setores físicos (223 reforçados); 15 coberturas locais na Geleira, 12 canônicas, 76 setores. O novo inspetor registra as seis arenas: [JSON](media/glacier-production-inspection.json). A Geleira tem 261 renderers e 294.266 triângulos instanciados no prefab; não confundir essa métrica estática com triângulos realmente visíveis por frame.
- Teste específico verifica as dez superfícies e amostras de cápsula real nas três pontes, os dois novos contrafortes e as duas peças do arco com dano gradual/colapso/restauração, e escarpa sem collider que desaparece junto ao setor real destruído. O material das montanhas distantes e o shader de gelo são independentes dos feitiços; as três massas de baixa resolução são usadas nas cinco instâncias ao fundo. O portal circular, as lajes com neve geométrica e o shader foram observados no player real.
- Uma primeira compilação do shader encontrou o identificador HLSL reservado `line`; renomeado e recompilado, sem ignorar erro. A revisão inicial física/visual foi seguida por uma correção de contraste e custo; na mesma câmera de referência a mediana de software passou de 331,9 ms para 153,5 ms na segunda revisão e 156,2 ms no build final (llvmpipe, 1280×720, 20 frames). Não extrapolar para hardware-alvo. O perfil de performance em GPU física continua necessário.
- [Comparação antes/depois](media/glacier-production-comparison.webp), [fendas e ruptura](media/glacier-production-physics.webp), [revisão nativa das seis arenas](media/six-arena-current-comparison.webp) e [relatório de produção](GLACIER_PRODUCTION.md). As capturas de ângulos técnicos e de jogador são do executável desktop, não imagens geradas. O shader panorâmico evita rotação da geometria do céu, amostra U periódico e deriva gradientes contínuos; a revisão de céu não altera o mood de cada mapa. O traço fino pontilhado ainda é perceptível em certos ângulos do rasterizador de software, então o gate de costura do céu permanece aberto para GPU física ou um passe fullscreen.

## Segunda passagem do Templo Vulcânico — basalto, colunatas e fluxo magmático

- **447 ativos, 179 modelos, 202 texturas e 88 modelos externos CC0**. Oito FBX autorais, 41.322 triângulos combinados, verificados no Blender 4.3.2: UVs e normais finitas, zero triângulos degenerados. Quatro mapas PBR de basalto, campo de fluxo periódico original e céu de cinzas gradado a partir do projeto/CC0. As fontes e os hashes são verificados pelo pipeline.
- O recorte das lajes evita uma superfície visual segura dentro das nove poças. O teste EditMode soma a área das submalhas contra os nove discos canônicos, verifica a borda interna e impede magma indevido fora dos raios. 12 DPS, queimadura, salto e água preservados. O chão mantém as 60 células físicas; a geologia, a lava e suas luzes pertencem aos setores que colapsam.
- Dois pilares locais adicionais sustentam dois arcos com `LinkedArch`. O relicário e quatro pilares locais somam cinco volumes Unity; 18 estruturas canônicas intactas. O teste PlayMode confirma remoção/restauração da colunata ao danificar os pilares, desaparecimento da superfície de lava e escarpa ao ruir o piso, e a existência de piso sob os nove perigos e quatro spawns.
- Inspeção estática: 230 estruturas (189 em estágios), 589 setores físicos (223 reforçados); no Vulcão são 277 renderers, 268 MeshFilters, 299.268 triângulos instanciados e 23 estruturas (21 em estágios). Essas contagens registram o prefab inteiro, não a quantidade efetivamente desenhada por frame. [JSON](media/volcano-production-inspection.json).
- [Comparação nativa](media/volcano-production-comparison.webp), [modelos Blender](media/volcano-production-assets.webp), [física e destruição](media/volcano-production-physics.webp), [review das seis arenas](media/six-arena-current-comparison.webp) e [relatório de revisão do Vulcão](media/volcano-production-report.json). O próximo maior custo está na Floresta Arcana (1.958.923 triângulos instanciados, 1.263 renderers). Perfil em GPU-alvo e aceite visual/humano continuam abertos.
- Validação final em Unity **6000.3.30f1**: build Linux nativo de 380.918.376 bytes, **5/5 EditMode + 18/18 PlayMode**, e **245 asserções C#** do núcleo (o ajuste final de céu não modifica o código C#). Nenhum erro de compilação C# ou shader detectado nos logs finais. A revisão compara o frame do mesmo ponto de partida e captura também a fachada, a borda física, o panorama e a destruição pela autoridade. No llvmpipe/OpenGLCore em 1280×720, a mediana da câmera de referência da versão anterior foi 159,1 ms e a da nova revisão 188,4 ms; mais geometria e atmosfera têm custo mensurável nessa máquina. Isso é perfil em renderização por software, não uma estimativa de FPS em GPU. O último ajuste de céu foi específico do Vulcão; as cinco capturas de referência dos outros mapas são da build nativa imediatamente anterior com o mesmo código.

## Segunda passagem da Floresta Arcana — carvalhos, ruína aberta, solo e redução de geometria

- **468 ativos, 189 modelos, 213 texturas**; 88 modelos originais de bibliotecas externas adaptadas mais seis novos derivados diretos das duas árvores CC0. Dez FBX (96.144 triângulos combinados) reimportados no Blender 4.3.2, com UV, normais finitas e zero triângulos degenerados. Nos dois derivados CC0 da árvore 01 houve perda de um triângulo de cap na reimportação, registrada no inventário; demais contagens coincidem. Dois conjuntos PBR, mapas de folha autorais e panorama derivado de CC0.
- Os oito volumes locais (dois carvalhos e seis pilares) complementam os 88 objetos canônicos. O colisor do piso acompanha o desnível do acesso ritual; o selo, o musgo e o terreno são parte dos estágios. As árvores, suas raízes, os arcos, a relíquia e os adornos pertencem aos volumes/setores reais. A copa e as metades da portada têm proprietários independentes, e a relíquia requer dois suportes íntegros.
- Inspeção estática do prefab: **1.958.923 → 1.208.395 triângulos (−38,3%)**, **1.263 → 1.014 renderers (−19,7%)**, 96 estruturas (83 em estágios), 170 setores. 126 árvores de fundo estão agrupadas em 18 malhas usando os derivados leves, sem colisores. O total dos seis prefabs é 233 estruturas (192 em estágios) e 589 setores físicos (223 reforçados). [Inspeção](media/forest-production-inspection.json).
- Teste EditMode garante preservação dos 88 volumes, 96 locais totais, três vínculos de arco, dois carvalhos, musgo de piso e teto geométrico de 1,35 milhão de triângulos. PlayMode confirma dano progressivo e restauração, remoção independente de uma metade do arco, suspensão do cristal condicionada aos dois suportes, os quatro spawns e desaparecimento da árvore/colisor quando ruir seu setor.
- [Comparação com a concept](media/forest-production-comparison.webp) · [Modelos Blender](media/forest-production-assets.webp) · [Destruição](media/forest-production-physics.webp) · [Frames reais](media/forest-production-report.json) · [Seis arenas](media/six-arena-current-comparison.webp). Os dados canônicos e o servidor permanecem intactos; aprovação final da imagem, perfil em GPU real e multiplayer integrado continuam em aberto.
- Validação final Unity **6000.3.30f1**: build Linux nativo de 393.342.804 bytes, **5/5 EditMode + 19/19 PlayMode** aprovados e 245 asserções C# do núcleo, sem erro C# ou shader nos logs finais. Captura de referência em 1280×720/OpenGLCore llvmpipe: 364,6 ms na versão imediatamente anterior a esta produção, 221,4 ms na primeira passagem, 287,6 ms na revisão final com dois carvalhos e mais folhas. O custo em software caiu aproximadamente 21% frente à versão anterior mesmo com a composição mais complexa. Os números não são FPS em GPU; posição da câmera e cobertura também influenciam a comparação.

## Segunda passagem das Ruínas no Céu — degraus, calcário e camadas de vapor

- **485 ativos inventariados, 200 modelos e 219 texturas**. Onze FBX autorais (26.994 triângulos combinados) reimportados no Blender 4.3.2, UVs válidos, normais finitas e zero triângulos degenerados. Quatro mapas PBR de calcário, campo de densidade procedural e panorama específico da arena.
- A revisão visual detectou texturas esticadas: a regra antiga tratava todo nome começando em `sky_` como panorama. O importador v4 preserva repetição U/V e mipmaps nos mapas PBR e dados, e clamp apenas na latitude de panoramas. Novo teste EditMode protege especificamente essa distinção.
- Os nove pisos (quatro móveis), 17 volumes canônicos, quatro spawns, 76 setores e cinco arcos sustentados continuam. Três degraus de colisão idêntica à malha visual, no núcleo reforçado (relicário ao nível de 0,59 m); cinco cascatas e estratos visuais vinculados a setores físicos. Vãos mantidos; 42 nuvens e 14 ilhas cenográficas não possuem colisores. Teste PlayMode confirma os três níveis, a altura do cristal, chão dos spawns, gap aberto, movimento e remoção das escarpas dos quatro transportadores, colapso e restauração de arco, e vínculo da água.
- Inspeção estática: Ruínas no Céu 484.793 triângulos instanciados, 451 renderers, 25 estruturas (25 em estágios), 76 setores. Comparativo anterior 435.448 triângulos/433 renderers. Total dos seis prefabs 233 estruturas (195 em estágios), 589 setores físicos (223 reforçados). [Inspeção](media/sky-production-inspection.json).
- [Comparação com a concept](media/sky-production-comparison.webp) · [Modelos Blender](media/sky-production-assets.webp) · [Travessia e destruição](media/sky-production-physics.webp) · [Capturas reais](media/sky-production-report.json) · [Seis mapas](media/six-arena-current-comparison.webp). GPU-alvo, aceite de arte e multiplayer final ainda não validados.
- Validação final Unity **6000.3.30f1**: build Linux nativo de 401.552.044 bytes, **5/5 EditMode + 20/20 PlayMode** aprovados e 245 asserções C# do núcleo; sem erros C# ou shader nos logs finais. Revisão OpenGLCore/llvmpipe, 1280×720: mediana da câmera de referência anterior 120,4 ms, primeira passagem 238,1 ms, revisão final 176,4 ms. A correção de importação e simplificação do shader reduz o custo da primeira passagem mesmo com mais bancos de nuvem; o custo frente à versão antiga cresceu com a atmosfera e os volumes. Medição de software, não FPS estimado de GPU.
## Segunda passagem do Santuário das Armadilhas — gótico ritual e os oito avisos

- **507 ativos inventariados, 216 modelos e 225 texturas.** Dezesseis FBX autorais (42.802 triângulos combinados) reimportados e validados em Blender 4.3.2, UVs e normais finitas e zero triângulos degenerados. Quatro mapas PBR de ardósia/cantaria, textura lunar e panorama noturno procedurais baseados em recursos do projeto e fontes CC0 registradas.
- O Santuário mantém 18 objetos canônicos e 87 setores. A expansão local acrescenta nove estruturas físicas, totalizando 27 (17 com estágios): fachada selada, pilares e braseiros. As chamas acompanham o estágio do braseiro; dois arcos dependem de seus suportes. Três alturas reais de degrau (0,26/0,43/0,60 m) são recortadas por setor. Os testes iniciais detectaram primeiro um degrau enterrado no relevo e, depois, uma ala inteira sobre setores protegidos; a base foi nivelada e o acesso alargado nos níveis inferiores. O teste final confirma alturas, colapso/restauração do fragmento lateral destrutível sem ponte invisível e dano das coberturas.
- O arco de carga, partículas, iluminação e mira dos oito obeliscos são alimentados pela autoridade de armadilhas existente, sem mudança do tempo de preparação de 0,9 s ou dos dados de combate. As novas marcam o raio real; a mira e o pequeno retículo indicam alvo, não área de dano. O player confirmou **8/8 disparos neutros reais** (fire, water_wave, thunder_storm, rock_quake, ice_nova, gravity_mass, wind_gust, light_lance), com capturas separadas da carga e do impacto.
- Inspeção estática do prefab: 208.322 triângulos instanciados, 341 renderers e 285 MeshFilters. Total de seis prefabs: 239 estruturas (201 em estágios), 589 setores (223 reforçados). [Inspeção](media/sanctuary-production-inspection.json).
- Validação final Unity **6000.3.30f1**: build Linux nativo de 396.114.628 bytes, **5/5 EditMode + 21/21 PlayMode** aprovados, 245 asserções C# do núcleo e nenhum erro C# ou shader detectado nos logs finais. Mediana de referência OpenGLCore/llvmpipe, 1280×720: 154,0 ms antes e 171,6 ms nesta passagem; custo de software, não FPS estimado em GPU.
- [Concept e captura](media/sanctuary-production-comparison.webp) · [Blender](media/sanctuary-production-assets.webp) · [Destruição](media/sanctuary-production-physics.webp) · [Avisos](media/sanctuary-obelisk-warnings.webp) · [Impactos](media/sanctuary-obelisk-impacts.webp) · [Oito disparos confirmados](media/sanctuary-obelisk-report.json). Todos os seis mapas agora têm ao menos duas passagens de produção; ainda há diferenças visíveis de contraste, profundidade atmosférica, organicidade e escala de detalhes em relação às pranchas. O próximo gate é refinar e medir a iluminação/material comum sem homogeneizar clima e paleta de cada arena. Aceite humano, GPU real, áudio e multiplayer integrado continuam em aberto.

## Iluminação integrada — atmosfera, materiais, sombras e HUD

- Os **507 ativos, 216 modelos e 225 texturas** continuam, e os seis ambientes especulares são derivados dos panoramas existentes no Builder (cubemaps Baked com convolução Specular e mips; não novos downloads). Nenhum volume ou dado canônico mudou.
- Seis perfis artísticos em BiomeLook, luz ambiente de três cores, seis cubemaps de ambiente, atlas 2048 com três cascatas e PCF suave efetivamente habilitado na URP, SSAO nativo de meia resolução/4 amostras, perspectiva aérea estratificada por altura e reconstrução do panorama a partir do raio da câmera antes das transparências. A linha vertical do céu normal da Geleira não apareceu na captura final de referência em OpenGLCore/llvmpipe; os rituais mantêm sua apresentação de céu animado. Luzes físicas do Vulcão e braseiros do Santuário continuam vinculadas a seus proprietários de destruição.
- Dois passes de arte: o primeiro produziu sombras excessivas. Corrigimos o equilíbrio entre luz direta/ambiente e transmissão de folhas, reforçamos luz quente local e ajustamos o ângulo da luz das Ruínas no Céu. A área quase preta (luminância 0–7) caiu no Vulcão de 7,68% para 2,42% e no Santuário de 4,50% para 1,09% entre a primeira e segunda rodada. Ferramenta de comparação usa a mesma câmera e renderizador da baseline; medidas de luminância são diagnósticos, não porcentagens de fidelidade.
- [Antes/depois dos seis mapas](media/lighting-comparison.webp) · [Medições](media/lighting-report.json) · [24 feitiços confirmados](media/lighting-spellbook.webp) · [3 rituais confirmados e restaurados](media/lighting-rituals.webp) · [Relatório real dos feitiços](media/lighting-vfx-report.json). Durante a revisão gráfica sob a nova luz, todos os 24 casts foram confirmados, os três rituais terminaram com restauração do clima e a nova neutra foi confirmada novamente.
- A leitura do HUD contra o céu claro levou à correção de contorno dos 15 textos e do ponto de mira, sem novos painéis. [Comparação em combate](media/lighting-combat-comparison.webp) e [relatório das três capturas](media/lighting-combat-report.json).
- Unity **6000.3.30f1**: build Linux **397.426.728 bytes**, **6/6 EditMode + 23/23 PlayMode**, 245 asserções C# do núcleo; sem erro C# ou shader nos logs finais. Roslyn sintático: 65 arquivos, sem erros. Capturas da referência e feitiços são do executável imediatamente anterior à correção de HUD, com a mesma renderização de mundo. As três capturas de HUD são da build final.
- O custo cresceu em llvmpipe/OpenGLCore a 1280×720: Cidadela 218,7 → 313,5 ms, Geleira 156,8 → 221,1 ms, Vulcão 200,7 → 253,8 ms, Céu 177,6 → 219,4 ms, Floresta 283,5 → 377,1 ms, Santuário 171,6 → 213,1 ms. Medidas por software não são FPS de GPU. O perfil de custo, os demais gates de arte, áudio, hardware e multiplayer continuam em aberto. [Documento completo](INTEGRATED_LIGHTING.md).

## Terceira passagem da Floresta Arcana — chão orgânico, raízes e dossel

- **528 ativos catalogados, 217 modelos e 245 texturas.** Quatro materiais oficiais Poly Haven CC0, 16 JPEGs de origem 1k com MD5/SHA-256 e autoria registrados, cinco conjuntos PBR adaptados. Shader de terreno URP mistura terra/pedrisco/musgo/folhas por cor de vértice, com albedo das quatro camadas e detalhe nas duas dominantes. Os onze FBX da etapa (105.656 triângulos) foram reimportados e validados no Blender 4.3.2; carvalho heroico 54.294, novo pedestal 1.206, meia abóbada 576. [Proveniência](../../tools/unity_pipeline/third_party/forest-surfaces/NOTICE.md).
- 88 volumes canônicos intactos, 10 locais (98 total; 89 em estágios, incluindo seis cristais com o modelo novo). Os 170 setores foram preservados. Nove raízes baixas são collider e visual idênticos, ligadas ao TerrainTile; dano de magia fratura no estágio 1, desabilita a raiz no 2 e elimina-a com o buraco no 3. O piso restaura a raiz; oito fragmentos de degraus recortados por setor. Teste verifica as três cotas 0,55/0,72/0,89, cobertura do círculo ritual e margens, pesagem de material por vértice, vegetação integrada, dano e restauração, além dos testes anteriores de todos os outros mapas.
- Inspeção de prefab: 1.297.358 triângulos instanciados (primeira passagem 1.340.368; anterior 1.208.395), 1.092 renderers, 387 colocações CC0. Todos os prefabs: 241 estruturas (207 em estágios), 589 setores físicos. O lookup de colisores extras usa índice por tile, e os degraus sem owner continuam funcionando. [Inspeção](media/forest-organic-inspection.json).
- Unity **6000.3.30f1**: **7/7 EditMode + 24/24 PlayMode**, build Linux 427.669.640 bytes, 245 verificações C# do núcleo aprovadas, 68 arquivos sem erros sintáticos, sem erro C# ou shader detectado nos logs finais. A primeira captura levou a uma correção do traçado de caminho, pesos de musgo, iluminação e custo da vegetação; novas capturas de referência, raízes intactas/fraturadas por magia, aproximação, vista ampla e destruição. [Galeria](media/forest-organic-comparison.webp) · [Física](media/forest-organic-physics.webp) · [Relatório](media/forest-organic-report.json).
- Renderização em software OpenGLCore/llvmpipe 1280×720, mediana da mesma câmera de referência: 377,1 → 496,9 → 469,9 ms. Não é uma previsão de FPS em GPU. Arte, desempenho em GPU, áudio audível, playtest e multiplayer ainda têm gates abertos. [Documento](FOREST_ORGANIC.md).

## Terceira passagem das Ruínas no Céu — densidade volumétrica e mecanismos físicos

- **537 ativos, 217 modelos, 254 texturas.** Onze FBX autorais (30.674 triângulos combinados), exportados/reimportados no Blender 4.3.2, UV e normais finitas, zero degenerações. Dois materiais Poly Haven oficiais CC0 de arenito, oito JPEGs 1k com MD5/SHA-256, autoria e URLs. Campo de densidade original 64³ RGBA8 linear e mipmapped, convertido em Texture3D pela Unity. [Proveniência](../../tools/unity_pipeline/third_party/sky-surfaces/NOTICE.md).
- Mantidas as nove superfícies, 76 setores, quatro trajetórias, quatro spawns e 17 volumes canônicos. A expansão local tem oito pilares e quatro guinchos (29 estruturas no total, todas em estágios); 32 fragmentos de degraus em três níveis recortados por setor nas quatro ilhas exteriores. Vãos intactos. Testes confirmam collider e superfície coincidentes, subida, colapso/restauração ao danificar setor e remoção das partes dos guinchos e seus cabos. Os 42 sólidos anteriores são substituídos por volume, sem novos objetos físicos de nuvem; 37 heras pertencem ao setor, 18 ilhas e seis cascatas são cenográficas. Cinco cascatas anteriores vinculadas ao terreno mantidas.
- Inspeção do prefab: 490.446 triângulos instanciados, 512 renderers, 508 MeshFilters, 120 colocações CC0. Total: 245 estruturas (211 com estágios), 589 setores físicos (223 reforçados). [Inspeção](media/sky-volumetric-inspection.json). O Builder foi corrigido para que a lista de ativos seja a fonte real da importação; as quatro malhas obsoletas não são recarregadas de caches anteriores.
- Unity **6000.3.30f1**, build Linux nativo de **437.916.936 bytes**, **7/7 EditMode + 25/25 PlayMode**. Capturas validadas do executável em dez posições/modos, incluindo o mesmo guincho nos estágios 0 e 1; os três rituais confirmaram impacto, clima e restauração no Céu. [Comparação](media/sky-volumetric-comparison.webp) · [A/B](media/sky-volumetric-cloud-ab.webp) · [Física](media/sky-volumetric-physics.webp) · [Rituais](media/sky-volumetric-rituals.webp) · [Relatório](media/sky-volumetric-report.json).
- No rasterizador de software OpenGLCore/llvmpipe 1280×720, mediana da câmera de referência: 217,8 → 256,4 → 265,3 ms; vista aérea técnica sem/com densidade: 294,0 → 387,0 ms, 47,36% de pixels diferiram em pelo menos 13/255 num canal. Esta diferença indica o efeito efetivo, não fidelidade percentual nem FPS em GPU. [Produção completa](SKY_VOLUMETRIC.md). Permanecem abertos o perfil de hardware-alvo, aceite artístico, personagem/game feel, áudio e multiplayer.
- Os seis mapas foram capturados novamente no build final, [galeria atual](media/six-arena-current-comparison.webp). 245 verificações C# do núcleo e 70 arquivos na análise sintática Roslyn aprovados, sem erro C# ou shader nos logs finais. Inventário e hashes verificados.
