---
name: game-character-design
description: Desenvolver silhuetas, magos, criaturas futuras e equipamentos originais.
---

# game-character-design

## Quando usar
Desenvolver silhuetas, magos, criaturas futuras e equipamentos originais.

## Ferramentas e processo
Partir da Art Bible e Wizard._build_art_visual (GLBs modulares com pivôs de membros); o visual do mago não altera CharacterBody3D. Usar Blender para proporções, vestes, chapéus, mão e cajado; preview em primeira e terceira pessoa. Para equipamento local, CameraRig usa _staff, _orb e cor por elemento; preservar esses pontos de animação.

## Padrões técnicos e artísticos / critérios de qualidade
Escala de corpo 1,8 m, eye height 1,62 m; equipe diferenciada por cor e forma legível; não copiar personagens ou criar criatura sem mecânica aprovada. GLB UV e materiais da mesma família.

## Exemplo prático verificável
Consultar modelo staff no .blend; `python3 tools/art_pipeline/pipeline.py review --view detail`.

## Saída e formatos
GLB + fonte Blender; personagem futuro com rig nomeado, equipe e teste de câmera.

## Integração
procedural-3d-modeling, game-animation, game-ui-ux. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
