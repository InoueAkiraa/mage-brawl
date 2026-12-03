---
name: game-animation
description: Criar rig, poses e animações de mago, cajado, partes de estrutura ou efeitos.
---

# game-animation

## Quando usar
Criar rig, poses e animações de mago, cajado, partes de estrutura ou efeitos.

## Ferramentas e processo
Blender Python, Godot AnimationPlayer/Tree quando necessário e código atual Wizard._process e CameraRig._first_person. Separe visual do movimento real; preserve estados alive, cast, hit, dash, interpolação remota e mira. Exportar rig/animações em GLB quando o modelo animado for adotado; usar ações nomeadas, reset pose e clips testados.

## Padrões técnicos e artísticos / critérios de qualidade
Não derivar colisão de mesh animado. Evitar sway que oclua crosshair e latência visual entre cast e evento. Animação em 1ª/3ª pessoa coerente, ciclos sem saltos e efeitos com vida útil.

## Exemplo prático verificável
Rode `godot --path client -- --showcase=fire` e compare pose do cajado em idle/cast numa partida com bots.

## Saída e formatos
GLB modular + rig visual GDScript, GLB animado ou AnimationLibrary/.tscn/.gd; estado/ligação e demonstração.

## Integração
game-character-design, game-multiplayer, game-visual-review. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
