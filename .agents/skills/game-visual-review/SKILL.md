---
name: game-visual-review
description: Auditar o resultado dentro do jogo, criar screenshots comparáveis e decidir refinamentos.
---

# game-visual-review

## Quando usar
Auditar o resultado dentro do jogo, criar screenshots comparáveis e decidir refinamentos.

## Ferramentas e processo
Use tests/visual_review.tscn e pipeline.py review: ground, wide, edge, detail, reference, character, statue; vfx_review.tscn para as oito famílias, fixos. Capture baseline no mesmo commit/renderer/resolução sem menu. Verifique câmera, materiais, normal maps, silhueta, contraste, fundo, repetição, escala, borda e qualidade, depois refine. Para efeitos, use showcase e partida com bots. Não confundir conceito/Blender com render real.

## Padrões técnicos e artísticos / critérios de qualidade
Sempre registrar versão/renderer e limitações. Sem erro de shader/GDScript; nenhum arquivo ausente. Testar seis arenas e cenários de destruição/restauração, recapturar depois de correções. Arte visual coerente por mood.

## Exemplo prático verificável
`python3 tools/art_pipeline/pipeline.py review --view ground --output art-review/ground.png` e `--view detail`.

## Saída e formatos
PNG de screenshot, logs, relatório antes/depois e aprovação explícita antes de expandir.

## Integração
game-art-direction, game-performance, game-environment-design. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
