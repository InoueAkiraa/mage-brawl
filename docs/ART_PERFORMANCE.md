# Perfil de renderização — Cidadela e Floresta

Revisão após a entrega artística v2. O objetivo é reduzir custo de desenho **sem alterar modelos, texturas, física, regras, paleta, luz ou clima dos mapas**. A referência visual continua sendo [Cidadela Arcana](reference/citadel-concept.png).

## Método

Godot 4.7.2, Vulkan Forward Mobile (Mesa/llvmpipe, CPU), resolução 1280 × 720, cena e câmera fixas `tests/visual_review.tscn`. Capturas em sequência, sem outros renders simultâneos. 24 quadros por tentativa `ground` e 18 por tentativa `wide`, após 2,5 s de aquecimento e três quadros. O contador de primitivas inclui passes do renderer: não é a contagem de triângulos únicos da biblioteca. FPS em software **não substitui** medição na GPU alvo; a comparação indica custo relativo no mesmo ambiente.

## Resultados e decisão

| Cena | Perfil anterior (4 cascatas, 95 m) | Perfil adotado (2 cascatas, 75 m) | Redução de primitivas |
|---|---:|---:|---:|
| Ilha, ground — médias de duas rodadas alternadas | 6,64 FPS / 389.293 | 7,33 FPS / 222.705 | 42,8% |
| Ilha, wide | 9,90 FPS / 254.293 | 11,02 FPS / 203.805 | 19,9% |
| Floresta, wide | 3,03 FPS / 382.262 | 3,17 FPS / 294.334 | 23,0% |

O ganho observado na vista ground foi de aproximadamente 10,5% em FPS de software; na vista ampla da Ilha, 11,3%. Na Floresta, a queda de trabalho geométrico foi clara e o aumento em FPS foi pequeno. As imagens mostram a mesma atmosfera, sombras próximas legíveis e sombreamento suficiente em terreno distante, com diferenças sutis no recorte de sombra. As outras quatro arenas retêm o perfil anterior. A mudança é exclusivamente visual e não altera dados compartilhados.

Comparações da Ilha ground na ordem executada: 4/95 (6,51 FPS), 2/75 (7,45), 1/60 (7,72), 2/75 (7,21), 4/95 (6,76). Uma cascata única/60 m foi descartada: o ganho adicional é pequeno e o recorte próximo perde definição. LOD bias 0,65 reduziu as primitivas para 204.953 na Ilha (7,12 FPS), mas não melhorou FPS de forma demonstrável; na Floresta, 293.614 primitivas (3,24 FPS). O LOD padrão permanece em 1,0 para preservar detalhes.

### Reproduzir

A partir da raiz e em ambiente gráfico, compare o perfil em execução e o anterior com a mesma câmera e resolução:

```sh
mkdir -p art-review/performance
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 1280x720 res://tests/visual_review.tscn -- --arena=island --view=ground --frames=24 --output=art-review/performance/ground-optimized.png
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 1280x720 res://tests/visual_review.tscn -- --arena=island --view=ground --shadow-mode=4 --shadow-distance=95 --frames=24 --output=art-review/performance/ground-baseline.png
```

As opções `--shadow-mode`, `--shadow-distance`, `--lod-bias`, `--frames`, `--finish`, `--aa`, `--glow`, `--shade`, `--scale` e `--economy` existem somente na cena de revisão; não alteram configuração do jogo. O teste também informa mediana, p90 e p99 do tempo entre quadros, draw calls, primitivas, VRAM e os monitores `TIME_PROCESS` / `TIME_PHYSICS_PROCESS`. Para Floresta, troque `--arena=forest --view=wide`. A regressão verifica a política de sombras por arena e o contrato de física/destruição original. `pipeline.py validate` e `pipeline.py check-game` passaram após aplicar o perfil; os modelos, a física, os eventos de jogo e o servidor permanecem intocados.

## Auditoria de dezembro de 2026

Esta máquina não tem GPU. `nvidia-smi` e `/dev/dri` não existem; o Godot pedido em Mobile cai para OpenGL Compatibility no Mesa llvmpipe. **Os FPS abaixo não são números da MX350** e não servem como meta de release. O que se transfere para a MX350 são draw calls, primitivas, VRAM e o fato de o tempo de física ser irrelevante. A resolução interna muda o custo de preenchimento nos dois hardwares.

Não houve build release (`export-exe.bat` é do Windows e esta sessão não exportou). Todos os números são do binário de desenvolvimento `godot` 4.7.2, vsync desligado na cena de revisão, 24 quadros depois de 2,5 s. `TIME_PHYSICS_PROCESS` ficou entre 0,03 ms e 0,11 ms. `TIME_PROCESS` acompanha o quadro inteiro porque o raster por software roda na thread principal; não é o custo de script isolado.

### Cenas padrão, 1280×720

| Cena | FPS | mediana | p90 | p99 | draws | primitivas | VRAM |
|---|---:|---:|---:|---:|---:|---:|---:|
| Ilha, chão | 5,01 | 197 ms | 213 ms | 213 ms | 552 | 280.841 | 93 MB |
| Ilha, longe | 6,22 | 162 ms | 168 ms | 173 ms | 542 | 230.491 | 91 MB |
| Geleira, chão | 9,60 | 105 ms | 107 ms | 110 ms | 319 | 43.418 | 70 MB |
| Geleira, longe | 10,67 | 95 ms | 102 ms | 105 ms | 325 | 35.876 | 68 MB |
| Vulcão, chão | 5,75 | 174 ms | 178 ms | 178 ms | 306 | 92.774 | 71 MB |
| Vulcão, longe | 8,88 | 112 ms | 116 ms | 117 ms | 263 | 69.454 | 69 MB |
| Céu, chão | 9,94 | 101 ms | 104 ms | 105 ms | 297 | 96.896 | 71 MB |
| Céu, longe | 9,84 | 99 ms | 112 ms | 118 ms | 375 | 131.550 | 69 MB |
| Floresta, chão | 4,52 | 219 ms | 231 ms | 232 ms | 474 | 210.836 | 73 MB |
| Floresta, longe | 2,64 | 379 ms | 384 ms | 388 ms | 634 | 294.336 | 71 MB |
| Santuário, chão | 6,16 | 161 ms | 169 ms | 170 ms | 314 | 164.914 | 72 MB |
| Santuário, longe | 9,95 | 98 ms | 112 ms | 119 ms | 313 | 164.646 | 70 MB |

Ilha no chão a 1600×900: 3,85 FPS, mediana 259 ms, os mesmos 552 draws e 281.709 primitivas, 113 MB de VRAM. O custo sobe com os pixels, não com a geometria.

### O que mudou o quadro, isolado, Ilha no chão 1280×720

| Alavanca | mediana | Δ | draws | primitivas | Decisão |
|---|---:|---:|---:|---:|---|
| Padrão | 197 ms | — | 552 | 280.841 | referência |
| Escala 3D 75% (FSR) | 154 ms | −44 ms | 552 | 280.841 | só no modo econômico |
| Sombra ortogonal, 40 m | 174 ms | −24 ms | 471 | 239.485 | perfil padrão da Ilha/Floresta permanece 2×75 m |
| Bloom desligado | 185 ms | −12 ms | 552 | 280.841 | só no modo econômico |
| Acabamento de tela desligado | 215 ms | pior | 554 | 281.855 | rejeitado; o acabamento continua obrigatório |
| Laço de sombra do piso desligado | 199 ms | nenhum | 552 | 280.841 | shader do piso intacto |
| SMAA desligado | 199 ms | nenhum | 552 | 280.841 | neste raster o SMAA nem chega a rodar |
| Economia (escala 75% + sombra curta + sem bloom) | 63 ms | −134 ms | 494 | 245.043 | opt-in; o padrão não muda |

Floresta longe com economia: 379 ms → 78 ms, 634 → 482 draws, 294.336 → 227.520 primitivas. O ranking medido, do mais caro ao mais barato, é escala interna, passadas de sombra, bloom. Física e o laço do piso não aparecem. O vulcão é mais lento do que a contagem de primitivas sugere (lava translúcida); o clima dele não foi unificado com os outros mapas.

O modo econômico não troca céu, sol, névoa nem paleta. Reduz a vista 3D a 75% com FSR, desliga MSAA e SMAA, encurta a sombra para uma casca de no máximo 48 m e desliga o bloom. Partículas novas saem pela metade, com piso de 4. A preferência já existia, grava no mesmo arquivo e vale sem reiniciar. Se o menu gráfico ficar abaixo de 45 FPS, um aviso único aponta essa opção; não a liga sozinho. Em headless o aviso não arma.

Fora do preset, escombros e o ragdoll deixam de projetar sombra (corpos que se movem sujam o mapa de sombra todo quadro) e a retícula só redesenha enquanto o recuo ou o acerto ainda animam. Isso não aparece nas vistas paradas.

### Reproduzir na MX350

No notebook, com o console do Godot 4.7.2 e o jogo em Vulkan Mobile (confira que o log não caiu para llvmpipe):

```bat
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 1280x720 res://tests/visual_review.tscn -- --arena=island --view=ground --frames=24 --output=art-review/performance/island-ground.png
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 1280x720 res://tests/visual_review.tscn -- --arena=island --view=ground --frames=24 --economy=on --output=art-review/performance/island-economy.png
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 1280x720 res://tests/visual_review.tscn -- --arena=forest --view=wide --frames=24 --output=art-review/performance/forest-wide.png
```

Partida real, noutro terminal `npm --prefix server start`, depois `godot -- --join --mode=2v2 --arena=island --bots --start --autoplay --fps`. Para a build de release, use `export-exe.bat` e repita; o número de debug não substitui o da exportação.
