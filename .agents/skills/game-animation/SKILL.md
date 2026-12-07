---
name: game-animation
description: Animar familiar, cajado, câmera e reações sem quebrar o movimento autoritativo.
---

# game-animation

## Quando usar
Animar familiar, cajado, câmera e reações de hit/cast/dash.

## Ferramentas e processo
Blender Python para rig/clips quando necessário; runtime em `unity/Assets/BrawlArcano/Player/` e VFX. Separe visual do movimento real; preserve estados alive, cast, hit, dash, interpolação remota e mira.

## Padrões técnicos e artísticos / critérios de qualidade
Exportar rig/animações em FBX/GLB com ações nomeadas e reset pose. Não alterar hitboxes por pose.

## Exemplo prático verificável
Captura de idle/cast/run via `tools/unity_pipeline` review do familiar.

## Saída e formatos
FBX/GLB, clips e capturas.

## Integração
game-character-design, game-visual-review. Sem serviços pagos.
