# HUD Arcano — interface, tipografia e acabamento visual

## Direção visual
A referência de gênero é a fantasia excêntrica com materiais artesanais, a leitura do cenário e interfaces pouco intrusivas. O resultado é uma identidade original, não uma reprodução de HUD de outro jogo.

**Linguagem:** bronze gasto e ligeiramente oxidado, gemas facetadas, pátina mineral, estrelas e octógonos da arquitetura da Cidadela. Os objetos parecem pequenos talismãs suspensos no campo de visão. A imagem real do jogo tem prioridade sobre a UI: nenhum painel permanente de fundo no combate. Menus de sala, placar e configurações continuam sendo painéis explícitos quando necessários.

### Tipografia
Marcellus Regular para títulos, nomes de magia, relógio e números de ritual; Alegreya Sans Medium para rótulos, instruções, campos, menu, placar e nomes de jogadores. Ambas foram embutidas em vez de depender de fontes do sistema. A família tem acentos PT-BR e numerais legíveis. Os arquivos originais e permissões SIL OFL 1.1 estão no projeto.

### Informação de combate
- **Vida:** relicário rubi; **mana:** gema lapis/ciano. O número continua preciso, e o shader apaga somente a área do cristal que excede o valor atual, preservando o bronze. O estado continua vindo do servidor; nenhuma barra de simulação mudou.
- **Oito selos:** molduras octogonais originais e pinturas de feitiço pelo ID equipado. O selo atual se eleva, recebe realce e uma marca elemental. Recarga: máscara radial e segundos. Mana insuficiente: atenua apenas a aura da pintura. Teclas 1–8 continuam sempre visíveis.
- **Feitiço selecionado:** nome e custo de mana; a descrição aparece brevemente durante a troca e o grimório mantém todos os detalhes.
- **Relógio:** algarismos em Marcellus, pequeno ornamento astral e abates/placar real. A lista de eventos usa texto contornado e marca de bronze, sem bandejas opacas. As instruções completas continuam no aquecimento, com ajuda de placar/saída discreta em combate.
- **Mira:** pequeno diamante/runa antialiased, cor do elemento, impulso e indicação de acerto. Dano e barreira têm vinhetas nas bordas, sem tingir a região central.
- O fluxo de lobby, botão de bots, mapa, placar, mana, recarga, HP, seleção e protocolo foram preservados. Nenhuma mecânica ou mapa adicional.

## Acabamento visual
O renderer Mobile era mantido com MSAA 2×. Agora o projeto ativa também SMAA (Screen-Space Morphological Antialiasing), que suaviza bordas e transparências evitando o borrado agressivo de uma filtragem geral. No menu, **Suavizar contornos** alterna SMAA (não remove o MSAA existente). Em Compatibility o SMAA nativo não está disponível, mas o restante do tratamento funciona.

`world_finish.gdshader` é uma única passagem de textura de tela, com granulação fixa fina/coarse, dither leve e pigmento tonal sutil; não move UV, não troca a resolução do jogo e não escurece uniformemente os mapas. A intensidade é limitada e preserva as diferenças de cenário, magia e mira. O shader é montado no CanvasLayer 0, antes dos layers 5 (HUD) e 10 (menu): a interface não recebe o filtro. O acabamento é permanente, inclusive no modo econômico, como parte da direção de arte. Apenas o SMAA é configurável e persiste nas preferências. O parâmetro de comparação A/B pertence exclusivamente à cena de revisão de desenvolvimento. O modo econômico do menu permanece separado.

## Assets e regeneração
Folha original RGBA `tools/art_pipeline/source/hud_art/ornaments.png`, quatro crops transparentes em `client/assets/art/hud/`. A UI compõe a parte pintada com shaders de máscara, não contém screenshots nem texto rasterizado. O catálogo `hud_art_manifest.json` registra SHA-256, fonte e dimensões, além das fontes OFL. Nenhum serviço externo é necessário para regenerar.

```sh
python3 tools/art_pipeline/pipeline.py generate hud
python3 tools/art_pipeline/pipeline.py validate
python3 tools/art_pipeline/pipeline.py check-game
```

## Revisão
No display gráfico:
```sh
# A mesma vista antes/depois, alterando apenas as duas opções novas.
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 1280x720 res://tests/visual_review.tscn -- --arena=island --view=ground --finish=off --aa=off --output=art-review/arcane-hud/before.png
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 1280x720 res://tests/visual_review.tscn -- --arena=island --view=ground --finish=on --aa=on --output=art-review/arcane-hud/after.png
# HUD real com valores de inspeção controlados para facilitar a leitura.
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 1600x900 res://tests/visual_review.tscn -- --arena=island --view=ground --hud=on --output=art-review/arcane-hud/hud-preview.png
```
A cena de inspeção aplica valores de HP/mana/recarga controlados; a captura de gameplay é obtida de uma partida real com servidor local e bots. O driver da nuvem é llvmpipe (CPU); não equivale ao FPS da placa de vídeo do jogador.

### Resultado da validação
- `pipeline.py validate`: 66 assets de Cidadela, 24 pinturas, 4 ornamentos de HUD e 2 fontes OFL verificados.
- `check-game`: PASS nas seis arenas, 24 VFX/pinturas, rig, menu, escolhas e foco, persistência de preferências, destruição/restauração e typecheck. O teste do HUD verifica valores reais de vida/mana e preenchimento das gemas, seleção, recarga radial/segundos e estado de mana.
- Godot Mobile/Vulkan, capturas reais em 1280×720 e 1600×900; floresta e Cidadela preservam os seus próprios moods. Configurações exibidas sem corte. Nenhum erro de compilação de shader. O aviso preexistente de ObjectDB ao fechar a cena de revisão permanece.
- Comparação mesma vista, 1280×720, 12 frames de amostra, llvmpipe: antes 5,23 FPS / mediana 202,04 ms; com acabamento + SMAA 5,43 FPS / mediana 185,30 ms; diferença nessa amostra curta não demonstra aceleração real. O acabamento introduziu apenas um draw call de canvas (101 → 102), sem mudar geometria; validar custo em GPU alvo.
- Partida real local + 3 bots: PASS (4 jogadores, 69 impactos, 34 acertos, 5 estruturas quebradas, 3 respawns). Screenshot `art-review/arcane-hud/gameplay.png`.
