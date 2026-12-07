---
name: game-shader-development
description: Criar ou ajustar shaders URP de piso, materiais, magia, decal ou céu na Unity.
---

# game-shader-development

## Quando usar
Criar ou ajustar shaders de piso, materiais, magia, decal ou céu na Unity.

## Ferramentas e processo
Shaders HLSL/ShaderLab em `unity/Assets/BrawlArcano/Art/Shaders/` (e pastas VFX relacionadas). Preserve moods por arena; compile no Editor/player gráfico, não só headless. Materiais URP compartilhados sempre que possível.

## Padrões técnicos e artísticos / critérios de qualidade
Albedo no espaço correto; normal/roughness como dados; sem branching caro sem fallback. Borda, mira, glow e decalques legíveis.

## Exemplo prático verificável
Captura via `python tools/unity_pipeline/pipeline.py player` / `review_*` após alterar o shader.

## Saída e formatos
`.shader` / `.hlsl`, materiais, parâmetros e capturas.

## Integração
game-texture-production, game-magic-vfx, game-performance. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md`. Sem serviços pagos.
