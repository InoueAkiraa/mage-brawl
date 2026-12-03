---
name: game-magic-vfx
description: Produzir feedback visual de lançamento, projétil, impacto, zona, destruição e status de magia.
---

# game-magic-vfx

## Quando usar
Produzir feedback visual de lançamento, projétil, impacto, zona, destruição e status de magia.

## Ferramentas e processo
Use Vfx, ArcaneVfx, PackFx e dados spells.json; Game recebe eventos autoritativos de impacto/estado. Preserve direção +Z do projétil, duração e escala esperada. Use shaders existentes, GPUParticles3D, material compartilhado, antecipação e dissipação. Pacote restrito é opcional e não publicado; fallback procedural permanece obrigatório.

## Padrões técnicos e artísticos / critérios de qualidade
Não mudar dano, cooldown, hitbox, mana ou protocolo por estética. Cor por elemento, efeito de próprio jogador não cobre câmera; limites de vida de partículas/destroços. Testar --nopacks e ausência de Obssidian.

## Exemplo prático verificável
`godot --path client -- --showcase=fire --nopacks --screenshot=art-review/fire.png --after=3` (renderer gráfico).

## Saída e formatos
.tscn/.gd/.gdshader, assets originais, captura de lançamento/impacto.

## Integração
game-shader-development, game-sound-design, game-performance. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
