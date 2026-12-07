---
name: game-environment-design
description: Elevar visual de uma arena existente mantendo fluxo de combate.
---

# game-environment-design

## Quando usar
Elevar visual de uma arena existente mantendo fluxo de combate e narrativa ambiental.

## Ferramentas e processo
Leia `data/arenas/<id>.json` e builders Unity em `World/`. Substitua modelos sob nós visuais; backdrop sem física; theme separado por mapa. Valide ground/edge/wide no player.

## Padrões técnicos e artísticos / critérios de qualidade
Não criar bloqueios ausentes no servidor; preservar posição, tamanho, hp, fixed, spawns, hazards e moving floors.

## Exemplo prático verificável
Captura wide/ground da arena + `python3 tools/art_pipeline/pipeline.py validate`.

## Saída e formatos
GLB/FBX, materiais e documentação de mood.

## Integração
modular-level-design, game-lighting, game-visual-review. Sem serviços pagos.
