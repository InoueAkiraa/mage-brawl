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

As opções `--shadow-mode`, `--shadow-distance`, `--lod-bias` e `--frames` existem somente na cena de revisão; não alteram configuração do jogo. O teste também informa mediana e p90 do tempo entre quadros. Para Floresta, troque `--arena=forest --view=wide`. A regressão verifica a política de sombras por arena e o contrato de física/destruição original. `pipeline.py validate` e `pipeline.py check-game` passaram após aplicar o perfil; os modelos, a física, os eventos de jogo e o servidor permanecem intocados.
