---
name: game-performance
description: Medir e reduzir custo de render/CPU sem mudar o combate.
---

# game-performance

## Quando usar
Orçamento de frame, batching, sombras, partículas e meshes.

## Ferramentas e processo
Player Unity + Profiler; scripts `review_*` e docs em `docs/unity/PERFORMANCE.md`. Compare baseline e alteração na mesma resolução.

## Padrões técnicos e artísticos / critérios de qualidade
FPS em software não substitui GPU alvo. Compartilhe mesh/material; desligue sombra em backdrop.

## Exemplo prático verificável
Build/player com presets Batata/Médio/Alto documentados em `docs/unity/PERFORMANCE.md`.

## Saída e formatos
Relatório de custo e capturas.

## Integração
game-visual-review, modular-level-design. Sem serviços pagos.
