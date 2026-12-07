---
name: game-lighting
description: Ajustar Environment, key/fill, névoa e céu por arena na Unity URP.
---

# game-lighting

## Quando usar
Ajustar iluminação e atmosfera de uma arena.

## Ferramentas e processo
Perfis URP por arena em builders/`World` da Unity. Cada mapa tem mood próprio — não copiar a Cidadela para os outros. Comece com exposição, key, fill e névoa; confira silhueta e borda no player real.

## Padrões técnicos e artísticos / critérios de qualidade
Perigo e cobertura legíveis; sem GI volumétrica obrigatória.

## Exemplo prático verificável
`python tools/unity_pipeline/review_lighting.py`

## Saída e formatos
Perfis de luz, shaders de céu e capturas.

## Integração
game-environment-design, game-visual-review. Sem serviços pagos.
