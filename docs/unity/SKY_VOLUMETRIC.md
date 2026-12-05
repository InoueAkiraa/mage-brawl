# Ruínas no Céu — mar de nuvens, guinchos e níveis caminháveis

[Concept original](../reference/six-arena-mood-sheet.png) · [Produção anterior](SKY_PRODUCTION.md) · [Iluminação integrada](INTEGRATED_LIGHTING.md)

## Intenção

A versão `abaeef2` preservava as plataformas, mas as nuvens pareciam sólidos brancos e havia pouca continuidade entre ruínas. A referência pede cúmulos macios com luz quente, sombra azul e profundidade, estratos rochosos, hera sob as bordas, escadas e bronze. Esta passagem melhora a atmosfera e a geometria, mantendo o percurso canônico.

## Mar de nuvens tridimensional

- Campo procedural original periódico de **64 × 64 × 64 voxels**, quatro canais de densidade (Worley, fBm, cobertura e erosão). Atlas linear 512² convertido CPU-side pelo Builder em Texture3D RGBA8 com mipmaps e repetição. Não é uma textura de placa nem imagem de concept.
- O passe de perspectiva aérea reconstrói o raio da câmera, intersecta o meio e integra densidade Beer–Lambert de frente para trás, com duas amostras de sombra em direção ao sol real, cor quente de luz, sombra azulada, dispersão de distância e vento em coordenadas de mundo. Uma segunda passagem da densidade usa cobertura variável, topo irregular, canais de erosão e sombras de profundidade para separar os cúmulos sem transformar o mar em uma placa opaca. A marcha é limitada a 232 m e 22 passos adaptativos, e ignora o trecho anterior à camada.
- A profundidade opaca corta a integração: não há uma superfície branca sobre jogador, piso ou construções à frente. Dentro de 45 m da arena a nuvem fica abaixo de −5,5 m; bancos distantes podem elevar-se. Não há collider, trigger ou dano. Os 42 volumes de malha e quatro FBX anteriores foram retirados. Apenas o Céu ativa a densidade; dispositivos sem Texture3D usam o panorama. A direção artística não virou uma opção desligável.
- As cascatas perdem opacidade na altura do vapor. O clima ritual continua na autoridade existente: tinta do clima aplicada à nuvem, densidade ampliada pela Era Glacial e restauração de parâmetros no término.

## Pedra, hera e arquitetura

Dois materiais CC0 oficiais Poly Haven — [sandstone_cracks](https://polyhaven.com/a/sandstone_cracks) e [mossy_sandstone](https://polyhaven.com/a/mossy_sandstone) — foram baixados com albedo, normal GL, roughness e AO 1k; MD5, SHA-256, URLs, autoria e licença verificados. Grade de arenito iluminado, sombra mineral nos estratos e musgo na alvenaria. [Proveniência](../../tools/unity_pipeline/third_party/sky-surfaces/NOTICE.md). Fontes e geradores permitem reconstrução offline.

Novos fragmentos minerais oblíquos quebram a silhueta de placas. Dois modelos de hera possuem caules e folhas dobradas reais, com material de transmissão já integrado. Adornos suspensos seguem os setores físicos, inclusive móveis. Três variantes de ilhas de ruínas incluem cantaria, degraus, pilares, arcos partidos, bandeiras e glifos; 18 ilhas de fundo e seis cascatas cenográficas são não físicas.

## Estruturas físicas

- As nove superfícies, quatro trajetórias, 17 volumes canônicos e quatro spawns XZ intactos. O núcleo mantém as três cotas anteriores; as quatro ilhas estáticas exteriores recebem cursos de pedra de 0,17 / 0,335 / 0,50 m acima de seu relevo, recortados por setor, sem escada sobre o vão nem sobre o transportador.
- As bases das portadas exteriores acompanham a cota superior. Malha visual e física idênticas nos degraus; colapso do tile elimina passagem e restauração recupera a peça.
- Quatro guinchos de bronze, novas coberturas locais do treino (HP 95, cilindro físico). Quatro grupos de dano e roda com eixo separado. O ângulo deriva do deslocamento real do transportador associado; o cabo curva até o setor real do transportador. Destruir o topo retira roda e cabo, mas mantém o colisor até a etapa prevista. Colapsar o setor móvel também retira o cabo. É apresentação de movimento, não corda de locomoção, ponte ou hazard.
- O terreno anterior, os cinco arcos de vínculo duplo e as cinco cascatas pertencentes aos setores mantêm suas regras.

## Reprodução

```sh
python tools/unity_pipeline/pipeline.py prepare
python tools/unity_pipeline/pipeline.py verify
python tools/unity_pipeline/pipeline.py build
python tools/unity_pipeline/pipeline.py editmode
python tools/unity_pipeline/pipeline.py playmode
python tools/unity_pipeline/pipeline.py player
python tools/unity_pipeline/review_arenas.py --arena sky --mode reference --mode sky-crossing --mode sky-clouds --mode sky-clouds-clear --mode sky-horizon --mode sky-approach --mode sky-winch --mode sky-winch-break --mode sky-edge --mode sky-break --glcore --frames 20 --out art-review/sky-volumetric/final
python tools/unity_pipeline/review_sky_volumetric.py
```

O modo `sky-clouds-clear` é comparação técnica na mesma câmera sem o campo de densidade. Não é uma configuração para o jogador. A avaliação mede capturas reais, estado/colisão e custo; não inventa uma porcentagem de fidelidade.

## Inspeção de produção

- Catálogo: 537 ativos, 217 modelos, 254 texturas; onze FBX da etapa somam 30.674 triângulos, exportados/reimportados no Blender 4.3.2 com UV, normais finitas e zero degenerações.
- 32 fragmentos de degrau nos quatro pisos estáticos, 37 heras suspensas, 18 ilhas cenográficas, seis cascatas de fundo e cinco vinculadas aos setores.
- Prefab do Céu: 490.446 triângulos instanciados, 512 renderers, 508 filtros de malha, 120 colocações da biblioteca, 29 estruturas com estágios e 76 setores. Em todo o conjunto: 245 estruturas, 211 com estágios e 589 setores físicos (223 reforçados). [Inspeção real](media/sky-volumetric-inspection.json). Não é contagem de polígonos visíveis por frame.
- As quatro malhas de nuvens retiradas não são incluídas no catálogo nativo. O pipeline aposenta apenas arquivos previamente catalogados ou derivados conhecidos, e o Builder importa modelos/áudio pela lista verificada. Assim não há dependência de limpar manualmente o cache para reproduzir a cena.

## Revisão nativa e custo

- [Concept, antes e depois](media/sky-volumetric-comparison.webp) · [A/B da densidade](media/sky-volumetric-cloud-ab.webp) · [Degraus, mecanismo e ruptura](media/sky-volumetric-physics.webp) · [Modelos no Blender](media/sky-volumetric-assets.webp).
- Unity 6000.3.30f1: build Linux de 437.916.936 bytes. 7/7 EditMode e 25/25 PlayMode. O teste cobre a densidade 64³ linear, a ativação/restauração por arena, os três níveis exteriores e o caminho físico, derrubada e restauração do último degrau, rotação real da roda e cabo no setor móvel, remoção do cabo com dano da estrutura e colapso do setor.
- Na câmera de referência, a mediana em llvmpipe/OpenGLCore 1280×720 passou de 217,8 ms antes para 256,4 ms na primeira passagem e 265,3 ms na segunda. No ângulo aéreo A/B, 294,0 ms sem densidade e 387,0 ms com densidade. A diferença de pixels com variação superior a 12/255 em pelo menos um canal foi de 47,36%. Esses são números da renderização por software, não uma medida de FPS em GPU nem uma porcentagem de satisfação da concept.
- A imagem ganha separação vertical, silhuetas e luz/sombra dentro das nuvens. Ainda diverge da pintura na escala e riqueza da arquitetura suspensa, na densidade de vegetação e na forma escultórica dos grandes cúmulos. Aceite artístico e perfil em GPU física continuam abertos. O mecanismo não modifica o protocolo de rede.
- [Três climas rituais](media/sky-volumetric-rituals.webp) · [Relatório de confirmação e restauração](media/sky-volumetric-ritual-report.json) · [Dez modos de captura](media/sky-volumetric-report.json). Chuva do Fim, Desvio Astral e Era Glacial foram iniciados pela autoridade no mapa Céu; cada um confirmou impacto e céu ativo, a Era cobriu setores de gelo, e todos restauraram céu, névoa e densidade-base. A galeria exibe o clima em execução.
- [Seis arenas neste build](media/six-arena-current-comparison.webp). O pipeline também aprovou as 245 verificações C# do núcleo, a análise sintática de 70 arquivos e os hashes dos 537 ativos.
