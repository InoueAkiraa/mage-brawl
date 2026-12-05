# Critérios de fidelidade visual — Brawl Arcano

**Objetivo do usuário:** os modelos, ambientes, texturas, iluminação e efeitos em 3D devem seguir as pranchas como alvo máximo de qualidade, usando recursos existentes de artistas e adaptações autorais onde isso for mais eficiente. A referência é o resultado visual de ambiente, não um modelo proprietário a copiar. A meta de 100% é cobrir todos os requisitos visuais verificáveis da prancha; a pintura e a cena 3D têm câmeras/iluminação diferentes, portanto não usar uma porcentagem de similaridade de pixels como prova.

## Gate de qualidade por mapa

1. **Silhueta**: o ponto focal, arquitetura, escala e linguagem de formas correspondem à prancha; vãos, portais e pilares são geometria real, não textura falsa.
2. **Composição**: cena de altura do jogador e vista ampla mostram variedade arquitetônica, vegetação/geologia contextual, transições de terreno, distância e profundidade. Não basta uma plataforma plana com props repetidos.
3. **Material**: PBR e detalhe de pedra/metal/tecido/gelo/lava/terra coerentes com a paleta; UV, chanfros e texturas reais legíveis, sem grade artificial.
4. **Luz**: céu, neblina, atmosfera, iluminação e emissões próprios do mapa, sem mascarar colisões, bordas ou trajetória das magias. Os mapas ensolarados e sombrios permanecem distintos.
5. **Efeitos visíveis**: sinais ambientais, emissão e clima servem à composição; feitiços têm antecipação, lançamento, impacto e assinatura reconhecível, com contraste e sem efeitos que escondam a mira.
6. **Física e interação**: aparência e colisão coincidem; elementos pertencem a estruturas/setores e reagem à destruição conforme a autoridade. Preservar contratos canônicos e identificar variações locais.
7. **Produção**: origem/licença e hashes; modelos de fato importados, validados/reimportados, limites de triângulos/mapas; teste Unity real, capturas reais e revisão de diferença. Perfil em GPU-alvo é um gate obrigatório.
8. **Aceite**: comparar as capturas com a prancha (altura do jogador, detalhe e vista geral); corrigir diferenças relevantes. Não declarar fidelidade completa só por adicionar assets, compilar ou gerar uma bela imagem.

## Mapa de arte (prancha dos seis ambientes)

| Arena | Elementos da referência indispensáveis | Estado |
|---|---|---|
| Cidadela | Observatório astronômico com fachada monumental dourada, coroa com cristal turquesa, estátuas e arcadas; piso de pedra roxa/âmbar, juntas naturais, inlay astral, degradação real, escarpas e raízes, pôr do sol. | Quarta passagem: composição central alargada com contrafortes físicos, dois guardiões esculpidos, cristal e cajado próprios, PBR e juntas melhorados, estratos e fundo monumental. Continuar vegetação/detalhe e aceite em jogo humano. |
| Geleira Partida | Montanhas nevadas, gelo estratificado, fendas reais entre plataformas, arcos partidos com cristal azul, neve sobre pedra e luz fria solar. | Terceira passagem: relevo SRTM real, neve/rocha/gelo CC0 com pesos de deposição, altar de três cursos físicos, fendas preservadas e seracs de cenário. Refinar arquitetura e aceite. |
| Templo Vulcânico | Rocha basáltica irregular, falhas incandescentes e lava, templo/portal monumental em bronze escuro, tochas/brasas, montanhas e cinzas. | Segunda passagem: templo elevado, colunatas físicas, cantaria cinza-violeta, estandartes, estratos conectados, fluxo e crosta de magma, crateras e erupção. Refinar céu, iluminação de emissão e detalhes/aceite. |
| Ruínas no Céu | Plataformas antigas separadas, rampas/escadas onde a física permite, pontes móveis, pilares e arcos em terraço solar, gramíneas, nuvens embaixo. | Segunda passagem: estratos de calcário, portais ornamentados, degraus físicos no núcleo, ilhas de ruínas distantes, cascatas e massas de nuvem em camadas. Refinar volume e iluminação atmosférica em GPU. |
| Floresta Arcana | Uma grande árvore/raízes estruturantes e vegetação em níveis, ruínas de musgo, copa, luz filtrada, pedra e solo natural, partículas/fireflies e cristais. | Segunda passagem: dois carvalhos esculpidos, ruína aberta monumental, solos/selos/musgo e luz filtrada, árvores CC0 reduzidas e groves agrupados. Refinar detalhe e copa em playtest. |
| Santuário das Armadilhas | Claustro sombrio, obeliscos/portal roxo, piso de cantaria com desenho de armadilhas legível, lâmpadas/névoa/torres, contraste âmbar-violeta. | Segunda passagem: claustro em camadas e fachada monumental, selo circular, degraus e braseiros físicos, oito obeliscos próprios, carga/raio/target e atmosfera lunar refinada. Refinar visual em combate humano. |

Prancha: [seis mapas](../reference/six-arena-mood-sheet.png), [construção](../reference/citadel-construction-sheet.png), [chão](../reference/citadel-ground-production-sheet.png).

## Fluxo

Usar as bibliotecas CC0 já baixadas, buscar recursos adicionais somente quando faltarem formas ou materiais, adaptar no Blender, gerar ou esculpir os elementos exclusivos necessários. Os seis mapas já estão acessíveis no treino; fazer cada um capturável com revisão repetível, com a mesma autoridade e testes. Priorizar a conclusão do visual de todos os mapas antes de dispersar para adições de quantidade; depois aprofundar as diferenças de arte remanescentes.


## Atualização — volume, assinatura e clima da magia

A [passagem visual dos feitiços](SPELL_VFX.md) aplica malhas tridimensionais, shaders especializados, partículas, luz, movimento, formas de impacto e status do CombatState em todas as oito famílias e 24 variantes. Os três rituais mudam o céu/clima no player, com cobertura de gelo temporária e levitação cosmética, respeitando avisos e efeitos da autoridade. A parede de gelo é um FBX autoral com 2.188 triângulos reimportado e validado no Blender.

[Galeria dos 24 feitiços](media/spellbook-vfx.webp) · [Galeria dos rituais](media/ritual-vfx.webp). A aprovação final do visual dos mapas, calibração de VFX em jogo humano, GPU-alvo, áudio e multiplayer permanece aberta.

## Próxima revisão: lacunas visíveis, não quantidade de assets

A releitura da comparação das seis arenas deixou claras as diferenças que um simples aumento do catálogo não resolverá. Antes de considerar qualquer mapa terminado, trabalhar nestes pontos, mantendo todas as novas peças jogáveis ligadas ao setor/estrutura que possui seu dano:

- **Cidadela:** a referência é um observatório largo com fachada, alas, estátuas e grandes anéis astronômicos; no jogo o ponto focal ainda lê como uma torre isolada. Produzir uma composição larga com alas, pedestal e arcos laterais com silhueta de templo. Mapear o volume jogável para colisão real e os fundos monumentais fora do limite de jogo para arquitetura não jogável explicitamente distante. Repetir a captura no chão: fachada, coroa e estátuas precisam ser legíveis juntos. Atenuar a grade de juntas escuras repetidas e distribuir destroços/musgo em clusters.
- **Geleira:** formas de montanha ainda muito facetadas; criar estratos de neve e gelo, falésias reconhecíveis e uma camada de montanha distante mais natural. Manter as dez passagens originais e fendas físicas. Medir contraste de cristais/túnel e profundidade na câmera de jogador.
- **Vulcão:** a lava ainda mostra células muito uniformes, o templo se perde em marrom e o fundo carece de relevo. Usar fluxo, bordas de magma e fumaça em geologia irregular; criar fachada monumental, luz localizada e bandeiras. Os hazards continuam usando os recortes e DPS canônicos. Comparar fissuras incandescentes e limites visíveis em jogo, não apenas o brilho.
- **Ruínas no Céu:** há arcos e plataformas reais, mas falta um mar de nuvens abaixo com várias profundidades, terraços e ruínas monumentais distantes; criar composição de ilhas em camadas sem falsa superfície de colisão. Decorar as pontes e setores que se movem com eles, testar depois da ruptura.
- **Floresta:** o plano ainda parece pavimento rodeado de árvore baixa e fog verde. Priorizar raízes, escala de copa, musgo/terra entre pedras, variação vertical de ruínas e raios de luz dourada/filtrada. Comprar ou copiar arte não é necessário; o catálogo CC0 já permite combinações e autoria no Blender.
- **Santuário:** mono-violeta e silhueta de fachada rasa. Precisam aparecer grandes molduras de cantaria, chama âmbar, gradação de penumbra e piso com canaletas/símbolos que orientem as armadilhas. Não adicionar espinhos que pareçam perigosos mas não funcionem; se forem introduzidos futuramente devem ter aviso, dano e integração canônica explícitos.

**Ordem de fechamento:** silhueta e escala do ponto focal → materiais do solo/escala de juntas → profundidade atmosférica → enquadramento de combate com magias → capturas e teste de dano. A mesma comparação deve documentar cada correção e qualquer compromisso de jogabilidade. A imagem conceitual é pintura; a arte final precisa traduzir suas formas, materiais, composição e clima em geometria/materiais de verdade.


## Atualização — quarta passagem da Cidadela

A [produção monumental](CITADEL_MONUMENTS.md) corrige as principais lacunas da Cidadela identificadas na revisão: o marco deixa de ser uma torre isolada; quatro contrafortes novos têm collider e dano; dois guardiões autorais substituem os quatro modelos anteriores sem mudar suas posições/HP; o cajado de primeira pessoa tem cristal físico; a superfície recebe novos pigmentos e juntas; a escarpa e as ilhas distantes ganham geometria cerrada e arquitetura contextual. Os 37 objetos canônicos, os spawns, os dados Godot e o servidor foram preservados. Os 16 objetos adicionais formam a expansão local Unity (12 periféricos anteriores e quatro centrais novos).

[Concept, antes e depois da Cidadela](media/citadel-monument-comparison.webp) · [Revisão atual real das seis arenas com o novo cajado](media/six-arena-current-comparison.webp). Nenhum mapa foi considerado final: o próximo maior ganho está na geologia e neve da Geleira, no templo e magma do Vulcão, no contraste do Santuário, no volume da Floresta e na profundidade das Ruínas do Céu.


## Atualização — segunda passagem da Geleira

A [Geleira Partida](GLACIER_PRODUCTION.md) recebe maciços de múltiplos picos com geometria erodida em duas resoluções, neve geométrica nas lajes, escarpas fechadas, material de gelo em três regimes e um santuário circular com contrafortes físicos. As dez superfícies, as três pontes, as fendas, os 12 volumes e os seis spawns canônicos são preservados. Os três volumes da expansão local são explicitamente separados da fonte compartilhada.

[Comparação nativa da Geleira](media/glacier-production-comparison.webp) · [Fendas e destruição](media/glacier-production-physics.webp) · [Comparação das seis arenas](media/six-arena-current-comparison.webp). A prioridade seguinte é Templo Vulcânico: magma com fluxo e luminosidade geológica legível, arquitetura monumental, topografia de basalto e atmosfera com profundidade, preservando os perigos reais.


## Atualização — segunda passagem do Templo Vulcânico

O [Templo Vulcânico](VOLCANO_PRODUCTION.md) ganha oito FBX autorais, fachada monumental, colunatas com dois pilares físicos por arco, cantaria de basalto em quatro níveis conectados, banners e bronzes, maciços erodidos e caldeira de cratera real. As nove poças recebem fluxo em vez de células repetitivas, borda de magma visível e recorte poligonal das lajes; preservam os raios, DPS e condições canônicas. A expansão local passa de três para cinco volumes. [Comparação nativa](media/volcano-production-comparison.webp) · [Física e destruição](media/volcano-production-physics.webp) · [Seis arenas](media/six-arena-current-comparison.webp).

A próxima revisão se concentra na **Floresta Arcana**, onde a composição de árvore/raiz, copa, solo terroso, luz filtrada e ruína coberta de musgo precisa mudar de escala e qualidade. A inspeção também sinaliza um custo geométrico perto de 2 milhões de triângulos instanciados e mais de mil renderers no prefab, a reduzir por agrupamento por setor, LODs e densidade de desenho consciente.


## Atualização — segunda passagem da Floresta Arcana

A [produção da Floresta](FOREST_PRODUCTION.md) trabalha a silhueta da prancha: dois carvalhos ancestrais físicos, portada partida com relíquia suspensa e dois arcos laterais sustentados, musgo, terra com folhas, desnível real e efeito solar. Os derivados médios e baixos das árvores CC0 e dezoito groves de sete árvores agrupadas reduzem o custo da cena sem carregar novos serviços ou dependências. O núcleo canônico permanece intacto. [Comparação nativa](media/forest-production-comparison.webp) · [Modelos](media/forest-production-assets.webp) · [Seis arenas](media/six-arena-current-comparison.webp). A próxima prioridade é a profundidade, ruínas e mar de nuvens das Ruínas no Céu, mantendo as plataformas móveis reais.


## Atualização — segunda passagem das Ruínas no Céu

As [Ruínas no Céu](SKY_PRODUCTION.md) passam a ter cantaria de calcário, estratos conectados em coordenadas locais, portais ornamentados e três degraus físicos no núcleo reforçado; as quatro plataformas móveis, nove superfícies, 17 coberturas e vãos canônicos continuam. As cinco cachoeiras acompanham seus setores; as 14 ilhas cenográficas e 42 bancos de nuvem são volumes sem colisão. O importador distingue agora mapas de calcário de panoramas, evitando texturas esticadas. [Comparação](media/sky-production-comparison.webp) · [Modelos](media/sky-production-assets.webp) · [Física](media/sky-production-physics.webp) · [Seis arenas](media/six-arena-current-comparison.webp). A próxima prioridade é o **Santuário das Armadilhas**: fachada e escala monumental, penumbra âmbar-violeta, cantaria e canaletas que tornem os avisos dos oito obeliscos claros.


## Atualização — segunda passagem do Santuário das Armadilhas

O [Santuário](SANCTUARY_PRODUCTION.md) recebe fachada gótica monumental, claustros laterais e distantes, selo de bronze e cristal violeta, degraus recortados por setor, braseiros físicos e oito obeliscos com identidade elemental. A preparação canônica continua 0,9 s; o aviso visual usa o raio real de nova ou uma mira/retículo, arco de carga, partículas e luz. As canaletas de bronze são decoração ligada às lajes; os buracos são criados por destruição real. Não há espinhos cenográficos falsamente perigosos. [Comparação](media/sanctuary-production-comparison.webp) · [Sinais de carga](media/sanctuary-obelisk-warnings.webp) · [Impactos](media/sanctuary-obelisk-impacts.webp) · [Seis arenas](media/six-arena-current-comparison.webp).

**Próximo gate integrado:** agora todos os seis mapas têm uma segunda passagem ou superior. Reavaliar o conjunto pelo resultado no player, não por quantidade de assets. As maiores lacunas restantes incluem a organicidade e densidade das copas/solo, nuvens e vegetação de ruínas suspensas, material/escala das zonas próximas, silhueta e animação do familiar, leitura do HUD e game feel dos 24 feitiços e rituais durante combate real. Não declarar 100% de fidelidade sem validar essas diferenças e a GPU-alvo.

## Atualização — iluminação integrada das seis arenas

A [passagem de iluminação integrada](INTEGRATED_LIGHTING.md) documenta três níveis de ambiente por mapa, reflexos derivados dos próprios panoramas, sombras suaves reais, SSAO e perspectiva aérea em altura, com a composição de céu por raio de câmera. Os seis perfis preservam o contraste entre sol dourado, gelo, cinza/magma, dia ensolarado, dossel e lua. Comparamos as imagens no mesmo ponto de partida: [antes/depois e concepts](media/lighting-comparison.webp). Nenhum dado canônico foi modificado; declaram-se os custos adicionais de renderização por software, não FPS-alvo. O gate de fidelidade permanece aberto: a Floresta precisa parecer um caminho entre solo, raízes e copas, não um pátio pavimentado, e a nuvem das Ruínas no Céu deve ter volumes/estratos menos geométricos. Depois, refinar superfícies, detalhes arquitetônicos, personagem e VFX de perto e com partida em andamento.

## Atualização — terceira produção da Floresta Arcana

O [caminho orgânico](FOREST_ORGANIC.md) reduz a praça de pedra, preserva o círculo ritual, incorpora terra/pedrisco/musgo/folhas com material PBR mesclado, raízes com MeshCollider e fratura física, três degraus reais, dois pedestais de cristal, dossel mais baixo, lianas e casca de madeira com UV da própria curva. Quatro fontes CC0 novas e os seus hashes foram auditados, sem copiar assets de outro jogo. [Concept, antes e depois](media/forest-organic-comparison.webp) · [Raiz intacta/fraturada](media/forest-organic-physics.webp). O cenário está mais orgânico, mas continua aquém da pintura em massa/escala de arquitetura e densidade vegetal. O próximo maior contraste visual a resolver está no **mar de nuvens das Ruínas no Céu**: substituir volumes de aparência sólida por bancos naturais com iluminação e estratificação, sem alterar vãos/plataformas, e melhorar o detalhe de vegetação e ruínas suspensas. Depois retomar os gates de avatar, game feel e multiplayer.

## Atualização — terceira passagem das Ruínas no Céu

O [mar de nuvens volumétrico](SKY_VOLUMETRIC.md) substitui as 42 massas sólidas por densidade original 64³, perspectiva de câmera respeitando profundidade, vento e sombra na direção do sol. Quatro guinchos ligados às trajetórias reais, degraus recortados por setor, arenito e musgo CC0, ilhas em camadas e hera conectada à borda expandem a composição. [Concept, antes e depois](media/sky-volumetric-comparison.webp) · [A/B da atmosfera](media/sky-volumetric-cloud-ab.webp) · [Física dos mecanismos](media/sky-volumetric-physics.webp). Não encerrar o gate visual do mapa: a figura final ainda exige refinamento na escala das ruínas e na riqueza das nuvens e vegetação, além de custo em GPU-alvo.

A próxima revisão integrada prioriza **o familiar em câmera de jogo**, silhueta original, acabamento de roupa e materiais, expressões e animação das magias, resposta física a dano e ragdoll, movimento da câmera e leitura do HUD. Avaliar o resultado em combate, não só numa pose estática de Blender. Continuar os ajustes de superfície e arquitetura segundo os frames reais das arenas. Multiplayer conectado, áudio audível e hardware-alvo permanecem pendências independentes.

## Atualização — familiar escolhido e adaptado

A [produção do familiar](FAMILIAR_PRODUCTION.md) incorpora a escolha do usuário de partir do Wizard Creation CC0, com cabeça não humana, olhos expressivos, tecido de lã, couro e minerais. A direção física dos olhos e o rig ficam alinhados ao jogador. O cajado possui a gema e as duas órbitas articuladas em primeira e terceira pessoa; as poses usam movimento real, e o ragdoll conecta quadris ao corpo. O Goblin CC0 foi arquivado para inimigos futuros, não para o avatar. A qualidade da apresentação ainda deve ser revista em combate prolongado e no hardware-alvo; o restante dos gates de ambiente, efeitos, áudio e multiplayer segue aberto.

## Próximo foco solicitado — experiência em primeira pessoa e combate

Após a passagem alpina, priorizar a lapidação do que permanece constantemente visível ao jogador, antes de expandir novamente a quantidade de cenários:

1. **Cajado e mão:** revisar forma, acabamento PBR, cristal elemental, ferragens, silhueta e escala. A mão deve realmente fechar em torno do cabo, com punho/manga e anatomia coerentes com o familiar não humano aprovado. Preservar o Wizard adaptado; o goblin continua reservado a inimigos. Inspecionar o FBX isolado e a pegada no player em diversos elementos e poses.
2. **Game Feel:** entrada de mouse responsiva, suavização curta e independente de FPS, sem atraso excessivo ou desencontro com a mira; arma com inércia controlada, locomoção, salto, pouso, dash, preparação, conjuração e recuperação. Validar frames de movimento e testar limites de ângulo, oscilação, latência e reset.
3. **Magias e reatividade:** revisar todos os 24 feitiços e três rituais no player; distinguir antecipação, projeção, contato, aftermath e som. Dar leitura à força, velocidade, resistência e contraponto de cada elemento; manter dano, status, contrajogo e destruição progressiva reais. Priorizar impactos contra solo, estruturas, escudos e atores, não só efeito isolado no ar.
4. **HUD:** reduzir aparência de barras e cartões genéricos. Integrar informação, tipografia, seleção, vitalidade, mana, cooldown e ritual a uma linguagem gráfica original de instrumento arcano, com hierarquia, contraste e legibilidade. Validar na câmera de combate e em múltiplas resoluções, não apenas em mockups.

Esses são critérios de execução e avaliação subsequentes, não declaração de que a revisão já foi concluída.

## Atualização — Relicário do Guardião

A [primeira pessoa refinada](FIRST_PERSON_PRODUCTION.md) substitui o cajado por uma peça de madeira e bronze baseada na concept aprovada, com mão de três dedos articulada, cristal elemental ótico, pingente, seis gestos de conjuração, resposta de mouse curta e limitada, e instrumentos vetoriais de vida/mana/feitiços. A composição URP preserva o pigmento permanente em cenário e cajado; a camada de mão nunca é cortada pelas paredes. A concentração local tem oito padrões, e os projéteis próprios não encobrem inteiramente a visão no instante de lançamento. O Wizard e os goblins reservados foram preservados.

O próximo gate solicitado é **refinamento crítico dos efeitos de todos os feitiços no mundo**: materiais/forma e trajetória de fogo, água, eletricidade, pedra, gelo, gravidade, vento e luz, antecipação, impacto e dissipação, marcas elementais que pertencem ao solo e à estrutura atingida, partículas e áudio sincronizados, escalas distintas e impacto sem bloquear a leitura do combate. Rever efeitos dos rituais no céu e no terreno. Validar os 24 impactos individuais e as três catástrofes no executável; não mudar contrajogo, dano ou hitbox apenas por estética. A fidelidade de ambientes e assets à pintura e o perfil de GPU continuam abertos.

## Atualização — produção elemental em contato com o mundo

A [produção de trajetórias e superfícies](ELEMENTAL_SURFACES.md) liga oito resíduos ao mesh vivo de cada setor ou estrutura e ao contato físico, sem planar discos sobre vazios. Mudanças de estágio/restauração descartam o resíduo, plataformas móveis o carregam. As chamas agora têm cauda irregular advectada e billows, o meteoro tem núcleo de rocha, a água tem lâminas e gotas próprias, a muralha é formada por três fileiras de cristais facetados, tremores têm lascas ancoradas em altura real. Vapor, condução e congelamento representam as reações efetivas; a reação térmica entre resíduos é só visual. A meta de fidelidade permanece aberta. Na revisão deste player, as gemas decorativas ciano do mundo ainda ficam planas e muito saturadas, e a zona de tempestade precisa de uma coroa de nuvem mais orgânica; a água deve manter transparência com ainda mais força visual. Priorizar esses pontos, bem como foley/áudio original sobre gravações CC0, a escala de estruturas frente às pranchas, qualidade em GPU-alvo e apresentação multiplayer.

## Atualização — relevo mineral e arquitetura da Cidadela

A [passagem de cantaria](CITADEL_RELIEF.md) conectou materiais PBR CC0, chanfros reais, argamassa e as plantas aos setores destrutíveis, acrescentou uma coluna de fiadas e estágios, e deu profundidade ótica aos minerais. Todos os mapas foram recapturados e os três feitiços selecionados passaram pela revisão física. Não encerrar o gate de fidelidade: a escala das lajes e das estruturas e a densidade de composição ainda diferem das referências. Priorizar subdivisão visual de lajes interiores sem alterar colliders, camada de crosta basáltica e lava luminosa em canais no Vulcão, relevo geológico assimétrico na Geleira e Vulcão, vegetação/arquitetura integradas no Céu, Floresta e Santuário. Revisitar o volume superior da tempestade em câmera própria, acrescentar foley e áudio sobre gravações licenciadas, e medir em GPU real. Os critérios anteriores continuam válidos.

## Atualização — matéria incandescente do Vulcão

A [passagem de crosta e relevo](VOLCANIC_CRUST.md) substituiu a bacia plana brilhante por rocha aquecida com relevo PBR e canais geológicos, transformou a luz do mapa, ampliou o selo do relicário, e adaptou recortes de fotogrametria CC0 com normais e propriedade física verificadas. A comparação com a referência mantém uma diferença clara de composição: a arena de treino tem piscinas circulares, enquanto a imagem privilegia fendas entre plataformas e um templo com escadaria. Não mudar silenciosamente as áreas de perigo ou a física para imitar o concept. Os maciços distantes ainda precisam de relevo mais variado e densidade de detalhes. Prosseguir pela subdivisão de lajes e naturalidade dos pisos seguros, os outros biomas, a silhueta de nuvens de magia, e trilha/foley licenciados. Desempenho em GPU real e revisão de multiplayer continuam gates abertos.

A recaptura integral também revelou uma chama/transparência muito próxima da câmera de referência do Santuário, ocupando parte do enquadramento. Tratar isso na próxima revisão de efeitos/câmera (fade por distância/limite de escala e localização física), em vez de escolher um frame que simplesmente esconda o defeito. Os outros cinco frames mostram as suas direções de luz distintas preservadas.

## Atualização — legibilidade e escala

A [revisão do Santuário e da Cidadela](SANCTUARY_DEPTH.md) reproduziu e corrigiu a chama gigante de um impacto neutro real, reduziu a escala das lajes interiores, introduziu cursos de ardósia e material de lichen, refinou o relicário e sustentou as ruínas periféricas em massas de pedra. Todos os fingerprints físicos são idênticos; ainda há diferenças de densidade arquitetônica, profundidade do cenário, naturalidade das formas e efeitos frente às pranchas.

**Próximo gate solicitado pelo usuário: otimização de tamanho e desempenho**, com perfis selecionáveis Batata, Médio e Alto, persistência, testes, métricas comparáveis de tamanho/memória/frame time/batches e capturas reais por perfil. Alto preserva a direção e acabamento de pigmento atual; os outros perfis não devem alterar colisões, regras ou legibilidade dos perigos. Priorizar compressão, culling, LODs, compartilhamento/deduplicação de meshes e texturas, sombras/luzes, partículas, custo de nuvens, carregamento e automação incremental de build/testes/previews. Não declarar FPS de GPU usando llvmpipe; perfilar hardware real quando disponível. A meta artística continua aberta.

### Preservação da arte durante otimização

O [checkpoint de desempenho](PERFORMANCE.md) mantém pigmento, volumetria, relevo e materiais em todos os perfis; Alto é o perfil de referência artística. Foram comparadas capturas nativas da Cidadela, Floresta, Ruínas Celestes e Santuário antes/depois, sem mudança das seis assinaturas físicas. Não confundir redução de tamanho/qualidade selecionável com conclusão da fidelidade: próximas melhorias visuais continuam sujeitas aos gates de composição, silhueta, material, luz e resposta das magias.

A terceira passagem de performance reduziu chamadas de desenho de Alto na Cidadela em cerca de 30%, preservando as faces visíveis e todas as assinaturas físicas, com comparação nativa de alto, médio e batata. A carga real confirmou os mesmos casts e impactos nos caminhos linear/indexado. A direção artística e os próximos ajustes de nível de produção permanecem independentes: utilizar a margem de desempenho para dar mais profundidade e contexto construtivo aos ambientes e sustentar efeitos de magia legíveis, não inflar cenários com geometria aleatória.

### Cidadela — coroa e distritos suspensos

A [revisão de produção](CITADEL_DISTRICTS.md) retornou ao Blender depois de uma primeira tentativa de reposicionamento e materiais. O cristal facetado, aros chanfrados, suportes em crescente e estrela zenital são geometria real, ligados ao estágio físico do observatório; as fachadas exteriores variam forma, as ilhas distintas têm estratos e ruínas, não a mesma base cônica repetida. As capturas de Alto mantiveram o orçamento de chamadas de desenho do checkpoint de performance. A comparação com a concept continua sendo um gate de produção, não um indicador de fidelidade pixel-a-pixel: proporções e perspectiva da torre devem respeitar o envelope cilíndrico real, e a composição ainda pode ser refinada.

As [seis novas capturas](media/six-arena-current-comparison.webp) orientam a próxima passagem: nas Ruínas Celestes, a arquitetura em camadas, as ligações visuais entre distritos e a geologia com vegetação devem enriquecer a profundidade sem criar caminhos falsamente jogáveis; no Santuário, o claustro ainda precisa de contexto vertical; na Geleira, picos e estratos devem ganhar leitura de rocha e neve. Manter as identidades climáticas separadas, a resposta da destruição, os três presets e o orçamento medido, inclusive quando a produção artística for incremental.

### Ruínas Celestes — metrópole e fonte solar

A [revisão de escarpas e distritos](SKY_DISTRICTS.md) substitui as três silhuetas cônicas por geologia em camadas e arquiteturas diferentes, com drenos reais, heras e seis grupos de profundidade. A travessia real continua descontínua. A [auditoria celeste](CELESTIAL_LIGHTING.md) determina a direção da sombra a partir das aberturas do céu, cratera e lua; a luz de preenchimento não cria segunda sombra.

**Novo gate solicitado:** eventos ao vivo (3 por arena) e escala/identidade das ults, com autoridade, avisos, dinâmica física e visual, arbitragens e restauração testadas. [Diagnóstico e 18 propostas distintas](LIVE_EVENTS_DESIGN.md). Próximo passo: diretor determinístico e primeira vertical de três eventos nas Ruínas Celestes, antes de expandir. O Santuário e a Geleira permanecem gates de fidelidade contextual, e a GPU física continua necessária.

### Eventos ao vivo — vertical das Ruínas Celestes

[Produção e validação dos três eventos](LIVE_SKY_EVENTS.md): a máquina de fases, catálogo por arena, arbitragem com ults e a propriedade de atmosfera estão implementados. Maré volumétrica, criaturas do céu e vento com gravidade real são assinaturas distintas. O próximo gate é expandir os outros quinze eventos (Cidadela primeiro, incluindo comédia de artefatos) e refinar as ults no mesmo sistema de antecipação e restauração. Não encerrar a meta artística ou a aferição em GPU real.

### Eventos ao vivo — vertical da Cidadela

[Três eventos e quatro instrumentos impossíveis](LIVE_CITADEL_EVENTS.md) acrescentam um segundo mapa com agenda própria, luz e céu temporários, animação das ilhas verdadeiramente móveis e inspeção original com grip preservado. Total 6/18; próximos doze eventos das quatro arenas restantes, refinamento das ults, fidelidade do Santuário/Geleira e validação em GPU física continuam abertos.

### Eventos ao vivo — seis arenas, ults e artefatos

Os [doze fenômenos restantes](WORLD_PHENOMENA.md) completam o catálogo de 18. A [segunda família da Feira](FESTIVAL_V2.md) experimenta contraste de linguagem visual com objetos fictícios industriais, materiais PBR e inspeção original, preservando a pigmentação permanente e a conjuração. As [três ults ampliadas](ULTIMATES_V2.md) têm aproximação, transformação de céu, impacto real e retorno sem apagar destruição de gameplay. [Índice das capturas e métricas nativas](PHENOMENA_VALIDATION.md). Permanecem a revisão de contexto vertical do Santuário e de relevo alpino da Geleira, o teste em GPU física e a integração online Unity, além da possibilidade de refinamento artístico futuro. Não declarar identidade pixel-a-pixel com as pranchas.

### Refinamento contextual e anomalia opcional

A passagem de [Geleira e Santuário](CONTEXT_REFINEMENT.md) variou a silhueta do relevo alpino, combinou neve e rocha nas superfícies existentes e aprofundou os distritos góticos com sustentação visual. As fontes de luz e os seis fingerprints físicos permanecem canônicos. As bordas de alguns recortes de relevo na vista mais ampla e a variedade de detalhe distante continuam oportunidades de produção, não uma alegação de fidelidade total.

A [vertical inicial de Anomalias de Caos](CHAOS_ANOMALY.md) separa uma surpresa global opt-in da rotação normal de 18 eventos: altera temporariamente as ações do equipamento, sem mudar a partida ou a física da arena. O próximo gate é permitir a seleção entre ambos os aparatos fictícios e dar ao catálogo outras assinaturas (permutação real do grimório e troca de posições seguras), com arte própria e provas independentes. Mantém-se a necessidade de teste humano e GPU física.

## Atualização — três anomalias e origem óptica

O [catálogo de anomalias globais](CHAOS_EXPANSION.md) mantém os 18 eventos locais e as três catástrofes previamente validados. A nova expansão teve 72 casos nativos (seis arenas, três presets, quatro variantes/regras), mesma geometria física e restauração de estados. O projetor de luz utiliza o ponto emissor da malha empunhada, sem trajetória visual duplicada nos contatos próximos; os testes também verificam a linha em vista de mundo. A validação visual não equivale a fidelidade integral a um jogo de referência. A direção autoral, leitura do HUD em fundos claros/escuros e um grimório físico navegável são o próximo gate de produção.

## Atualização — grimório físico e leitura de combate

O [checkpoint do grimório/HUD](GRIMOIRE_HUD.md) já tem malha volumétrica, folha deformável e entrada real validada. Capturas em Alto e três formatos provam o fluxo; os demais casos ainda estão em revisão, sem prometer fidelidade total ou FPS de GPU física.
