---
name: godot-game-development
description: Trabalhar em cenas, scripts GDScript, imports e execução do cliente Godot 4.7.2.
---

# godot-game-development

## Quando usar
Trabalhar em cenas, scripts GDScript, imports e execução do cliente Godot 4.7.2.

## Ferramentas e processo
Godot CLI, GDScript, .tscn/.tres e testes reais. Inspecione client/project.godot e os scripts antes de editar: Data e Net são autoloads, Game cria Arena, CameraRig e HUD. Use editor headless para importar, rode a cena afetada e revise logs de parse/runtime. Reaproveite CitadelArt e Vfx.

## Padrões técnicos e artísticos / critérios de qualidade
Mantenha Mobile e o contrato com JSON/Colyseus. Não adicione colisão a GLBs puramente visuais. GDScript tipado, sinais e vida útil de recursos corretos; não comite .godot.

## Exemplo prático verificável
`godot --headless --path client --editor --import --quit` e `godot --headless --path client res://tests/art_regression.tscn`.

## Saída e formatos
.gd, .gd.uid, .tscn/.tres, .import versionados; logs de teste não versionados.

## Integração
game-multiplayer, game-asset-pipeline, game-performance. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
