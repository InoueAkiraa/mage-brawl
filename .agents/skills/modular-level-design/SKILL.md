---
name: modular-level-design
description: Planejar novos kits reutilizáveis de paredes, colunas, arcos, pisos e composição de arenas.
---

# modular-level-design

## Quando usar
Planejar novos kits reutilizáveis de paredes, colunas, arcos, pisos e composição de arenas.

## Ferramentas e processo
Blender models.py, JSON de arena e Godot. Catalogar módulo por kind, dimensões e pivô; combinar elementos com envelopes coerentes. Não editar layout do servidor quando objetivo for apenas arte. Para feature futura de layout, coordenar floors, structures e bot pathing, testar cliente/servidor juntos.

## Padrões técnicos e artísticos / critérios de qualidade
Metros, módulos encaixáveis e encaixes de piso/parede sem degraus invisíveis. Parede e coluna de cobertura continuam bloqueando na mesma caixa/cilindro. Uso repetido de materiais/mesh e UVs consistentes.

## Exemplo prático verificável
Consultar `tools/art_pipeline/source/model_stats.json`, adicionar um módulo a models.py, validar e testar numa arena offline.

## Saída e formatos
GLB com pivô e envelope, catálogo e, só se autorizado, atualização JSON compartilhada.

## Integração
game-environment-design, procedural-3d-modeling, game-multiplayer. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
