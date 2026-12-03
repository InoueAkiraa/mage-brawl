---
name: game-lighting
description: Ajustar luz, céu, fog, contraste e perfis de atmosfera por mapa.
---

# game-lighting

## Quando usar
Ajustar luz, céu, fog, contraste e perfis de atmosfera por mapa.

## Ferramentas e processo
Godot Environment, PanoramaSkyMaterial ou shader de céu, DirectionalLight3D, luzes locais e revisão por câmera. `CitadelArt.apply_environment()` aplica perfil só na Ilha; os maps existentes usam theme. Comece com exposição, key, fill e névoa; confira cristal, silhueta e borda no mesmo renderer. Não depender de GI volumétrica exclusiva do Forward+.

## Padrões técnicos e artísticos / critérios de qualidade
Mobile compatível, um sol com sombra principal, emissões localizadas; manter leitura do combate em mapas claros e sombrios. Não implementar day/night automaticamente sem escopo aprovado. Captura comparável pela mesma câmera.

## Exemplo prático verificável
`python3 tools/art_pipeline/pipeline.py review --renderer mobile --arena island --view ground`.

## Saída e formatos
Perfil Environment, panorama PNG/shader, luzes e capturas.

## Integração
game-art-direction, game-performance, game-visual-review. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
