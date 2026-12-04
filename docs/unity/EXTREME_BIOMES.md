# Geleira Partida, Templo Vulcânico e Santuário — terceira passagem de biomas

[Prancha dos seis ambientes](../reference/six-arena-mood-sheet.png) · [Critérios de fidelidade](FIDELITY_TARGETS.md).

## Produção de modelos e materiais

A biblioteca ganhou quatro modelos geológicos CC0 reais e oito conjuntos adicionais de superfícies escaneadas (neve, rocha, alvenaria e ardósia), além de dois novos panoramas baseados em fotografia CC0 de nuvens. Os arquivos brutos somam 23,96 MiB, com origem, autor e MD5/SHA-256 registrados. As superfícies foram adaptadas para URP: albedo, normal, máscara metallic/smoothness e occlusion. O resultado é uma biblioteca de derivados versionada, sem depender de baixar novamente serviços externos.

| Modelo autoral (Blender) | Triângulos | Estágios |
|---|---:|---:|
| Portal da Geleira | 12.760 | 4 |
| Portal Vulcânico | 12.484 | 4 |
| Portal do Santuário | 12.484 | 4 |
| Pilar gelado | 748 | 4 |
| Coluna de basalto | 648 | 4 |
| Obelisco reliquiário | 568 | fixo, como no servidor |

As fachadas possuem cantaria individual, pilares com molduras, arcos ogivais, nichos e gemas emissivas, cornijas e ameias. A porta ornamental é uma parede sólida real de proteção, não uma abertura visual com colisão invisível. Os arcos gelados partidos são geometrias abertas acima da altura do jogador, ligadas aos estágios superiores dos dois pilares que os sustentam. A malha original dos seis modelos foi criada e reimportada no Blender, UVs e normais finitos, zero triângulos degenerados. Os quatro modelos CC0 têm 4.300, 3.598, 1.800 e 1.600 triângulos após redução e também passaram pelo FBX round trip.

[Inventário atualizado](asset_inventory.json) · [Fontes originais](extreme-biomes-source-lock.json). Total: **408 recursos catalogados, 150 modelos e 192 texturas**, dos quais 88 modelos externos adaptados. Nenhum asset pago ou copiado de um jogo proprietário.

## Geleira Partida

As dez superfícies originais (discos e caixas rotacionadas) permanecem, mas são montadas com 76 setores físicos. Alturas em coordenadas globais mantêm continuidade entre as superfícies que se encontram. Fendas existentes ficam abertas; a queda é real. A geologia abaixo dos pisos usa materiais de gelo estratificado, paredes e fragmentos, com neve/pedra em níveis. O shader de gelo usa veios e iluminação própria; pedras e cobertura de neve são reais. Portais quebrados, templo central, cristais e picos montanhosos tridimensionais dão contexto à arena. Fricção canônica preservada.

## Templo Vulcânico

60 setores de basalto, alvenaria, fissuras emissivas e nove piscinas de lava exatamente recortadas nos polígonos dos setores, com shader contínuo de magma e crosta resfriada. As piscinas herdam a destruição do chão, sem decalque flutuando quando a fundação some. Pilares estratificados, portal monumental, braziers, arcos de perímetro, rochas escaneadas e uma caldeira abaixo do mapa. Montanhas vulcânicas com canais emissivos e pluma animada no horizonte. A primeira captura estava escura demais; a direção de iluminação e a composição do céu foram revistas para deixar a cantaria legível sem descaracterizar o clima.

**Comportamento real:** a autoridade local aplica a regra canônica quando os pés estão até 0,35 m do piso dentro da piscina. O dano de lava é 12 DPS, em ticks de meio segundo, e a queimadura dura 1,5 s após sair. Água extingue o estado até novo contato. Lava sem superfície física não causa dano por uma colisão fictícia.

## Santuário das Armadilhas

87 setores de cantaria com inlays de bronze e runas, arquitetura de claustro, portal roxo, tochas quentes, céu de nuvens crepuscular e lua texturizada. Oito obeliscos canônicos mantêm sua posição e a condição de estrutura fixa; seus suportes são reforçados. O modelo autoral incorpora cristal colorido e símbolos verticais com emissão controlada. Os obeliscos usam a configuração original: elemento, alcance, cadência, modo (projétil/nova) e multiplicador de dano de cada armadilha.

**Comportamento real:** 0,9 s de aviso visual de armação; a autoridade procura o alvo vivo mais próximo e usa o mesmo caminho de conjuração/impacto dos feitiços, com dono neutro (sem assassino fantasma). Projéteis ignoram apenas o colisor do próprio obelisco de origem; reações, zonas, coberturas, terreno e dano são resolvidos pelo combate existente. A mira visual não aplica dano por si só.

## Automação e revisão

O pipeline usa `fetch_extreme_biomes.py`, `adapt_extreme_biomes.py`, `grade_extreme_biomes.py` e `extreme_hero_models.py`, com derivados, fontes e licenças. Para reproduzir localmente basta `pipeline.py prepare` e o Builder; não é necessário redownload de fontes externas.

O modo de revisão `--arena=traps --review=trap --capture=/absoluto/aviso.png` captura armamento e impacto confirmado da nova de gelo sem adulterar a captura. O teste usa a autoridade ativa da partida. Mapas capturáveis por `review_arenas.py` em qualquer player desktop.

## Capturas reais — Unity 6.3 LTS

![Geleira Partida em execução](media/extreme-glacier-reference.webp)

![Templo Vulcânico em execução](media/extreme-volcano-reference.webp)

![Santuário em execução](media/extreme-traps-reference.webp)

[Visão ampla da Geleira](media/extreme-glacier-overview.webp) · [Vulcão](media/extreme-volcano-overview.webp) · [Santuário](media/extreme-traps-overview.webp).

[Comparação das seis concepts e o jogo atual](media/six-arena-production-comparison.webp) · [Relatório dos frames reais](media/extreme-review-report.json).

O modo de revisão registrou o aviso real e a nova de gelo de um obelisco sem jogador dono. O círculo de aviso corresponde ao raio canônico do feitiço (5 m para a nova de gelo), não um efeito visual arbitrário.

![Obelisco armado](media/extreme-trap-warning.webp)

[Impacto neutro confirmado](media/extreme-trap-warning-impact.webp). Esta última imagem também revela uma diferença importante de qualidade de VFX: o gelo ainda usa linhas gráficas demais, em vez de fragmentos volumétricos e névoa de impacto. A próxima passagem deve substituir essas assinaturas provisórias, sem alterar o raio/dano/tempo do feitiço.

## Limites

As seis arenas agora possuem terreno físico e uma primeira passagem de arte direcionada pela prancha. Isso não é garantia de 100% de similaridade: a pintura de referência ainda tem maior densidade de arquitetura, vegetação/geologia, controle de silhueta, iluminação e qualidade de texturas. A revisão dos VFX dos feitiços e rituais é a próxima prioridade; os frames em GPU-alvo, playtest, áudio e multiplayer final ainda precisam de validação. As adições arquitetônicas locais à Unity não alteram o JSON canônico nem o servidor original.
