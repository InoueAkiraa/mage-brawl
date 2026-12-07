# Cidadela Astral — guia de produção e primeira implementação
**04/12/2026 · branch `migration/unity6-foundation` · não substitui o Unity.**

## Leitura visual e referências
A referência funcional continua Brawl Arcano. De [YAPYAP (Steam)](https://store.steampowered.com/app/3834090/YAPYAP/) e [capturas públicas](https://steamdb.info/app/3834090/screenshots/) interessa o contraste de magia séria e caos físico engraçado, a sensação tátil dos ambientes e a silhueta imediatamente legível de objetos e efeitos. Não reproduzir personagens, geometria, níveis, UI ou texturas proprietárias. Aqui o tema é um santuário astronômico em ruínas, não uma escola.

- Silhueta: torre-observatório, bronze em círculos e arcos góticos curtos, pilares com bases largas, estátuas ligadas à arquitetura, pedras grandes e imperfeitas.
- Paleta Cidadela: pedra cinza-âmbar, rocha malva, bronze oxidado, turquesa de cristais, luz de pôr do sol. As outras arenas não herdam este clima por obrigação.
- Contraste: detalhes de borda e ranhuras, materiais foscos, texturas com pátina; emissão reservada a runas e magia. O piso e a estrutura precisam fazer parte do mesmo conjunto.
- Proporção: familiar pequeno, arquitetura desproporcional e monumental; elementos identificáveis a distância; efeitos intensos e rápidos, sem granular demais.
- Regras: a maior parte do mapa é física. Controle de dano por autoridade, sinais visuais nos estágios, e rotas/spawns protegidos para preservar o duelo.

## Pranchas originais
Estas são **concept arts de produção assistidas por IA** (não são screenshots, não são textura pronta, nem malhas). Base: `docs/reference/citadel-concept.png`, já no projeto. Elas orientam a modelagem e o julgamento humano; a arte final não deve ter ranhuras, espirais, símbolos ou formas aleatórias que não tenham função.

![Modularidade, geologia, estágios de destruição](../reference/citadel-construction-sheet.png)

![Exploração de seis mapas](../reference/six-arena-mood-sheet.png)

### Alvo máximo de chão, após revisão com Igor
![Prancha detalhada de chão, fraturas e integração](../reference/citadel-ground-production-sheet.png)

A nova prancha elimina a quadrícula uniforme: placas grandes poligonais, encaixes irregulares, relevo navegável, lascas e argamassa visível. A implementação usa setores interligados de borda irregular e subdivisão de placas por Voronoi; as três etapas de dano retiram material e deixam fragmentos antes do colapso físico. A textura escaneada é apenas microvariação de desgaste misturada às texturas autorais de arenito e ardósia, não um mosaico pequeno repetido sobre cada placa. A prancha é o alvo de arte máximo para os próximos refinamentos, não uma alegação de igualdade pixel a pixel.

| Mapa | Identidade | Prioridade de construção |
|---|---|---|
| Cidadela Astral | Observatório monumental, céu lilás/âmbar, pedra lavrada | Geologia em módulos, bases enterradas, ruínas graduais |
| Geleira | Fendas glaciais, pedra azul e neve, aurora | Prateleiras de gelo e solo sólido/escorregadio legível |
| Vulcão | Basalto e rios de lava; fogo alaranjado contra rocha fosca | Rocha em estratos, pontes e regiões perigosas claramente marcadas |
| Floresta | Ruínas engolidas por raízes; luz filtrada esmeralda | Textura orgânica, raízes e componentes destrutíveis |
| Santuário das Armadilhas | Claustros de pedra fria, névoa localizada | Altares, arcos quebrados, armadilhas legíveis |
| Ruínas no Céu | Estruturas isoladas e pontes suspensas | Plataforma móvel, sinais claros de borda e movimento |

Os nomes visuais das pranchas são exploração, não alteração do catálogo canônico de mapas. Outros cinco mapas têm prefabs de base; o novo chão físico é exclusivo da Cidadela por enquanto.

## Recursos pesquisados
| Fonte | Uso / licença | Decisão |
|---|---|---|
| [Poly Haven: Stone Floor](https://polyhaven.com/a/stone_floor) (Dimitrios Savva) | CC0; mapas Diffuse, Normal GL e Roughness 1K | **Importado e adaptado**: camada de desgaste discreta misturada ao arenito e ardósia autorais, normal URP, rugosidade em smoothness. Arquivos fontes e aviso em `tools/unity_pipeline/third_party/polyhaven-stone-floor/`, SHA no catálogo; download oficial com MD5 conferido. |
| [Poly Haven: Floor Pattern 01](https://polyhaven.com/a/floor_pattern_01) | CC0 | Candidato para variações; não importado. |
| [ambientCG: PavingStones149](https://ambientcg.com/view?id=PavingStones149) | CC0 | Candidato para musgo/pedra em outro mapa. |
| [Quaternius Universal Animation Library](https://quaternius.com/packs/universalanimationlibrary.html) / [itch.io](https://quaternius.itch.io/universal-animation-library) | Standard gratuito CC0, locomoção humanoide, FBX | Recurso recomendado para bonecos humanoides. O familiar tem rig customizado 17 ossos sem dedos/pés humanoides, logo retarget genérico não é direto; não importamos um segundo rig sem necessidade. |
| [Quaternius Universal Animation Library 2](https://quaternius.itch.io/universal-animation-library-2) | CC0, clips de ações/locomoção | Referência e candidato futuro. |
| [Human Basic Motions FREE](https://assetstore.unity.com/packages/3d/animations/human-basic-motions-free-154271) | Gratuito, Asset Store EULA padrão | Animações humanoides, não redistribuir arquivos-fonte da loja no Git público. Não baixado. |

Não há compra, chave de API ou serviço pago. Para Steam, registrar artes conceituais assistidas por IA na proveniência e no [Content Survey](https://partner.steamgames.com/doc/gettingstarted/contentsurvey), quando aplicável. Nenhum asset de YAPYAP foi baixado ou incorporado.

## Modelagem e destruição implementadas
- A arquitetura original é materializada em FBX via Blender. `fracture_models.py` separa as 8 famílias principais em grupos de alvenaria independentes (base, corpo inferior, corpo médio, topo); verifica malha UV, materiais e contagem de triângulos no round-trip. O Builder encaixa a malha numa raiz de escala independente da rotação de importação.
- **Dois novos módulos de alvenaria**: portal selado do observatório e ala de muralha, construídos no Blender por `citadel_architecture.py` a partir das vistas ortográficas da prancha, UV e materiais próprios, exportados e reimportados. Doze peças fisicamente interativas organizam quatro alas monumentais na Cidadela (49 estruturas locais, 37 do mapa canônico + 12 novas). Os portais têm portas seladas, portanto seus colliders sólidos correspondem à leitura visual.
- **4 estados**: intacta, perda de topo, perda de segundo andar, colapso com base remanescente. Colisão perde altura conforme o material visível; cristal mantém seu estilhaçamento especial. Fundação de entulho integra o modelo ao relevo.
- Terreno procedural em 120 setores interligados de aproximadamente 6 m (92 destrutíveis e 28 reforçados depois da segunda passagem): placas chanfradas, altura ondulada compartilhada entre setores, placas Voronoi interligadas, chanfros e juntas de musgo, leito de argamassa e bordas geológicas mais profundas com perfil variável. O mesh collider é a superfície elevada real; sem disco invulnerável sob o terreno. Estágios de desgaste retiram placas; setor destruído abre um buraco físico. 160 HP por setor; setores estruturais/spawn protegidos; restauração após 30 segundos quando ninguém ocupa o espaço.
- Acertos de magias com dano a estrutura aplicam desgaste de acordo com impacto/área. Buraco remove a sustentação das construções daquele setor. Chão inválido impede paredes de gelo/targets de rituais e é evitado pelo bot. Esses valores são **regras da autoridade de treino Unity**, não protocolo online novo.
- VFX: 8 assinaturas geométricas originais, shaders de partículas por elemento (chamas com ruído animado, gotas, filamentos elétricos, poeira, cristais, espirais gravitacionais, vento e luz), flashes físicos de iluminação, núcleos emissivos, campos persistentes, trilhas, rupturas e áudio espacial. Tudo parte do cast/impacto simulado, não de um dano introduzido pelo VFX. Limites de partículas, 24 assinaturas simultâneas, 96 detritos. Rituais continuam com clima e gravidade do port original.

## Segunda passagem: biblioteca reaproveitada e terraços

Ver [biblioteca externa e kitbash da Cidadela](ENVIRONMENT_LIBRARY.md): 203 GLBs KayKit e dez conjuntos de scans Poly Haven baixados, 58 modelos selecionados e adaptados no Blender; quatro degraus físicos e novos detalhes na cena.

## Cena real versus alvo (primeira passagem; histórica)

![Primeira pessoa capturada na Unity](media/citadel-runtime-combat.webp)

![Colapso de piso e torre na Unity](media/citadel-runtime-destruction.webp)

A aparência real já segue a linguagem de placas poligonais e estruturas de pedra. A distância para a prancha ainda inclui detalhes de vegetação, escadas e terraços de maior escala e mais irregularidade da silhueta. Esta diferença deve orientar a próxima fase de modelagem e não ser escondida por filtros ou por imagens geradas. O [relatório Unity](VALIDATION.md) tem as capturas de impactos e dados reais.

## Próximos gates
Aprimorar o kit novo com variantes autorais (adereços, ruínas manuais, vegetação mais orgânica, mais detalhes de portal e observatório). Fazer novos rounds de comparação da cena com a prancha, rig/ciclos e game feel. Adaptar geologia/destruição aos demais mapas de acordo com seu tema, testar com GPU alvo e playtests, então implementar estado/deltas e validação de destruição no servidor autoritativo, para multiplayer real. Não considerar as pranchas como prova de qualidade 3D final.

## Proveniência das pranchas
- `citadel-construction-sheet.png`: SHA-256 `e5a71e63ac7375a3efa8d326e56e535df4103d0979278c20d7c025e2121e1fe1`.
- `six-arena-mood-sheet.png`: SHA-256 `40b02779b16a0afdea6dd368eb5853a5ea0b4236115485cf31c46d49f9dd7dac`.
- `citadel-ground-production-sheet.png`: SHA-256 `8274dc0a551324552e81a0fff0aaa653ab1b438d3cd5b071d9fffec58e2820f4`.
