# Ruínas no Céu — calcário, portais e mar de nuvens

[Concept dos seis mapas](../reference/six-arena-mood-sheet.png) · [Critérios de fidelidade](FIDELITY_TARGETS.md)

## Direção de ambiente

A prancha mostra um céu ensolarado, ilhas suspensas de calcário em estratos e vegetação, portais ornamentados, máquinas de bronze e cascatas mergulhando em nuvens. A primeira passagem tinha pouca variedade de rocha e ruínas distantes com silhueta muito simples. Esta revisão cria um kit arquitetônico e geológico específico, com tom quente de pedra contrastando com azul atmosférico, e transforma o fundo em uma paisagem tridimensional de nuvens e ilhas. Não há imagens de concept aplicadas sobre as malhas, nem cópia de conteúdo de outro jogo.

## Kit de produção

Todos os modelos são FBX produzidos no Blender com geometria real, UV e validação de reimportação. São onze modelos autorais, 26.994 triângulos combinados e nenhum triângulo degenerado após a reimportação. A geração inclui quatro grupos de dano nos pilares e relicário.

| Modelo | Função |
|---|---|
| `hero_sky_pier` | 2.414 triângulos; cantaria com bases, capitéis, nervuras, bronze, cristais e hera, em quatro etapas. |
| `hero_sky_relic` | 962 triângulos; pedestal ornamentado, anel e cristal ciano, em quatro etapas. |
| `sky_carved_vault` | 2.758 triângulos; portal aberto com aduelas de pedra, relevos, guarnição, bandeira geométrica e folhas. |
| `sky_limestone_cliff_1/2` | 1.682 triângulos cada; falésias fechadas em estratos, veios, protrusões de calcário, raízes e musgo. |
| `sky_scenic_island_1/2` | 2.990/2.506 triângulos; ilhas de ruína completas: rocha em camadas, terraços, escadas, colunas, arco ou parede partida e inscrições. |
| `sky_cloud_bank_1–4` | 3.000 triângulos cada; massas de vapor tridimensionais a partir de campos de metaballs unidos, simplificadas e suavizadas. |

O importador distingue mapas PBR repetíveis de panoramas: o teste protege a repetição U/V e mipmaps do calcário, e o clamp da latitude no céu. A textura de calcário deriva dos mapas CC0 de rocha/alvenaria já registrados; o campo de densidade de vapor é procedural; o panorama de Ruínas combina o céu CC0 com as nuvens autorais do projeto, separadamente do céu da Geleira. Inventário e hashes em [asset_inventory.json](asset_inventory.json). O processo não depende de créditos pagos.

## Física e composição

- As nove plataformas e quatro deslocamentos canônicos continuam intactos. O chão permanece dividido em 76 setores, com formas físicas que acompanham a plataforma móvel. Quatro estratos conectados de calcário são amarrados à mesma malha por coordenadas locais, de modo que cada perda de setor remova também sua geologia, guarnição, vegetação e mecanismos suspensos.
- Três pequenos degraus de calcário, com 0,17 m entre as duas camadas superiores, têm colisores de malha exatamente iguais às superfícies renderizadas. Estão no núcleo reforçado dentro do raio de 2,30 m e não atravessam os vãos. O cristal central está assentado no nível físico superior (0,59 m).
- Os 17 volumes canônicos e oito pilares locais preservam o campo de combate; os cinco arcos abertos requerem o topo íntegro de dois suportes físicos. As fundações das colunas canônicas que excedem o raio jogável ficam abaixo do piso, sem superfícies de passagem falsas.
- Cinco nascentes em cascata têm malha em fitas cruzadas, fluxo animado e proprietário de terreno. A água parte da lateral abaixo da superfície real; é atmosfera, não perigo fictício.
- As 14 ilhas de ruína distantes e 42 massas de nuvens em quatro camadas são cenográficas, explicitamente sem colisores. O céu e a iluminação solar pertencem só a esta arena. Rituais continuam usando o sistema existente de tint, fog e céu temporário.

## Orçamento geométrico

O conjunto passa de 435.448 para 484.793 triângulos instanciados no prefab (aumento de 11,3%) e de 433 para 451 renderers. A maior profundidade visual vem de modelos de ilha inteiros e nuvens agrupadas, e não centenas de props independentes. O shader de vapor usa uma só amostra de textura para a densidade, iluminação suave e transparência nas bordas. Perfil em GPU-alvo ainda é um gate.

## Reprodução

```sh
python tools/unity_pipeline/pipeline.py prepare
python tools/unity_pipeline/pipeline.py verify
python tools/unity_pipeline/pipeline.py build
python tools/unity_pipeline/pipeline.py editmode
python tools/unity_pipeline/pipeline.py playmode
python tools/unity_pipeline/pipeline.py player
python tools/unity_pipeline/review_arenas.py --arena sky --mode reference --mode sky-crossing --mode sky-edge --mode overview --mode sky-break --glcore --frames 20 --out art-review/sky-production/final
python tools/unity_pipeline/review_sky.py
```

[Comparação com concept](media/sky-production-comparison.webp) · [Modelos no Blender](media/sky-production-assets.webp) · [Travessia e destruição](media/sky-production-physics.webp) · [Frames nativos](media/sky-production-report.json) · [Inspeção estática](media/sky-production-inspection.json).

O gate visual ainda é iterativo: a simulação de nuvens é uma aproximação de volume estilizado, não ray marching volumétrico físico. A revisão precisa continuar comparando escala de arquitetura, detalhe das pedras, vegetação de perto, atmosfera e efeitos em jogabilidade humana. A qualidade final em GPU real e o multiplayer integrado permanecem pendentes.
