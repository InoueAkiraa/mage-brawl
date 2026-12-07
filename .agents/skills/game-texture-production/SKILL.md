---
name: game-texture-production
description: Produzir albedo/normal/roughness determinísticos sem serviços pagos.
---

# game-texture-production

## Quando usar
Novas superfícies PBR ou ajuste de tiling.

## Ferramentas e processo
`tools/art_pipeline/textures.py` (NumPy/SciPy/Pillow). Pinturas-fonte em `source/painted` com periodização determinística. Avalie tiling no player Unity.

## Padrões técnicos e artísticos / critérios de qualidade
Seeds fixos; normal a partir de altura periódica; roughness separada. Sem modelo/serviço pago.

## Exemplo prático verificável
`python3 tools/art_pipeline/pipeline.py generate textures` e captura Unity.

## Saída e formatos
PNG albedo/normal/roughness + hashes.

## Integração
game-shader-development, game-asset-pipeline. Sem serviços pagos.
