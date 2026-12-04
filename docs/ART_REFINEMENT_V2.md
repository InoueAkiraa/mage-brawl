# Revisão artística v2 — Cidadela Arcana

## Norte visual
A [referência aprovada](reference/citadel-concept.png) representa uma cidadela de magos séria, com cantaria esculpida, metais envelhecidos, inscrições arcanas, ilhas suspensas, pôr do sol quente e sombras frias. Ela é a fonte de direção artística, não uma textura usada para simular uma captura do jogo. Capturas desta revisão foram feitas no Godot Mobile, com câmera e objetos reais. O layout, envelopes de colisão e escala de combate preexistentes não são idênticos ao conceito — a reprodução é uma interpretação estilizada otimizada para a partida, não uma cópia pixel a pixel.

## Entregue
- Biblioteca de **28 GLBs, 25 PNGs e 5 WAVs** originais, com fonte Blender, geradores determinísticos, três pinturas originais para materiais/céu, hashes e origens em [asset_manifest.json](asset_manifest.json).
- Ilha Flutuante: arquitetura mais detalhada (torre com portais lacrados, pilastras, lanternas, instrumento celeste animado e núcleo levitante; colunas espirais, muros, estátuas esculpidas e cristais), rochas suspensas fechadas, piso PBR, selos decorativos, musgo, fragmentos, panorama de nuvens e luz de fim de tarde ajustada após comparação com a referência.
- Catálogo completo dos tipos de estruturas: torre, coluna, muro, estátua, cristal, pilar de gelo, basalto, árvore, árvore gigante, rocha e obelisco. As árvores usam copas irregulares, tronco levemente inclinado e orientação variada por instância. O catálogo é compartilhado entre as seis arenas, sem uniformizar seus climas. Os cinco mapas que não são a Ilha ainda conservam seus pisos/atmosferas originais; revisão integral desses ambientes e variações de dia/noite são etapas distintas.
- Mago articulado: oito GLBs componíveis, braços/pernas, cabeça/chapéu, capa, mãos e cajado; animações por pivôs para repouso, movimento, salto e conjuração. Materiais distinguem times e o cristal identifica o elemento ativo. Cajado em primeira pessoa com balanço, coice e movimento de pingente. Uma revisão posterior refinou a expressão (olhos mais estreitos, sobrancelhas firmes, barba mais longa e curva) e tornou visível o broche arcano do manto; a versão esculpida da estátua recebe a mesma melhoria, sem aumentar a contagem de triângulos.
- Efeitos elementais para os oito elementos, 24 variantes de feitiço e cinco zonas testadas. Adereços/trilhas, círculos de conjuração/impacto, emissão ajustada para preservar a cor e visão do combate. Eventos, alcance, tempo, dano e física continuam governados pelos sistemas existentes.
- Menu base: identidade escura e bronze, tipografia, hierarquia visual, painéis, ornamento geométrico, atmosfera animada e transições, preservando o contrato funcional. O MenuKit original foi recebido depois e integrado ao menu real; veja [MENU_INTEGRATION.md](MENU_INTEGRATION.md).

## Desempenho e verificação
| Métrica | Resultado |
|---|---:|
| Triângulos do kit completo de objetos da Ilha, estimativa superior conservadora | 168.000 / 180.000 |
| Triângulos por mago articulado (inclui cajado e membros repetidos) | 7.966 / 8.500 |
| Texturas | 512² props, 1024² piso, 2048×1024 céu |
| Assets validados (GLB/PNG/WAV) | 58 |

Materiais e cenas em cache compartilhados, GLBs com LOD e malha de sombra gerados no import Godot, detalhes repetidos em MultiMesh, ilhas de fundo sem sombras, partículas e luzes limitadas. Na captura `ground` a 1280×720 com Vulkan Mobile via Mesa/CPU, foram medidos aproximadamente 7,28 FPS, 80 objetos/80 chamadas e 389.293 primitivas reportadas pelo renderer (inclui passes/sombras). Isso **não é um benchmark de GPU** nem garante uma taxa de quadros comercial. O baseline original era aproximadamente 12,5 FPS neste display por software; o aumento de complexidade tem custo. Medir no hardware-alvo antes de aprovar produção. Uma rodada posterior de otimização de sombras reduziu as primitivas da vista ground em 42,8%, com ganho médio de ~10,5% no teste CPU comparável; veja [ART_PERFORMANCE.md](ART_PERFORMANCE.md).

### Testes executados
- `python3 tools/art_pipeline/pipeline.py validate` — PASS, manifesto, dimensões, UVs, triângulos e formatos.
- `python3 tools/art_pipeline/pipeline.py check-game` — PASS, import, regressão das seis arenas, modelos/estrutura, física/destruição/restauração, mago, 24 feitiços/5 zonas, UI e TypeScript.
- `npm --prefix server test` — PASS, smoke real do servidor (bot, destruição, habilidades e arenas).
- `godot --headless --path client res://tests/gameplay_probe.tscn` com servidor local — PASS: partida real, quatro magos (jogador + três bots), impactos, dano e destruição. A execução verbose confirmou avisos de encerramento na camada Room do SDK Colyseus; o teste funcional retorna zero. O mesmo probe rodou com renderer gráfico Mobile e capturou `gameplay.png` em combate real: 63 impactos, 51 acertos, duas estruturas destruídas e um abate (varia a cada partida).

O review gráfico das seis arenas, do mago/estátua, do menu e dos dois estágios de efeitos elementais salvou as imagens com sucesso e retornou código zero.

Para reproduzir as imagens do jogo, usar os comandos de revisão do [ART_PIPELINE.md](ART_PIPELINE.md). As capturas são artefatos locais em `art-review/refined-final/`; não são arquivos de runtime nem devem ser commitadas como assets. O commit desta revisão é local na branch `art/citadel-vertical-slice`. Dados compartilhados e servidor não foram alterados. Publicação/fork do histórico segue a restrição registrada em [ASSET_LICENSES.md](ASSET_LICENSES.md).

> **Evolução posterior:** o usuário pediu uma arena com mais construções e reatividade. O layout da Ilha foi expandido e validado na [Cidadela viva](ARENA_LIVE.md); os números acima registram a etapa v2 original.
