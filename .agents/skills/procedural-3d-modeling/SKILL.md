---
name: procedural-3d-modeling
description: Produzir ou refinar props, módulos, esculturas, arquitetura e modelos estilizados com Blender.
---

# procedural-3d-modeling

## Quando usar
Produzir ou refinar props, módulos, esculturas, arquitetura e modelos estilizados com Blender.

## Ferramentas e processo
Blender 4.3.2 background Python API (sem GPU/add-on). Use Mesh e construtores em tools/art_pipeline/models.py: profile, wedge, block com chanfro, tube, gem e circle. Modele em Z-up, gere UV por projeção em metros, calcule normais, triangule/exporte em GLB. Abra .blend fonte para edição manual se necessário. Geometry Nodes podem ser usados quando forem realmente exportáveis e reproduzíveis; não são requisito do kit atual.

## Padrões técnicos e artísticos / critérios de qualidade
Modelo fechado quando aplicável, sem faces invertidas, escala verificável. Coluna repetida ≤3500 tri; torre ≤20000; estátua ≤10500; mago articulado ≤8500. Use chanfro/nervuras em vez de polígonos densos. Materiais nomes Sandstone/Slate/Bronze/Wood etc.; manter albedo compartilhado.

## Exemplo prático verificável
`blender --background --factory-startup --python tools/art_pipeline/models.py` e `python3 tools/art_pipeline/pipeline.py validate --write-manifest`.

## Saída e formatos
GLB Y-up, UV TEXCOORD_0, .blend e model_stats.json; fonte geradora.

## Integração
game-asset-pipeline, game-environment-design, game-performance. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
