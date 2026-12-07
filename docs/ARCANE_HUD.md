# HUD arcano — identidade e acabamento

O HUD de combate e o grimório jogáveis estão no cliente Unity (`unity/Assets/BrawlArcano/UI/`).

## Assets

- Quatro ornamentos em `assets/art/hud/` (vida, mana, selo, crista astral), gerados por `tools/art_pipeline/hud_art.py`.
- Tipografia OFL: Marcellus e Alegreya Sans em `assets/fonts/`.
- Pinturas do grimório em `assets/art/grimoire/`.

## Princípios

- Informação de vida, mana, recarga, elemento e mira permanece legível em 1280×720 e 1600×900.
- Acabamento tonal do mundo não deve cobrir a UI; filtros de tela ficam atrás do canvas de combate.
- Paleta neutra com acento elemental; sem esconder perigo de arena ou estado de ritual.
- Não alterar protocolo nem IDs de feitiço para “melhorar” a UI.

## Validação

```sh
python3 tools/art_pipeline/pipeline.py generate hud
python3 tools/art_pipeline/pipeline.py validate
python tools/unity_pipeline/pipeline.py review_grimoire
```

Detalhes de implementação e capturas: [docs/unity/GRIMOIRE_HUD.md](unity/GRIMOIRE_HUD.md).
