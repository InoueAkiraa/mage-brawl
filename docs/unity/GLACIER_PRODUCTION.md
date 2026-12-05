# Geleira Partida — segunda passagem de produção

A prancha aprovada pede um santuário glacial antigo, montanhas alpinas, escarpas de gelo azul, placas de pedra sobre neve e fendas que realmente separam as plataformas. A primeira passagem tinha as dez superfícies físicas e os perigos corretos, mas as montanhas ainda eram cones, as faces de gelo tinham pouca profundidade e o padrão de neve ocupava lajes inteiras de modo uniforme. A nova passagem aborda precisamente esses pontos.

## Modelagem original

| FBX | Triângulos | Uso |
|---|---:|---|
| `hero_glacier_gateway` | 11.138 | Portal selado circular, cantaria, compassos e frisos de gelo; quatro estágios. |
| `hero_glacier_wing` | 2.752 | Contrafortes de pedra e neve, com cristal e estágios de dano. |
| `hero_glacier_pier` | 2.258 | Pilar de cantaria mineral congelada, gelo e runas, quatro estágios. |
| `glacier_ice_cliff_1/2` | 1.238 / 1.370 | Variantes fechadas de escarpa, neve compactada, fraturas e pingentes. |
| `glacier_massif_1/2/3` | 8.192 cada | Maciços alpinos com topografia real, vários picos, cumes, vertentes e distribuição de neve/rocha. |
| `glacier_massif_low_1/2/3` | 3.200 cada | As mesmas três formas a resolução reduzida para o segundo plano. |

Os onze FBX são produzidos pelo script `tools/unity_pipeline/glacier_production.py` e reimportados no Blender. As montanhas não são imagens em planos e não usam uma única malha cônica esticada. O gerador trabalha com múltiplos picos, ruído direcional e cristas erodidas, atribuindo neve conforme altitude, inclinação e regiões de exposição. As três silhuetas são instanciadas em dois níveis de distância; cinco maciços próximos usam a resolução integral e cinco distantes usam as versões de 3.200 triângulos. O shader reduz avaliações de ruído de superfície em relação à primeira revisão para conservar o orçamento.

O portal anterior dá lugar a uma moldura de cantaria circular, um selo celeste de bronze e gelo, neve no entablamento, pingentes e piers. Os 12 volumes canônicos não são alterados, inclusive seus HP. Dois contrafortes novos, com envelope de 1,66 × 5,20 × 1,82 m e 165 HP, são uma expansão local Unity explícita, como o santuário anterior. A Geleira agora tem 15 coberturas locais (12 canônicas e três da expansão do treino). Os dois braços do grande arco congelado continuam quebrando conforme os topos dos piers canônicos; as novas camadas de neve, gelo e pingentes acompanham o mesmo dono.

## Materiais e terreno real

- O shader URP `GlacierStrata` usa pigmentos de gelo profundo, bandas de estratos, fraturas, frio translúcido estilizado, luz e neblina do ambiente. As variantes de material distinguem escarpa, gelo profundo e arestas de geada. Não substitui os materiais de gelo dos feitiços.
- Quatro mapas PBR 1024² derivados dos recursos já auditados CC0 `glacier_strata` e `glacier_snow` são produzidos de maneira determinística pelo script `glacier_material.py`: cor, normais, metallic/smoothness e oclusão. Os hashes e as fontes ficam no inventário. A textura usa fissuras e acumulação mineral, não a imagem da concept art.
- Em vez de cobrir lajes inteiras de branco aleatoriamente, cada laje tem ombros de neve geometricamente elevados, de borda variável, com mais acumulação perto do limite de uma floe. Os ombros pertencem ao mesh de cada estágio de dano. Os quatro estratos da base usam coordenadas compartilhadas nas bordas do setor, com gelo azul mais profundo.
- O modelo de escarpa fechado substitui superfícies abertas esticadas. Cada bloco da borda acompanha o setor físico proprietário e desaparece com seu colapso.
- As dez superfícies, três pontes estreitas, seis spawns, raios, rotações e fendas físicas originais permanecem intactas. Nenhuma malha de cenário introduz ponte invisível ou colisão nas montanhas.
- A nova amostragem panorâmica URP usa derivadas de longitude periódica e mantém a geometria do céu fixa. A orientação e exposição dos panoramas continuam próprias de cada mapa. Um traço pontilhado fino ainda aparece em alguns enquadramentos em llvmpipe; não considerar a costura aprovada até validar o céu em GPU física ou migrar para um passe fullscreen. A atmosfera alpina recebe maior preenchimento frio e luz solar levemente quente, sem impor esse mood aos demais mapas. As partículas de neve e o acabamento permanente do jogo permanecem.

## Revisão dentro do jogo

- [Concept, antes e depois, aproximação, fendas e vista geral](media/glacier-production-comparison.webp)
- [Destruição real e fendas físicas](media/glacier-production-physics.webp)
- [Modelos isolados renderizados no Blender](media/glacier-production-assets.webp)
- [JSON da captura nativa](media/glacier-production-report.json)

```sh
python tools/unity_pipeline/pipeline.py bootstrap
python tools/unity_pipeline/pipeline.py player
python tools/unity_pipeline/review_arenas.py --arena glacier --mode reference --mode glacier-bridge --mode glacier-edge --mode overview --mode glacier-break --frames 20 --glcore --out art-review/glacier-production/final
python tools/unity_pipeline/review_glacier.py
```

Os modos `reference` e `glacier-bridge` usam a câmera do jogador real; `glacier-edge`, `overview` e `glacier-break` são enquadramentos técnicos da cena nativa. O teste de ruptura exerce dano no setor e em um pilar pelo SpellCombat; a captura não é uma imagem pintada ou retocada. O ambiente de revisão é software llvmpipe, não uma medição de desempenho da GPU-alvo.

A fidelidade ainda é uma meta em evolução. O próximo gate é revisar os demais biomas, testar partidas humanas e GPU real, e aprofundar matéria mineral e detalhe esculpido onde a comparação revelar diferença.

## Orçamento de produção

O catálogo registra 433 recursos (171 modelos e 196 texturas). O inventário prévio ao build conta 261 renderers, 259 MeshFilters e 294.266 triângulos instanciados no prefab da Geleira; não é medição de triângulos visíveis por frame. As cinco versões distantes reduzem aproximadamente 24.960 triângulos em relação a usar as dez malhas de resolução integral. O inspetor agora calcula essa métrica para todos os seis mapas, permitindo atacar os gargalos — especialmente a densidade da Floresta — em passagens posteriores.

[JSON do inspetor Unity por arena](media/glacier-production-inspection.json).
