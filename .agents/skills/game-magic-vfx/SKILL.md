---
name: game-magic-vfx
description: Criar ou ajustar VFX elementais, rituais e impactos na Unity.
---

# game-magic-vfx

## Quando usar
VFX de feitiço, ritual, hit e clima ritual.

## Ferramentas e processo
`unity/Assets/BrawlArcano/VFX/` e `Magic/`. Preserve IDs e timings alinhados a `data/spells.json`. Prefira malhas/shaders autorais e áudio de `assets/art/citadel/audio/`.

## Padrões técnicos e artísticos / critérios de qualidade
Legível a 1280×720; orçamento de partículas/luzes; não alterar dano/raio.

## Exemplo prático verificável
`python tools/unity_pipeline/review_spell_production.py`

## Saída e formatos
Prefabs, shaders, áudio e capturas.

## Integração
game-shader-development, game-sound-design, game-performance. Sem serviços pagos.
