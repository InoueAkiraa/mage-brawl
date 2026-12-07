---
name: game-ui-ux
description: Criar ou revisar menu, Grimório, HUD, placar, retícula e estados de partida na Unity.
---

# game-ui-ux

## Quando usar
Criar ou revisar menu, Grimório, HUD, placar, retícula e estados de partida.

## Ferramentas e processo
UI Unity em `unity/Assets/BrawlArcano/UI/` (grimório, HUD, placar). Leia layout e estado existentes antes de mexer: seleção de arena, spellbar, cooldown, mana e placar refletem `data/` e a sessão de treino / Net. Prototipe no Play Mode; teste 1280×720 e 1600×900. Preserve texto português e contraste.

## Padrões técnicos e artísticos / critérios de qualidade
Não esconder informação de equipe, mana, recarga, perigo ou mira. Paleta neutra e acento elemental; foco/navegação claros.

## Exemplo prático verificável
`python tools/unity_pipeline/pipeline.py review_grimoire` e captura de combate do player Unity.

## Saída e formatos
Cenas/prefabs C#, ícones originais/licenciados e capturas de estados.

## Integração
game-art-direction, game-multiplayer, game-visual-review. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md`. Sem serviços pagos.
