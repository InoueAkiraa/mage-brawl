---
name: game-texture-production
description: Criar materiais seamless, mapas PBR e tratamentos de superfície do kit.
---

# game-texture-production

## Quando usar
Criar materiais seamless, mapas PBR e tratamentos de superfície do kit.

## Ferramentas e processo
Python NumPy/SciPy/Pillow em tools/art_pipeline/textures.py. Para flagstone/sandstone/céu, mantenha as pinturas originais em source/painted e a periodização determinística. Use ruído periódico map_coordinates(mode=grid-wrap) com seeds fixos; albedo com variação de cor, normal a partir de diferenças periódicas de altura, roughness separada. Avalie a textura ampliada e a repetição dentro da Godot. Não usar modelo/serviço pago. Material Maker é opção futura, não dependência.

## Padrões técnicos e artísticos / critérios de qualidade
Albedo sRGB, normal tangent +Y, roughness linear. 512² para pedra, slate, metal, madeira, pano e musgo; 1024² flagstone. Veios suaves, detalhes em chanfros, textura de pedra coerente e sem emendas; não use foto-realismo.

## Exemplo prático verificável
`python3 tools/art_pipeline/pipeline.py generate textures`; revise `flagstone_albedo.png` e screenshot detail.

## Saída e formatos
PNG albedo/normal/roughness + entrada no catálogo/manifesto.

## Integração
game-art-direction, game-shader-development, game-asset-pipeline. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
