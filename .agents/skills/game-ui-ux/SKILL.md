---
name: game-ui-ux
description: Criar ou revisar menu, Grimório, HUD, placar, retícula e estados de partida.
---

# game-ui-ux

## Quando usar
Criar ou revisar menu, Grimório, HUD, placar, retícula e estados de partida.

## Ferramentas e processo
Godot Control/CanvasLayer, Menu, Hud e Game.Crosshair. Leia layout e sinais existentes antes de mexer: conexão, seleção de arena, spellbar, cooldown, mana e placar refletem Data e Net. O MenuKit fornecido foi integrado em res://arcano_menu/ após ler docs/PROMPT_PARA_IA.md; preservar os PNGs originais, ArcaneTitle, preferências e contrato do Menu. Prototipe no próprio jogo; teste resoluções 1280×720 e 1600×900. Preserve texto português e acessibilidade por contraste.

## Padrões técnicos e artísticos / critérios de qualidade
Não esconder informação de equipe, mana, recarga, perigo ou mira. Paleta neutra e acento elemental, foco/navegação claros; não transformar a UI numa escola/cartoon. Preservar fluxo de lobby.

## Exemplo prático verificável
`godot --path client` para menu, e `-- --join --bots --start` com servidor local para HUD.

## Saída e formatos
Control/.tscn/GDScript, ícones originais/licenciados e capturas de estados.

## Integração
game-art-direction, game-multiplayer, game-visual-review. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
