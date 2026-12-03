---
name: game-art-direction
description: Definir ou revisar a direção artística de mapas, personagens, materiais e efeitos de Brawl Arcano.
---

# game-art-direction

## Quando usar
Definir ou revisar a direção artística de mapas, personagens, materiais e efeitos de Brawl Arcano.

## Ferramentas e processo
Art Bible, capturas da Godot e catálogo. Comece por docs/ART_BIBLE.md. Defina uma hierarquia de formas, materiais e três cores-chave antes de mexer no mapa. Escolha o mood por arena; não propague a iluminação da Ilha para o resto. Revise a silhueta em ground/wide e volte ao gerador se um objeto parecer um primitivo provisório.

## Padrões técnicos e artísticos / critérios de qualidade
Fantasia medieval arcana séria e artesanal; sem estética escolar, sem cópia de assets de referência, sem emissão contínua. O ponto focal e a borda permanecem distinguíveis. Mudanças só de arte não alteram JSON de gameplay.

## Exemplo prático verificável
`python3 tools/art_pipeline/pipeline.py review --arena island --view ground` e revise contra a paleta e composição da Art Bible.

## Saída e formatos
Art Bible versionada, referência visual e lista de critérios, não um patch de gameplay.

## Integração
game-environment-design, game-lighting, game-visual-review. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
