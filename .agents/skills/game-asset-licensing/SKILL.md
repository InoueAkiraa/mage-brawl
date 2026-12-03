---
name: game-asset-licensing
description: Analisar origem/licença de qualquer asset, add-on, modelo, textura ou áudio antes de integrar/publicar.
---

# game-asset-licensing

## Quando usar
Analisar origem/licença de qualquer asset, add-on, modelo, textura ou áudio antes de integrar/publicar.

## Ferramentas e processo
Leia docs/ASSET_LICENSES.md, licencia individual e condições de distribuição comercial/source. Registre origem, autor, licença, hash e atribuições; `pipeline.py validate` compara assets originais com manifesto. Priorize geração original/CC0/permissiva. Não usar coleção paga ou exportar restrita. Se licença indefinida, não adicionar.

## Padrões técnicos e artísticos / critérios de qualidade
Não presumir que repo público é licença permissiva. Obssidian não pode ser publicado como source e está opcional; não criar fork/PR que redistribua histórico restrito sem confirmação do mantenedor. Preservar créditos CC BY, validar pesos de modelo separadamente.

## Exemplo prático verificável
`python3 tools/art_pipeline/pipeline.py validate`; revisar `docs/asset_manifest.json` e `docs/ASSET_LICENSES.md` antes de cada publicação.

## Saída e formatos
Registro de origem/licença/hash e atribuições, manifesto e decisão de inclusão.

## Integração
game-asset-pipeline, game-sound-design, game-art-direction. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
