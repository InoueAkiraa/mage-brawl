# Produção elemental — contato, trajetórias, pós-impacto

Refinamento da apresentação de mundo sobre o sistema de 24 feitiços e os três rituais existentes. O objetivo não é uma cor diferente para o mesmo efeito: a trajetória, matéria, forma, movimento e resultado sobre o ambiente precisam ter identidade. Valores canônicos e protocolos continuam em `client/data`; a Unity não altera alcance, mana, cooldown, HP, formas de colisão ou os resultados de `CombatState` para obter um efeito visual.

## Gramática visual

| Elemento | Trajetória / impacto | Consequência no mundo |
|---|---|---|
| Fogo | Vórtice quente, cauda cônica irregular advectada, meteorito mineral e cinzas, partículas incandescentes. | Fuligem e carvão, fissuras que esfriam, vapor ao atingir água ou gelo. |
| Água | Jato afunilado e estriado, gotas, lâmina de onda encurvada, crista de espuma menos emissiva. | Pedra molhada escurecida, reflexo e ondulações; evapora ao encontrar calor. |
| Trovão | Filamentos e ramificações de brilho branco/dourado, rastro fino de carga. | Cicatriz elétrica ramificada, faíscas que cessam; condução real no ator molhado. |
| Terra | Núcleo mineral, poeira granular, lascas físicas/cosméticas proporcionais ao impacto. | Rachaduras e poeira no piso, estágios sólidos continuam regidos pelos HP. |
| Gelo | Lança facetada, cristais profundos e bordas com geada, muralha formada por cristais sobrepostos. | Geada dendrítica, estilhaços e trincas crescentes da muralha conforme perde HP; congelamento real de atores. |
| Gravidade | Núcleo escuro, anéis com espirais em movimento, partículas e fragmentos orbitais. | Marca comprimida escura, filetes de acreção violeta. |
| Vento | Fitas de ar e pressão, curva de dispersão e rastro sutil. | Estrias de poeira/pressão que dissipam sem simular uma cavidade. |
| Luz | Lança solar, cura/escudo ligados ao estado real, trilha dourada. | Selo dourado que desaparece; não concede cura extra. |

## Resíduos vinculados a superfícies reais

`SurfaceResidue` usa o mesmo MeshFilter do material físico/visual vivo (sem tornar FBX legível em RAM, sem clonar seus buffers). Uma projeção local em coordenadas do próprio mesh, calculada a partir do ponto/normal do contato físico ou do piso efetivamente existente, recorta somente pixels do próprio modelo. Trata degraus, ladrilhos, rochas esculpidas e superfícies de estruturas em vez de desenhar discos flutuantes sobre colliders-proxy. Em plataformas a matriz fica no espaço local e a marca se desloca com a peça. Terreno e estrutura têm revisão de superfície monotônica: a troca ou restauração de uma etapa invalida o efeito anterior, mesmo se ocorrerem no mesmo frame. Não se cria colisor. Um buraco físico não ganha triângulos novos.

Cap fixo de 44 marcas, 180 mil vértices de meshes originais referenciados, 80 draws por número de submeshes; sobreposição igual recente é suprimida, descarte dos mais antigos e remoção automática de 3,8 a 10 segundos. A marca em si não causa dano ou status. Ao sobrepor marcas quentes a água/geada, apenas os resíduos visuais interagem e um puff de vapor é produzido; as reações dos atores continuam sendo as regras reais de `CombatState` (Steam, Conduct, Freeze). As partículas de fratura agora usam material do que quebrou: gelo, madeira, basalto ou alvenaria. As caudas de projéteis já emitidas dissipam por até 0,85 s após contato, sem simulação ou colisão residual.

## Muralha de gelo

O modelo Blender original `fx_ice_wall` agora usa três fileiras de cristais irregulares sobrepostos e pequenas facetas ao pé, removendo o retângulo de fundo e as tiras emissivas repetidas. Três materiais da mesma família no shader `ConjuredIce`: refratância aparente, inclusões, geada, reflexo de facetas e trincas dependentes da integridade. O sólido BoxCollider conserva 4,8 × 0,75 × 2,9 m do feitiço. A perda de HP fica visível sem criar vazios físicos falsos; quando a autoridade destrói a parede, os fragmentos já não colidem. FBX reimportado no Blender: 2.512 triângulos, UVs, normais finitas, zero degenerados.

## Reprodução

```bash
python tools/unity_pipeline/pipeline.py prepare
python tools/unity_pipeline/pipeline.py verify
python tools/unity_pipeline/pipeline.py build
python tools/unity_pipeline/pipeline.py editmode
python tools/unity_pipeline/pipeline.py playmode
python tools/unity_pipeline/pipeline.py player
unity/Builds/BrawlArcano.x86_64 --arena=island --review=spellbook-refined --capture=art-review/world-vfx-refine/native/spellbook.png -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -force-glcore
unity/Builds/BrawlArcano.x86_64 --arena=island --review=spell-flights --capture=art-review/world-vfx-refine/native/flights.png -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -force-glcore
unity/Builds/BrawlArcano.x86_64 --arena=sky --review=rituals --capture=art-review/world-vfx-refine/native/rituals.png -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -force-glcore
unity/Builds/BrawlArcano.x86_64 --arena=island --review=first-person --capture=art-review/world-vfx-refine/native/keeper.png -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -force-glcore
python tools/unity_pipeline/review_spell_production.py
```

O modo de revisão chama a autoridade real por feitiço, isola uma luta de cada vez, documenta o voo (quando existe), contato confirmado e resíduo após dissipação. A revisão específica de voo procura ângulos livres de colliders e bounds dos renderers, escolhe projétil realmente ativo mesmo se outra partícula do leque já atingiu algo e não muda a geometria nem a simulação do feitiço. Não é uma sequência mockup. As capturas e relatório são os critérios desta etapa, não apenas a existência de shaders.

## Gate executado

- Unity 6000.3.30f1: Foundation, build Linux (488.924.020 bytes após recaptura), 9 EditMode + 30 PlayMode, 254 verificações de núcleo C#, 81 arquivos sintaticamente válidos; Blender e catálogo (592 ativos, 224 modelos, 302 texturas) aprovados.
- O teste nativo adicional confirma material/resíduo no mesmo mesh real, ausência de colisor decorativo, reação térmica, descarte na destruição/restauração no mesmo frame, limites de orçamento e vínculo a plataforma móvel.
- Captura nativa isolada dos 24 impactos realmente confirmados. Todos deixaram marcas vivas no frame de pós-impacto (4–26; pico de 40.148 vértices compartilhados e 78 submesh draws, dentro dos caps). O primeiro teste de captura revelou puffs esféricos/forma pouco fluida, resolvidos na segunda passagem; percurso e composição de câmera foram novamente checados. A câmera automática de revisão de voos, distinta da câmera jogável, teve raio de visibilidade 1,0 para os 17 projéteis em recaptura; incluiu leques que já haviam acertado com outra partícula.
- Os três rituais tiveram aviso, impacto, clima e restauração realmente executados nas Ruínas no Céu. A apresentação de chuva de meteoros agora reaproveita o novo meteoro, cauda, cinzas e resíduos.
- **87 capturas nativas** nesta etapa: 65 de grimório (17 voos, 24 impactos, 24 pós-impactos), nove de rituais e 13 de primeira pessoa, incluindo seis conjurações efetivas com o novo cajado, câmera e HUD presentes. As novas formas não voltaram a cobrir integralmente a câmera no jato e meteoro próprios.
- [Galeria de impactos e resíduos](media/elemental-production-all.webp) · [Relatório de todos os feitiços](media/elemental-production-report.json) · [Fogo](media/elemental-production-fire.webp) · [Água](media/elemental-production-water.webp) · [Trovão](media/elemental-production-thunder.webp) · [Terra](media/elemental-production-rock.webp) · [Gelo](media/elemental-production-ice.webp) · [Gravidade](media/elemental-production-gravity.webp) · [Vento](media/elemental-production-wind.webp) · [Luz](media/elemental-production-light.webp) · [Rituais](media/elemental-rituals.webp) ([JSON](media/elemental-ritual-report.json)) · [Primeira pessoa](media/elemental-first-person.webp) ([JSON](media/elemental-first-person-report.json)).

A inspeção gráfica foi feita no executável com llvmpipe/OpenGLCore e não comprova desempenho em GPU-alvo, sensação humana do mouse ou áudio físico. Os efeitos de água e tempestade e materiais decorativos ainda precisam de produção adicional; não considero a qualidade das pranchas 100% atingida.
