# Magia · uma linguagem visual por elemento

Esta passagem substitui a assinatura linear inicial por formas, materiais, partículas, movimento e reação próprios. A imagem conceitual é alvo de qualidade; as imagens abaixo são do **executável Unity real**, não concept art nem uma promessa de que a arte está finalizada.

## Matéria, silhueta e leitura do combate

| Família | Lançamento | Impacto, efeito persistente e variantes |
|---|---|---|
| Fogo | Núcleo de plasma, cauda turbulenta; meteoro com miolo mineral; leque de pequenos projéteis. | Labaredas tridimensionais que crescem e se dissipam, frente de calor, brasas, fumaça, fragmentos no meteoro; alvo realmente queimando recebe brasas. |
| Água | Jato alongado, crista de onda curvada e recipiente de pressão da maré. | Cristas e espuma; maré com lâmina circular persistente; alvo encharcado recebe gotas. A esfera de varredura da onda agora sai acima do piso em vez de começar parcialmente enterrada. |
| Raio | Filamento quente, corona e ramificações irregulares. | Descarga vertical e ramificações rasteiras; tempestade mantém nuvem alta e descargas periódicas cosméticas; faíscas acompanham stun real. |
| Rocha | Rocha facetada com material mineral, rotação e poeira. | Pedras arremessadas, fissuras e onda de poeira; terremoto expande erupção e estilhaços. |
| Gelo | Lança facetada, pequenos prismas e manto frio. | Cristais sólidos crescendo, estilhaços e filme de geada; nove a dezessete prismas por impacto; a prisão de gelo tem mesh próprio com colisão e HP do muro canônico. |
| Gravidade | Núcleo escuro e anéis de acreção em planos inclinados; massa densa com fragmentos. | Singularidade sustentada e detritos em órbita; repulsão com casca expansiva, bandas torcidas e campo de pressão. |
| Vento | Fitas espirais, crista de rajada e rastro. | Fitilhos de pressão, frente de onda e coluna ascendente no salto; transparente para não esconder o combate. |
| Luz | Lança aurífera e colar radial. | Colunas e selo dourado de cura; estrela de impacto na lança; hemisfério geométrico de barreira e proteção local no estado de escudo. |

- O evento de conjuração/impacto confirmado permanece origem da apresentação. Não há colisores nos meshes de VFX e as partículas jamais definem dano.
- Avisos de rituais usam o raio horizontal autoritativo. Selo de terreno amostra a superfície de colisão em 321 vértices, omite triângulos sobre buracos e reposiciona o anel em elevação real. O aviso continua com centro e raios canônicos.
- A geometria de `fx_ice_wall.fbx` é autoral, gerada no Blender: 2.188 triângulos, UV, normais finitas, zero triângulos degenerados e reimportação aprovada. Ela foi encaixada no volume do collider/HP originais. Não adiciona uma nova magia, custo ou dano.
- Câmera recebe coice breve de conjuração, vibração em função da proximidade e intensidade do impacto, limitadas para preservar a mira. Estado congelado/desacelerado, molhado, queimando, stun e escudo têm feedback diretamente ligado ao CombatState.
- Orçamento: 10 meshes reutilizados (disco, esfera, hemisfério, prisma, pedra, toro, crista, onda radial, fita espiral e raio cônico), 22 raízes de impacto, quatro luzes de impacto simultâneas, 32 emissores de impacto com 128 partículas no máximo, 42 partículas por projétil e limite de emissores nos estados. Selos raros projetados têm mesh temporário de propriedade explícita e são destruídos com a marca.
- HLSL próprio URP: `SpellField` (ondas, fissuras, espiral, geada e selo), `SpellVolume` (plasma, água, descarga, gelo, acreção, vento e luz) e `RitualSky`. O filtro pictórico geral permanece direção de arte do jogo. Nenhum pacote de partículas proprietário ou serviço pago.

## Três rituais

O sistema continua exigindo três eliminações válidas e uso único por partida, com aviso prévio, impactos marcados e restauração ao fim.

- **Queda de meteoros**: o céu quente e a fumaça substituem temporariamente o clima; rastros percorrem as nuvens, meteoros reais convergem para as marcações e explodem em luz, fragmentos, brasas e quebra física do terreno/estruturas.
- **Desvio astral**: eclipse violeta com disco e corona, céu estelar, poeira ascendente, pedras levantadas cosméticas; gravidade reduzida e impulso de área regidos pela autoridade. As órbitas e levitação decorativa não colidem.
- **Era glacial**: tempestade de neve, aurora, névoa fria, cobertura temporária de cor/rugosidade em slots de material dos pisos; novas de gelo e alteração de atrito conforme dados. Materiais de lava/runa não viram neve. As propriedades anteriores, céu, luz, neblina, gravidade e atrito são restaurados ao término ou saída da partida.

## Revisão do jogo, não do concept

[24 feitiços — galeria de impactos](media/spellbook-vfx.webp) · [3 rituais — aviso, impacto e clima](media/ritual-vfx.webp) · [JSON da sessão real](media/spell-vfx-report.json) · [Nova do obelisco neutro](media/trap-vfx-neutral-nova.webp) · [Comparação real antes/depois](media/trap-vfx-before-after.webp).

A captura usa a arena original Cidadela e o fluxo real de conjuração: cada feitiço ocupa seu slot de elemento, as colisões e confirmação são do SpellCombat, e a câmera de revisão enquadra o ponto de impacto real sem HUD. O relógio de captura de 15 Hz é intencional, para garantir a fase de animação comparável em rasterizador por CPU; **não é benchmark de FPS**. Para os rituais, o harness injeta as três credenciais de eliminação pelo mesmo CombatState, então usa TryStart e deixa o relógio e impactos reais avançarem. Não simula uma luta com três abates. O obelisco é disparado quando o familiar entra no alcance e confirma o impacto sem dono.

```sh
python tools/unity_pipeline/pipeline.py bootstrap
python tools/unity_pipeline/pipeline.py player
# Executável Linux, sessão gráfica; passar --player para outro desktop nativo.
python tools/unity_pipeline/review_magic.py --glcore
# Regenerar a galeria a partir dos PNG/JSON existentes:
python tools/unity_pipeline/review_magic.py --from-captures
```

## Limites e próximos gates

A tela de revisão não mede legibilidade com quatro jogadores humanos, GPU real, áudio ouvido, resoluções variadas, rede ou VFX simultâneos em produção. A coerência gráfica das seis arenas ainda tem diferenças em relação às pranchas — especialmente riqueza arquitetônica e transições de material, e os volumes de magia precisam de mais detalhe artesanal e ajuste em movimento. Não tratar o resultado como aprovação integral de fidelidade. Multiplayer autoritativo da apresentação Unity continua a ser integrado; o protocolo canônico e o conteúdo Unity permanecem intactos.
