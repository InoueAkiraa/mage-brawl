# Brawl Arcano — Art Bible v1: Cidadela Arcana

## Identidade
Um duelo em primeira pessoa entre familiares arcanos num mundo de santuários flutuantes, civilizações antigas e fenômenos elementais. O tom é sério, misterioso e artesanal; humor pode vir das silhuetas e da ação, nunca de uma estética escolar infantil. Referência de gênero: fantasia estilizada com leitura de gameplay e expressividade; nenhum personagem, mapa, interface ou asset de um jogo de referência é reproduzido.

**Três pilares:** arquitetura arcana monumental, materiais esculpidos coerentes, magia com contraste e leitura imediata. A narrativa ambiental deve ser expressa por símbolos originais, estruturas desgastadas, diferentes camadas de construção e artefatos; não por excesso de detalhe.

**Referência de conceito aprovada:** [Cidadela Arcana](reference/citadel-concept.png). Imagem de direção artística, não render do jogo nem textura usada em runtime. A implementação deve respeitar os limites da arena real.

## Linguagem de formas e proporção
- Geometria primária robusta: octógonos, círculos celestes, pedras largas, bases e capitéis com diferentes massas, silhuetas legíveis contra o céu. Ornamentos em segundo plano: espirais de bronze, rosetas astrais, placas em relevo e incrustações de cristal.
- Escala em metros, Godot Y+ para cima, Blender Z+ para cima. Pivô dos objetos está no centro da base; estruturas de jogo são ajustadas dentro do envelope da colisão original. Nenhuma soleira visual deve sugerir passagem se a colisão for sólida. Portas ornamentais são lacradas.
- Personagens jogáveis: **familiares arcanos**, pequenas criaturas minerais de silhueta expressiva e não humana, olhos âmbar, orelhas em forma de aleta, três dedos largos e polegar, túnica de tecido pesado, capuz assimétrico e manto rúnico. A cápsula permanece de 0,45 m de raio/1,8 m de altura; câmera a 1,62 m. Variações de equipe por contraste da roupa, sem confundir com a cor do feitiço. O cajado em primeira pessoa mantém o quadrante inferior direito. Os magos veteranos continuam como estátuas históricas e fallback visual.
- Criaturas futuras, quando houver mecânica aprovada, devem ter uma silhueta única e materiais do mesmo universo. Não acrescentar criaturas ou sistemas de interação sem pedido. A Cidadela viva recebeu novos obstáculos/arquitetura destrutíveis por pedido explícito do usuário, sincronizados em sua definição de arena.

## Paleta de materiais (sRGB, valores-base)
| Material | Cor base | Leitura |
|---|---|---|
| Pedra de cantaria | `#918479` | bege mineral quente desgastado |
| Ardósia | `#596573` | cinza azulado frio, base e contraforte |
| Incrustação de bronze | `#AC7940` | metálico envelhecido, detalhes discretos |
| Pátina | `#577E73` | cobre oxidado, quantidade moderada |
| Madeira | `#78513B` | marrom entalhado, fibras longas |
| Tecido | `#665162` | ameixa neutra, suporte às cores de equipe |
| Musgo | `#626747` | verde mineral, apenas áreas protegidas |
| Cristal arcano | `#55C9C2` | emissão seletiva, núcleo facetado |
| Âmbar | `#FFBD6C` | iluminação localizada e metal quente |

Use cantaria e ardósia em áreas grandes; metais e emissão em pequenas superfícies. Detalhe com variação de tom, chanfros, textura de granulação e veios suaves. Evitar preto absoluto, branco estourado, néon em toda a cena e texturas foto-realistas incompatíveis com o modelo.

## Atmosfera por arena
A identidade de materiais e formas é compartilhada; **o mood não é global**. Cada mapa define sua própria luz, céu, neblina, ambiente sonoro e cor secundária. O sistema atual carrega `theme` por arena. `CitadelArt.apply_environment()` é o perfil visual da Ilha, não uma mudança de defaults para os outros mapas. O catálogo de estruturas tem modelos próprios para gelo, basalto, floresta e obeliscos.
- Ilha Flutuante: hora dourada avançando para crepúsculo, pedra quente, sombras azuladas, céu amplo, luz recortando silhuetas. Marcadores e borda da arena sempre legíveis.
- Geleira, Vulcão, Céu, Floresta e Santuário: modelos específicos já refinados, preservando perfis e leitura de perigo. Uma futura revisão completa dos respectivos pisos, atmosferas e decoração deve manter seus moods próprios.
- Variações de dia/noite da mesma arena ficam para uma etapa posterior: trocar perfil sem mudar geometria, spawns ou física. Não implementar aleatoriedade de mood nesta versão.

## Composição e leitura de combate
A torre central é o marco de orientação. Estruturas existentes delimitam corredores, não devem ganhar volumes extras. O piso modular repete a textura contínua; anéis e selos gravados nas aproximações interna e externa são decoração, nunca novos gatilhos. Musgo e pequenos fragmentos instanciados nas bases/rima; ilhas e arcos distantes ficam fora da área jogável. Uma composição deve sobreviver a capturas de 1,62 m e vistas de longe.

## Texturas/material
Tileability via ruído periódico e pinturas originais com correção de borda. Base color em sRGB; normal tangent-space +Y e roughness em dados lineares. Mapas 512² para superfícies comuns de props, 1024² para chão, panorama 2048×1024. Triplanar só se a UV não puder ser gerada. Evitar 4K e duplicar texturas por modelo; GLB usa nomes de materiais, e `CitadelArt` compartilha recursos de textura em runtime. Preservar arquivos fonte e permitir geração determinística.

## Iluminação e VFX
Renderer padrão Mobile com MSAA 2× e SMAA opcional (ligado por padrão). O acabamento permanente (não configurável) de pigmento/grão fixo e dither tonal suave é aplicado apenas ao cenário, por uma única camada antes do HUD/menu; não borra o texto nem uniformiza os moods dos mapas. Um sol direcional com sombras, preenchimento frio, luzes locais sem sombra limitadas aos objetos importantes. Glow de baixa intensidade, emissão distinguível, contraste da magia preservado. Não depender de GI ou fog volumétrico exclusivos de Forward+. Preparo–lançamento–impacto–dissipação para futuras magias; usar eventos reais e não mudar hitboxes/timings. Evitar efeitos que cubram a mira.

## UI e áudio
Menu como grimório físico aberto, com folhas escuras, ornamentos pintados de bronze, esfera/ampulheta e botão de ouro, diante da arena real; tipografia própria com Marcellus (nomes, títulos e algarismos de ritual) e Alegreya Sans (texto e controles), fontes OFL embutidas. O MenuKit original foi integrado com marca dourada/púrpura, atmosfera e efeitos animados, com modos de movimento reduzido e qualidade econômica. O grimório e HUD compartilham as 24 pinturas originais de feitiços: silhueta central legível, cor do elemento, fundos de santuários antigos e luz seletiva. O painel de inspeção apresenta a arte maior e os dados reais de cada variante. O HUD de combate evita caixas retangulares: vida e mana são relicários minerais com enchimento dinâmico, os oito feitiços são selos octogonais de bronze com pinturas, a recarga é radial e o nome/consumo só aparece para o selecionado. Relógio e placar flutuam com um ornamento celeste. A arte usa a mesma pátina e gemas da arena e da haste do familiar. Áudio da primeira entrega: vento em loop baixo, lançamento, impacto, pedra quebrada e cristal; áudio de impacto espacial e pool de 12 vozes. Ganho consistente, sem sons contínuos altos.

## Orçamento e critérios
- Kit inicial: torre até 20.000 tri (mais orrery separado), coluna repetida até 3.500, parede até 5.500, estátua até 10.500, cristal até 1.500, cajado até 5.000, familiar articulado completo até 8.500; total conservador de objetos da Ilha abaixo de 180.000 tri sem VFX/magos. Reuso, MultiMesh e material compartilhado para ornamentos repetidos. Ilhas distantes sombreadas sem projetar sombra.
- Manter colisões/HP/posição, estado de destruição, legibilidade e gameplay; teste headless das seis arenas e smoke de servidor. Medir antes/depois com mesma resolução/renderer. A nuvem usa software rendering; FPS desta máquina **não** equivale ao FPS de um PC com GPU. Perfil em hardware alvo antes de distribuição.
- Revisão visual: ground, edge e wide; comparar com baseline, observar repetição, exposição, materiais, escala e alinhamento visual/colisão. Asset sem origem ou divergente do limite não entra no catálogo.

## Cidadela viva — composição
A versão expandida organiza os 37 objetos jogáveis em observatório, anel de guardiões, arcadas, focos rituais e quatro recintos periféricos de santuário. Pátios, selos, passeios e arquitetura destruível tornam o lugar legível como uma construção antiga, preservando o ring-out e os moods dos demais mapas. Consulte [ARENA_LIVE.md](ARENA_LIVE.md).

## Rituais e identidade das magias
As três catástrofes de partida alteram temporariamente a atmosfera do mapa: tempestade meteórica, eclipse astral e inverno súbito. O perfil visual original é restaurado exatamente depois. Avisos geométricos sobre o chão indicam impactos reais na posição/radius sincronizados pelo servidor; clima, detritos e céu são apresentação, não hitboxes escondidas. Muralhas de gelo são exceção explícita: têm colisão e HP sincronizados. As 24 escolhas têm papel e contrajogo no grimório; nova geometria de projéteis, pulsos e som identifica as variantes sem poluir a mira. Consulte [COMBAT_DESIGN.md](COMBAT_DESIGN.md).


### Refinamento Unity da cidade suspensa

O observatório é o centro astronômico da Cidadela: bronze dourado de liga polida, pátina verde mineral, cristal turquesa facetado e pedra de cantaria aquecida. A radiância pertence à gema monumental e à sua estrutura de dano, não a uma emissão generalizada do cenário. A borda alterna arcos altos, galerias de lanceta, cortinas quebradas e fachadas; a cidade cenográfica externa alterna um distrito astronômico, uma ponte-aqueduto partida e um bastião. Geologia em camadas e falhas sustenta as ruínas e evita repetir a mesma forma cônica. As ilhas permanecem fora do alcance jogável; as galerias da borda acompanham os setores físicos. Detalhes de produção e revisão nativa em [CIDADELA — coroa e distritos](unity/CITADEL_DISTRICTS.md).

### Ruínas Celestes e origem da luz
As Ruínas Celestes constituem uma metrópole calcária de jardins suspensos, claustros, aquedutos interrompidos e instrumentos de vento. A arquitetura em três distâncias não cria travessia falsa; as escarpas e heras próximas seguem o setor físico. As seis arenas têm fonte de luz principal identificada: abertura dourada, sol entre nuvens/copa, pluma de caldeira ou lua real; o preenchimento frio difuso nunca cria uma segunda direção de sombra. Ver [produção do Céu](unity/SKY_DISTRICTS.md) e [auditoria celeste](unity/CELESTIAL_LIGHTING.md).

### Fenômenos vivos do Céu
Maré volumétrica distante, leviatãs de vapor esculpidos e correntes ascendentes de seda no horizonte são três assinaturas diferentes, não uma sobreposição de magia. Todos partem das condições do Céu e mantêm a leitura dos caminhos físicos. O aviso é inscrito no HUD; o mapa e a iluminação retornam ao estado-base depois. Ver [produção dos eventos celestes](unity/LIVE_SKY_EVENTS.md).

Na Cidadela, o Arquivo Celeste revela uma carta de estrelas que nasce do observatório e preserva a fonte do panorama; bronze fosco, ouro antigo e ciano balizam as órbitas. As dez ilhas periféricas desfilam sem sugerir que plataformas jogáveis se movam. A Feira dos Relicários Impossíveis contrasta o material antigo sério com utensílios absurdos (bule, sino, lamparina e ampulheta), mantendo cristal elemental, mão e silhueta do mago; a inspeção é uma pose original, não uma interface ou animação de outro jogo. [Capturas e regras](unity/LIVE_CITADEL_EVENTS.md).

A mutação dos eventos pode romper deliberadamente a linguagem de materiais sem descaracterizar o resto do universo. A segunda família da Feira alterna metal escovado, vidro óptico, LCD e polímero industrial em artefatos fictícios e absurdos, com empunhadura, cristal e gesto original de inspeção preservados. O pigmento do jogo permanece; o contraste é estabelecido pela geometria, materiais e iluminação, nunca por copiar outro jogo. A Floresta torna a comédia orgânica (chapéus botânicos e adereços reais presos aos familiares); Geleira, Vulcão e Santuário têm escalas monumentais ligadas à própria paisagem. O céu de uma ult deve anunciar seu elemento antes de qualquer dano, ter clímax próprio e devolver a atmosfera, sem fornecer uma direção de sombra contraditória. [Fenômenos](unity/WORLD_PHENOMENA.md) · [Ults](unity/ULTIMATES_V2.md) · [Feira](unity/FESTIVAL_V2.md).

### Anomalias de Caos

A quebra de linguagem é intencional, opcional e temporária dentro do duelo. Não se trata de redesenhar permanentemente os familiares ou copiar outro título: o instrumento de energia impossível e a lâmina prismática têm desenho próprio, acabamento industrial mais contrastante, encaixe na mão, inspeções distintas, VFX e comportamento virtual legível. Os outros acontecimentos globais precisam de assinaturas próprias além de uma troca de cajado, preservando as condições físicas e a identidade de cada mapa.

O aparato contemporâneo mantém desenho óptico autoral, matéria grafite e metal, e uma lâmina de luz curta; o contraste não depende de copiar um modelo de arma real. A origem visual é parte da qualidade da animação: um marcador da malha, um pulso luminoso ligado ao contato confirmado e uma única trajetória visível na primeira pessoa. O Grimório Embaralhado utiliza tinta/sigilos soltos; Troca de Destinos utiliza pares de marcas geometricamente diferentes e portais apenas para os deslocamentos seguros confirmados.

## Unity — Grimório físico e instrumentos arcanos

Encadernação 3D original, couro quente, ferragens de bronze, papel fiado creme, margens de tinta sépia, folha com curvatura real. Selos octogonais, dials e avisos usam o mesmo desenho de bronze/tinta/pigmento, procurando manter leitura em fundos claros e escuros. [Checkpoint visual](unity/GRIMOIRE_HUD.md).
