---
name: game-environment-design
description: Elevar visual de uma arena existente mantendo fluxo de combate e narrativa ambiental.
---

# game-environment-design

## Quando usar
Elevar visual de uma arena existente mantendo fluxo de combate e narrativa ambiental.

## Ferramentas e processo
Leia client/data/arenas/<id>.json e Arena/Structure. Identifique ponto focal, bordas e cobertura existente. Substitua modelos sob _visual; monte backdrop sem física e localize decoração curta nas bases/rima. Mantenha theme separado. Use a Ilha como referência e valide ground/edge/wide.

## Padrões técnicos e artísticos / critérios de qualidade
Não criar bloqueios não representados no servidor; preservar posição, tamanho, hp, fixed, spawns, hazards e moving floors. Cor/iluminação não deve ocultar perigo. Cada ambiente conta uma história própria.

## Exemplo prático verificável
`python3 tools/art_pipeline/pipeline.py review --arena island --view wide`; teste `res://tests/art_regression.tscn`.

## Saída e formatos
GLBs modulares, shader/material, código visual em Arena e documentação de mood.

## Integração
modular-level-design, game-lighting, game-visual-review. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
