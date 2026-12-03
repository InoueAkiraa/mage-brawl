---
name: game-asset-pipeline
description: Criar, importar, regenerar, catalogar ou substituir assets visuais/áudio do projeto.
---

# game-asset-pipeline

## Quando usar
Criar, importar, regenerar, catalogar ou substituir assets visuais/áudio do projeto.

## Ferramentas e processo
Blender CLI, Python, Godot import e pipeline.py. Defina tipo, medidas, material e origem; gere no diretório do kit; valide UV/triângulos/materiais e hash; importe Godot; instancie pelo catálogo; capture a cena real. GLBs usam materiais nomeados do CitadelArt, não texturas repetidas. Registre licença antes de importar recurso externo.

## Padrões técnicos e artísticos / critérios de qualidade
Pivô na base, metros, Y-up na Godot; texturas comuns 512², piso 1024²; nomes estáveis em inglês; não duplicar assets. Integridade por SHA-256 e orçamento. Para ampliar catálogo ajuste validação e manifesto.

## Exemplo prático verificável
`python3 tools/art_pipeline/pipeline.py generate all` seguido de `python3 tools/art_pipeline/pipeline.py validate`.

## Saída e formatos
.glb + .png + .wav; fonte .blend/geradores, docs/asset_manifest.json e .import.

## Integração
procedural-3d-modeling, game-texture-production, game-asset-licensing. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
