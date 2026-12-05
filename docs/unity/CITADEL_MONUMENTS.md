# Cidadela Astral — quarta passagem de produção

Comparação anterior: [referência no Unity](media/citadel-hero-reference.webp). A torre na revisão anterior era estreita, o piso tinha juntas escuras e repetidas, o metal do instrumento era fino e a silhueta distante consistia principalmente de ilhas cônicas vazias. A prancha aprovada mostra um santuário monumental, pedras esculpidas, guardiões e grandes massas de rocha sob o pavimento. Esta passagem trata essas diferenças diretamente, sem usar a imagem conceitual como textura ou simular uma captura do jogo.

## Modelos originais e composição

| Asset FBX | Triângulos | Papel |
|---|---:|---|
| `hero_observatory` (revisado) | 30.932 | Faces mais largas, cantaria e portal de bronze gravado; quatro grupos de dano. |
| `hero_orrery` (revisado) | 7.012 | Três bandas metálicas de seção real, rebites e cristal facetado; gira como antes e desaparece com o topo. |
| `hero_buttress` | 14.260 | Contraforte com plinto, corpo, lancetas, entablamento, cúpula e quatro grupos de dano. |
| `hero_guardian_astrolabe` | 12.626 | Guardião arcano esculpido, capa, dobras, braço erguido e astrolábio. |
| `hero_guardian_crystal` | 11.898 | Segundo guardião, gesto e cristal distintos; quatro grupos de dano. |
| `hero_staff_fp` | 6.702 | Cajado de madeira entalhada, garras de bronze, incrustações e cristal físico; mão original de três dedos. |
| `citadel_cliff_strata` | 2.084 | Rocha fechada, estratos, cantaria e raízes conectadas. |
| `citadel_cliff_glyph` | 2.232 | Variante com monólito e inscrição luminosa esculpida. |
| `citadel_far_monument_1/2/3` | 3.954 / 3.568 / 4.098 | Ilhas distantes com ruínas, arcos e torres, em três silhuetas. |

Os nove modelos novos e os dois revisados foram exportados e reimportados no Blender 4.3.2, com UV, normais finitas e zero triângulos degenerados. Os geradores `citadel_monuments.py` e `hero_observatory.py` são editáveis e determinísticos; a biblioteca CC0 já auditada é reutilizada em materiais e elementos de ambiente. A mão e o esqueleto original do familiar não são substituídos por modelos de terceiros.

- Quatro volumes de **contrafortes jogáveis** estão no pedestal central, cercando a torre e formando uma silhueta mais larga. Cada caixa mede 2,62 × 7,05 × 2,04 m e tem 185 HP, seus estágios físicos e ID explícito na expansão **local Unity**. Existem quatro corredores diagonais e um circuito externo contínuo. Nenhum dos 37 objetos canônicos, quatro spawns ou raio da arena foi alterado. Os 12 objetos locais periféricos anteriores também continuam.
- Os quatro guardiões existentes reutilizam os mesmos colliders e HP canônicos; os dois modelos alternam pose, orientação e gesto.
- Dez ilhas monumentais foram dispostas entre 66 e 114 m do centro, em alturas variadas. Elas formam a profundidade do horizonte e **não são plataformas jogáveis**: não têm collider, não são pontos de spawn e não lançam sombras caras sobre a arena. Substituem a repetição de massas simples da passagem anterior.
- Vinte blocos de geologia fechada substituem cones e superfícies de scan abertas no perímetro. Raízes e marcas luminosas pertencem à geometria de pedra e os grupos são filhos do setor real que os sustenta. Ao colapsar esse setor, a decoração desaparece junto.

## Piso e materiais

As mesmas 120 unidades físicas da Cidadela continuam usando as alturas, limites, reforços e HP anteriores. Só foi alterada a apresentação: 7 ou 8 pedras irregulares por setor em vez da antiga grade repetida; juntas e chanfros menos profundos; leito mais próximo da superfície e variação pequena da altura visual. O pavimento alterna cinco pigmentos mineralizados correlacionados por região, com detalhe CC0, mapas normais reforçados, fissuras e manchas minerais. O musgo e os tufos curvos seguem as juntas e se concentram em bases protegidas, sem colisão invisível. Os anéis e estrelas de inlay usam uma emissão própria, mais legível, com o mesmo recorte por pedra e perda de geometria nas etapas de dano.

A escarpa principal é calculada a partir de anéis e profundidades contínuos no espaço do mapa, por setor. São meshes visuais sem física extra; as superfícies de colisão permanecem as mesmas. Os braços do observatório, guardiões, chão, arcadas e escarpas mantêm desintegração conforme o dono físico.

O novo shader URP `AstralGem` dá contraste entre faces, reflexos, linhas internas e bordas luminosas nos cristais da Cidadela e no cajado. O mapa mantém hora dourada: luz de preenchimento quente na cantaria, sombras frias, céu e névoa independentes dos demais biomas. O importador de panoramas usa longitude periódica, latitude limitada e mantém a textura de céu sem mipmap, para reduzir a costura vertical de longitude; um traço fino ainda pode aparecer em ângulos técnicos extremos do céu e fica como refinamento de panorama. O novo cristal da coroa conserva seu pulso vivo com amplitude própria. O acabamento pictórico permanente e as cores dos oito elementos permanecem intactos.

## Revisão e comparações reais

- [Concept / antes / depois, composição / terreno / borda](media/citadel-monument-comparison.webp)
- [Vista da aproximação](media/citadel-monument-composition.webp)
- [Vista externa da escarpa](media/citadel-monument-edge.webp) e [inscrição real na rocha](media/citadel-monument-edge-glyph.webp)
- [Arena inteira e destruição](media/citadel-monument-physics.webp)
- [Relatório da captura nativa](media/citadel-monument-report.json)
- [Modelos isolados — Blender, não gameplay](media/citadel-monument-assets.webp)

```sh
python tools/unity_pipeline/pipeline.py bootstrap
python tools/unity_pipeline/pipeline.py player
python tools/unity_pipeline/review_arenas.py --arena island --mode reference --mode composition --mode ground-detail --mode edge --mode edge-glyph --mode overview --mode destruction --frames 20 --glcore --out art-review/citadel-monuments/final
python tools/unity_pipeline/review_citadel.py
```

As capturas `reference`, `composition` e `ground-detail` enquadram o jogador real sem HUD. `reference` mantém o enquadramento histórico para comparação; `edge`, `edge-glyph` e `overview` são câmeras técnicas fora da área jogável e `destruction` exerce dano por autoridade local, não retoque de imagem. A revisão usa OpenGLCore e rasterizador por CPU, não FPS de GPU de hardware-alvo.

Esta é uma nova etapa de fidelidade, não uma declaração de equivalência de pixels ao concept. As silhuetas principais, as inscrições, as transições de materiais e a integração física melhoraram; ainda há diferenças de detalhe esculpido, composição e vegetação, e os demais cinco ambientes requerem revisões próprias. O perfil de desempenho em hardware-alvo e o multiplayer Unity autoritativo continuam pendências.
