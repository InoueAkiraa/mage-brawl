---
name: game-shader-development
description: Criar ou ajustar shaders de piso, materiais, magia, decal ou céu na Godot.
---

# game-shader-development

## Quando usar
Criar ou ajustar shaders de piso, materiais, magia, decal ou céu na Godot.

## Ferramentas e processo
Godot shader language e Mobile renderer. Examine client/shaders/arena_floor.gdshader e citadel_floor.gdshader, energy.gdshader e ring.gdshader; use uniforms, sampler hints corretos e local-space para pisos móveis. Preserve layer Vfx.FLOOR_LAYER. Compile rodando cena gráfica, não só import headless.

## Padrões técnicos e artísticos / critérios de qualidade
ALBEDO em espaço correto; normal/roughness como dados; valores limitados, sem branching caro ou técnicas exclusivas sem fallback. Borda, mira, glow e decalques legíveis. Preferir recursos compartilhados.

## Exemplo prático verificável
`python3 tools/art_pipeline/pipeline.py review --arena island --renderer mobile --view detail` e revisar warnings de shader.

## Saída e formatos
.gdshader/.uid, material, parâmetros e capturas.

## Integração
game-texture-production, game-magic-vfx, game-performance. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
