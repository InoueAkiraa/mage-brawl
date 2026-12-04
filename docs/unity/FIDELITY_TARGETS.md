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
| Cidadela | Observatório astronômico com fachada monumental dourada, coroa com cristal turquesa, estátuas e arcadas; piso de pedra roxa/âmbar, juntas naturais, inlay astral, degradação real, escarpas e raízes, pôr do sol. | Iterações reais de terreno, kitbash e hero; refinar estatuária, vegetação/grandes patamares, escala da arquitetura e silhueta. |
| Geleira Partida | Montanhas nevadas, gelo estratificado, fendas reais entre plataformas, arcos partidos com cristal azul, neve sobre pedra e luz fria solar. | Primeira passagem real: placas setorizadas, fendas, montanhas, portais partidos e gelo estratificado. Refinar detalhe das escarpas e realismo de neve. |
| Templo Vulcânico | Rocha basáltica irregular, falhas incandescentes e lava, templo/portal monumental em bronze escuro, tochas/brasas, montanhas e cinzas. | Primeira passagem real: basalto setorizado, lava recortada e funcional, portal, braziers, caldeira e monte ativo. Refinar narrativa das ruínas e magma. |
| Ruínas no Céu | Plataformas antigas separadas, rampas/escadas onde a física permite, pontes móveis, pilares e arcos em terraço solar, gramíneas, nuvens embaixo. | Primeira passagem real com plataformas móveis setorizadas, arcos sustentados e fundações; continuar ornamentos, nuvens, material e escala. |
| Floresta Arcana | Uma grande árvore/raízes estruturantes e vegetação em níveis, ruínas de musgo, copa, luz filtrada, pedra e solo natural, partículas/fireflies e cristais. | Primeira passagem real com setorização, árvores de biblioteca adaptadas, ruína, ambiente e vegetação; continuar volume e refinamento material. |
| Santuário das Armadilhas | Claustro sombrio, obeliscos/portal roxo, piso de cantaria com desenho de armadilhas legível, lâmpadas/névoa/torres, contraste âmbar-violeta. | Primeira passagem real: claustro, portal ogival, lua, piso e oito obeliscos funcionais com aviso. Refinar ornamentação e contraste. |

Prancha: [seis mapas](../reference/six-arena-mood-sheet.png), [construção](../reference/citadel-construction-sheet.png), [chão](../reference/citadel-ground-production-sheet.png).

## Fluxo

Usar as bibliotecas CC0 já baixadas, buscar recursos adicionais somente quando faltarem formas ou materiais, adaptar no Blender, gerar ou esculpir os elementos exclusivos necessários. Os seis mapas já estão acessíveis no treino; fazer cada um capturável com revisão repetível, com a mesma autoridade e testes. Priorizar a conclusão do visual de todos os mapas antes de dispersar para adições de quantidade; depois aprofundar as diferenças de arte remanescentes.
