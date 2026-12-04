# Floresta Arcana e Ruínas no Céu — produção de ambiente

> A passagem posterior das três arenas restantes está em [EXTREME_BIOMES.md](EXTREME_BIOMES.md); os números e capturas desta página são históricos.

Referência de produção: [prancha dos seis mapas](../reference/six-arena-mood-sheet.png), [matriz de fidelidade](FIDELITY_TARGETS.md). Nesta passagem a prioridade foi tornar todos os seis mapas acessíveis e criar duas identidades de ambiente independentes, com geometria e física de terreno reais.

## Biblioteca adicional

O download trouxe 188,13 MiB de seis modelos e quatro panoramas do **Poly Haven (CC0)**, com MD5/SHA-256 e autoria registrados. Os derivados game-ready ficam em `tools/unity_pipeline/third_party/biome-library/`, independentemente do cache de download.

- [island_tree_01](https://polyhaven.com/a/island_tree_01) e [island_tree_02](https://polyhaven.com/a/island_tree_02): 1.599.403 e 1.072.213 triângulos nas fontes; 11.580 e 11.535 nos derivados. Tronco e galhos reais simplificados, copas reconstruídas das posições e UVs das folhas originais. Três grupos de dano mais toco separado; material de folha próprio com transmissão de luz estilizada.
- [grass_medium_01](https://polyhaven.com/a/grass_medium_01), [grass_medium_02](https://polyhaven.com/a/grass_medium_02): 22 variantes adaptadas; toco [tree_stump_02](https://polyhaven.com/a/tree_stump_02) e tronco [dead_tree_trunk_02](https://polyhaven.com/a/dead_tree_trunk_02). Todos os 26 FBX foram realmente reimportados no Blender com UVs e normais válidos, zero degenerações.
- Quarenta mapas PBR; quatro panoramas 2048×1024 ([céu solar](https://polyhaven.com/a/kloofendal_38d_partly_cloudy_puresky), [floresta](https://polyhaven.com/a/mossy_forest), [noturno](https://polyhaven.com/a/qwantani_moonrise_puresky), [tempestade](https://polyhaven.com/a/wasteland_clouds_puresky)). Céu solar com campo de nuvens procedural na metade inferior; fotografia florestal suavizada e misturada à neblina.

Catálogo atual: 348 entradas verificadas, 140 modelos, 142 texturas; 84 modelos externos adaptados. Nenhuma dependência paga, nenhum asset de jogo proprietário. A biblioteca inteira anterior de alvenaria/raízes/rochas continua disponível para reutilização.

## Floresta Arcana

- 170 setores reais de solo/rocha, 91 protegidos (árvores de borda fixas, spawns e passagem central), 79 destrutíveis. Desnível natural, pedras irregulares na área ritual e caminhos que passam gradualmente para solo.
- 88 coberturas canônicas; 5 objetos locais para a árvore ancestral e os pilares da ruína. Árvores com tronco/copa e estágios, raízes e tocos; arco sobre dois pilares físicos com cristal suspenso, ocultado quando qualquer suporte perde o topo; cogumelos autorais, samambaias, folhas/gramíneas e rochas de biblioteca.
- Vegetação rasteira ligada aos setores; raízes de árvore ligadas ao estágio inferior. Terreno contínuo de ravinas e colinas, com árvores reais à distância, substitui o contorno isolado da arena na vista geral (paisagem inacessível, não altera o anel jogável). Luz filtrada por feixes suaves no espaço, vaga-lumes e neblina verde. A grade e o material da folha foram revistos após a primeira captura real, que apresentou folhas excessivamente pretas contra fundo muito claro.

## Ruínas no Céu

- Mesmas nove plataformas originais e quatro móveis; 76 setores locais, 20 protegidos (spawns e núcleo), 56 destrutíveis. O terreno, colisor e decoração viajam juntos com cada plataforma, incluindo estágios de dano. Fendas permanecem fendas reais; não há ponte invisível.
- 17 coberturas canônicas; oito pilares locais. Cinco arcos realmente sustentados por pares de pilares, banners, engrenagens dos transportadores, fundações e geologia de suporte. Arcos distantes em ilhas não jogáveis dão escala, sem colisor falso.
- Rocha afunilada contínua por plataforma, arcos abertos, cantaria mais clara, vegetação e céu solar distinto. Após a primeira captura real, foram corrigidas a aparência de lâminas isoladas na base e a claridade excessiva do céu.

## Seleção de arena

As seis definições existentes estão acessíveis por setas no grimório. A sessão troca e desativa a arena anterior antes de criar a próxima, aplica o perfil de atmosfera e conserva as condições de spawn. O modo de revisão recebe `--arena=forest`, `--arena=sky` etc. Scripts reutilizáveis:

```sh
python tools/unity_pipeline/pipeline.py prepare
python tools/unity_pipeline/pipeline.py build
python tools/unity_pipeline/pipeline.py editmode
python tools/unity_pipeline/pipeline.py playmode
python tools/unity_pipeline/pipeline.py player
python tools/unity_pipeline/review_arenas.py --arena forest --arena sky --mode reference --mode overview
```

Para o player em outro sistema, informar `--player /caminho/do/executável`. Ambiente gráfico real obrigatório.

## Evidência das revisões reais

![Floresta Arcana em Unity](media/biome-forest-reference.webp)

![Ruínas no Céu em Unity](media/biome-sky-reference.webp)

[Vista aérea da Floresta](media/biome-forest-overview.webp) · [Vista aérea das Ruínas](media/biome-sky-overview.webp) · [Grimório com seletor](media/biome-forest-lobby.webp) · [Comparação dos seis mapas com a concept](media/six-arena-comparison.webp) · [Relatório de captura](media/biome-review-report.json).

Compare as primeiras capturas reais ([Floresta](media/biome-forest-first-pass.webp), [Céu](media/biome-sky-first-pass.webp)) às revisões acima. As imagens do executável não foram retocadas além de conversão de formato e redução no painel comparativo.

## Limites e próxima passagem

Não se trata de aceite final da fidelidade: a Floresta ainda precisa de refinamento em massa de folhagem, textura, integração da ruína com a vegetação, variedade de detalhes; as Ruínas no Céu exigem leitura de volumes, silhuetas distantes e mais ornamento. Geleira, Templo Vulcânico e Santuário das Armadilhas já são acessíveis e têm climas próprios, mas suas geometrias e perigos específicos continuam no estágio de base. O treino não é ainda equivalência completa das regras do servidor, nem multiplayer final. A próxima passagem deve produzir essas três arquiteturas e superfícies específicas, conectar lava e armadilhas canônicas e elevar a assinatura visual das magias e rituais. Não publicar uma afirmação de fidelidade 100% sem comparação visual, performance em GPU e playtest.

### Insumos já baixados para a próxima passagem
O cache verificado contém 12 fontes CC0 adicionais (quatro modelos geológicos, oito conjuntos PBR de neve, rocha vulcânica, cantaria e ardósia). Ainda **não** foram convertidos/importados: não fazem parte das 348 entradas game-ready. [Proveniência e hashes](extreme-biomes-source-lock.json); refazer o cache com `python tools/unity_pipeline/fetch_extreme_biomes.py`.

Contratos a preservar nas próximas arenas: Geleira tem dez superfícies (incluindo passarelas retangulares rotacionadas), fricção própria e fendas; Vulcão tem nove piscinas de lava com 12 DPS e 1,5 s de queimadura, conforme servidor canônico; Santuário tem oito obeliscos com feitiços, intervalo, alcance e aviso de armamento. Implementar esses comportamentos em Unity e alinhar seus telegráficos, geometria e colisão. As imagens de base das três mostram claramente os elementos ainda ausentes.
