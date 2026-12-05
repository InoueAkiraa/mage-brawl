# Floresta Arcana — caminho antigo, raízes físicas e dossel

[Concept original](../reference/six-arena-mood-sheet.png) · [Produção anterior](FOREST_PRODUCTION.md) · [Iluminação integrada](INTEGRATED_LIGHTING.md)

## Direção da terceira produção

A captura de referência após a passagem de iluminação (commit `502452c`) mostrava um claro iluminado, mas uma praça pavimentada grande demais e copas altas esparsas. Na pintura, a rota é estreita, marcada por pedras gastas e terra, vegetação rasteira e raízes, e a ruína é cercada por dois carvalhos monumentais. A meta desta passagem é aproximar essas formas no jogo, sem copiar uma textura do concept para a geometria.

## Material de chão e madeira

Quatro fontes CC0, diretamente da biblioteca oficial Poly Haven, foram selecionadas após comparação das texturas reais: **forest_ground_04**, **forest_ground_06**, **leaves_forest_ground** e **bark_brown_02**. São 16 mapas de origem de 1k com URL, autores, licença, MD5 e SHA-256 verificados. A licença permite uso comercial, modificação e redistribuição. [Avisos e proveniência](../../tools/unity_pipeline/third_party/forest-surfaces/NOTICE.md) · [source lock](../../tools/unity_pipeline/third_party/forest-surfaces/source-lock.json).

A geração offline conserva normal tangent-space, AO e variação mineral dos scans. Cinco conjuntos PBR adaptados: terra compacta, pedrinhas da trilha, folha caída, tapete de musgo e casca antiga. O musgo mistura fontes CC0 e o material do projeto; o canal verde da textura packed guarda AO, o alfa guarda suavidade. O shader `ForestGroundBlend` combina as quatro superfícies do piso pela cor de vértice em RGB (pedrisco, musgo, folhas; terra no restante). A forma da trilha/margem usa coordenadas do próprio mundo, não um grid de materiais. URP PBR recebe luz, sombras e SSAO; quatro albedos, normais e mapas compactados de AO/smoothness, com sampler compartilhado. A revisão de desempenho amostra normal/AO/suavidade somente nas duas camadas dominantes com gradientes explícitos; mantém a mistura de cor das quatro superfícies.

## Solo, raízes e destruição

- O círculo ritual preserva as inscrições de bronze/ciano, mas deixa de ocupar todo o claro. Pavimento além da região central vira uma rota curva de pedras espaçadas, sujeita à mesma geometria de dano. A distribuição de pesos do solo é contínua nas posições dos vértices; terra e pedras se unem sem textura do concept no piso.
- Hummocks/nivelamento local da rota fazem parte do colisor, não uma altura visual inventada. A vegetação baixa e pequenas flores são geometria dos próprios estágios do setor; material de dois lados sem duplicar os triângulos, e sem shadowmap próprio para as folhas rasteiras pequenas; diminui após dano e desaparece quando o setor desaba.
- Raízes baixas expostas: malha de casco orgânico, veios ao longo da curva, material de madeira e musgo. São pedaços aflorados de raízes enterradas, não árvores inteiras isoladas. Cada fragmento cabe inteiramente no terreno proprietário, tem MeshCollider da mesma geometria, sofre fratura visível no primeiro estágio, perde a cobertura no segundo e acompanha a abertura do buraco no terceiro. Restaurar o piso restaura a raiz. O cast que acerta a raiz identifica o TerrainTile real.
- Três degraus no acesso ao templo, com alturas de 0,55/0,72/0,89 m, recortados às células físicas. As bases dos dois pilares da portada estão sobre a cota superior. Se um setor do acesso colapsar, o fragmento de degrau e seu colisor desaparecem juntos. A consulta das superfícies extras é indexada pelo tile proprietário; os terraços independentes continuam funcionando.
- Dois novos pequenos pedestais de cristal reais na borda do claro (HP 40, mesma classe de cristal canônico). A malha autoral de pedra e cristal equipa também os quatro cristais canônicos, com os quatro grupos de dano. Nenhum dos 88 objetos canônicos, quatro spawns ou regras de combate compartilhadas sofreu alteração.

## Escultura do carvalho e arquitetura

A árvore heroica usa agora UV cilíndrica ao longo de tronco e galhos, preservada através dos cortes de estágio; a casca escaneada acompanha o crescimento e as curvas. Novas nervuras entrelaçadas reforçam a base. Galhos arqueados de menor altura e volumes de folha enquadram o céu por cima da praça; cipós e folhas se mantêm acima da cápsula e pertencem ao grupo superior do carvalho. Duas metades do arco central ganharam guarnição de bronze sobre as aduelas. O novo pedestal de cristal tem base fissurada, cornija, runas e pequenos fragmentos facetados. Os onze FBX totalizam 105.656 triângulos (carvalho 54.294, altar 1.206, meia abóbada 576), exportados e reimportados no Blender 4.3.2, UVs e normais finitas, zero triângulos degenerados. Suas fontes procedurais são versionadas.

## Reprodução

```sh
# Opcional: baixar novamente somente as fontes oficiais de material.
# python tools/unity_pipeline/fetch_forest_surfaces.py
python tools/unity_pipeline/pipeline.py prepare
python tools/unity_pipeline/pipeline.py verify
python tools/unity_pipeline/pipeline.py build
python tools/unity_pipeline/pipeline.py editmode
python tools/unity_pipeline/pipeline.py playmode
python tools/unity_pipeline/pipeline.py player
python tools/unity_pipeline/review_arenas.py --arena forest --mode reference --mode forest-path --mode forest-roots --mode forest-root-break --mode forest-approach --mode forest-oak --mode overview --mode forest-break --glcore --frames 20 --out art-review/forest-organic/final
python tools/unity_pipeline/review_forest_organic.py
```

Não se declara fidelidade de 100% pelo número de assets: a comparação deve mostrar o resultado real, desempenho e preservação do gameplay.

## Revisão visual e orçamento

A primeira captura mostrou a praça reduzida e os novos galhos, porém a rota estava deslocada do enquadramento original e a terra ainda muito amarela. A revisão final curva o acesso norte para passar pela posição de referência, concentra musgo nas margens, reduz a escala dos grupos de cogumelos e usa uma luz indireta ligeiramente mais fria. São nove fragmentos de raiz físicos e oito fragmentos de degrau distribuídos nos 170 setores do mapa.

A inspeção estática anterior tinha 1.208.395 triângulos; a primeira produção orgânica chegou a 1.340.368; a revisão final tem **1.297.358 triângulos instanciados**, 1.092 renderers e 98 estruturas (89 em estágios). A remoção de faces duplicadas da vegetação rasteira reduz 43.010 triângulos frente à primeira passagem. Comparada à geometria de 1.958.923 triângulos da antiga produção, a arena ainda tem 33,8% menos triângulos. O novo custo geométrico/material em relação à última versão é real e precisa de perfil em GPU.

Captura em 1280×720, OpenGLCore/llvmpipe, mediana da mesma câmera de referência: 377,1 ms antes, 496,9 ms na primeira passagem orgânica, 469,9 ms na revisão final. A redução de amostras de detalhe e da geometria recuperou parte do custo; o desempenho em software permanece maior que o da versão anterior. Não extrapolar FPS em hardware real.

[Concept e revisão nativa](media/forest-organic-comparison.webp) · [Modelos Blender](media/forest-organic-assets.webp) · [Raízes intactas/fraturadas e destruição](media/forest-organic-physics.webp) · [Inspeção](media/forest-organic-inspection.json) · [Relatório de capturas](media/forest-organic-report.json).

**Validação:** Unity 6000.3.30f1, 7/7 EditMode e 24/24 PlayMode; build Linux 427.669.640 bytes; 245 asserções C# do núcleo aprovadas e 68 arquivos C# sem erros sintáticos. O teste verifica quantidade de modelos e owners, cobertura de pedra do círculo central versus margens, pesos por vértice, plantas nos estágios, três alturas caminháveis, fratura da raiz, retirada do colisor no segundo estágio, buraco no terceiro, restauração e os pedestais de cristal. A arte foi inspecionada em execução; ainda há diferenças de escala monumental, densidade/organicidade das copas, arquitetura e profundidade frente à pintura. GPU-alvo, áudio, playtest humano e multiplayer integrado permanecem em aberto.
