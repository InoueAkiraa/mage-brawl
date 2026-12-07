---
name: game-visual-review
description: Auditar o resultado no player Unity, criar screenshots comparáveis e decidir refinamentos.
---

# game-visual-review

## Quando usar
Auditar o resultado dentro do jogo, criar screenshots comparáveis e decidir refinamentos.

## Ferramentas e processo
Use `tools/unity_pipeline/pipeline.py player` e scripts `review_*` (ilhas, iluminação, grimório, fenômenos). Capture baseline no mesmo commit/resolução. Verifique câmera, materiais, normal maps, silhueta, contraste, fundo, repetição, escala e borda. Não confundir conceito/Blender com render real.

## Padrões técnicos e artísticos / critérios de qualidade
Registrar versão do Editor e limitações do ambiente. Sem erro de shader/C#; nenhum arquivo ausente. Testar as seis arenas e destruição/restauração; recapturar depois de correções.

## Exemplo prático verificável
```sh
python tools/unity_pipeline/pipeline.py player
python tools/unity_pipeline/review_lighting.py
```

## Saída e formatos
PNG/WebP de screenshot, logs, relatório antes/depois.

## Integração
game-art-direction, game-performance, game-environment-design. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md`. Sem serviços pagos.
