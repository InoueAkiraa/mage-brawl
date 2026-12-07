---
name: modular-level-design
description: Montar arenas com módulos visuais sem alterar envelopes de colisão.
---

# modular-level-design

## Quando usar
Decorar ou modularizar uma arena existente.

## Ferramentas e processo
`tools/art_pipeline/models.py`, JSON em `data/arenas/`, builders Unity em `World/`. Catalogar módulo por kind, dimensões e pivô. Não editar layout do servidor quando o objetivo for só arte.

## Padrões técnicos e artísticos / critérios de qualidade
Envelopes coerentes com o JSON; backdrop sem física falsa.

## Exemplo prático verificável
Validar JSON + captura da arena no player Unity.

## Saída e formatos
GLB/FBX, prefabs e notas de mood.

## Integração
game-environment-design, game-performance. Sem serviços pagos.
