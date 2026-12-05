# Anomalias de Caos — catálogo global

A opção **ANOMALIAS DE CAOS** continua sendo uma escolha do próprio duelo. Não cria modo ou mapa separado. Desligada por padrão, mantém as três assinaturas locais de cada arena e a sequência aleatória anterior. Ligada, uma das três anomalias globais é sorteada pela seed e misturada aos três eventos locais elegíveis. O relógio da partida e uma ult aceita podem impedir sua ocorrência; não se promete uma anomalia em todos os duelos. O catálogo continua com 18 eventos locais distintos.

## Curto-circuito da Realidade

O primeiro protótipo de equipamento tinha atribuição fixa. Esta versão permite alternar entre o **Projetor do Paradoxo** e a **Lâmina do Horizonte Partido** durante os 18 s ativos, depois de 3,5 s de aviso. Há 3,5 s de recuperação. O primeiro objeto é determinado pela seed/slot de mago, mas cada participante pode escolher outro.

- **1 e 2**: seleção do aparato; **Q/E** ou roda: alternar. **Mouse esquerdo**: ação virtual temporária. **I**: inspeção original. O HUD mostra o objeto real e a carga; os oito slots de magia não competem com as ações temporárias.
- O acabamento foi redesenhado em grafite, metal usinado, polímero e vidro óptico de cor contida. A lâmina curta é um prisma impossível de luz, com uma silhueta contínua. A inspiração é o contraste industrial contemporâneo dentro de uma arena de magos, sem cópia de modelo, mecanismo, procedimento ou animação de arma real/proprietária.
- As duas ações compartilham uma única reserva de carga e recuperação no relógio da simulação. Uma seleção aceita tem animação curta e intervalo comum; não restaura recurso nem encurta cooldown. Os bots usam a mesma autoridade. Mana, vida, estado elemental, magias e cooldowns canônicos não são substituídos.
- A apresentação de energia nasce no **marcador óptico da peça 3D realmente empunhada**, tanto no mundo quanto no modelo de primeira pessoa. O pulso luminoso percorre a linha visual do contato virtual confirmado, com uma conexão curta no overlay da mão. O ponto do contato, dano, cobertura e autoridade do jogo não dependem do modelo, câmera, animação ou trajetória cosmética. Não há operação física de arma real. A camada de efeitos e seus marcadores são descartados na restauração.
- A seleção, inspeção e ação têm gestos originais diferentes. No retorno, o grimório e todos os estados originais reaparecem; dano que aconteceu durante o evento continua real.

O [levantamento de assets](CHAOS_ANOMALY.md) encontrou opções CC0 e CC-BY de modelos fictícios. A [prospecção adicional de modelos prontos com acabamento realista](FICTIONAL_EQUIPMENT_ASSETS.md) registra as licenças, os candidatos, os downloads indisponíveis e os motivos de não integração. Nenhum candidato contemporâneo gratuito comprovou conjuntamente aparência superior, origem e licença de redistribuição; o modelo alienígena encontrado fica reservado a uma possível anomalia separada. Nesta passagem, o acabamento principal é autoral, reutilizando materiais licenciados já inventariados.

## Grimório Embaralhado

Durante o aviso, letras, margens e sigilos do livro começam a se soltar. Na fase ativa de 18 s, uma permutação determinística própria de cada mago reorganiza suas oito posições. Cada tecla aponta para um feitiço diferente do original, mas o conjunto equipado, os timers reais, a mana e as regras elementais não são modificados. O HUD troca os ícones e estados para representar a ordem verdadeira. Selecionar e conjurar durante o evento usa exatamente o feitiço mostrado. Os bots utilizam o mesmo mapeamento. O aviso e a UI deixam o contrajogo legível: olhar as novas teclas, não adivinhar. Em recuperação, a ordem normal volta sem recarregar magias ou curar dano.

## Troca de Destinos

Dois pares de familiares ganham marcas geométricas distintas durante 4 s de aviso. No início da fase ativa de 16 s, cada par tenta uma única troca de posições. A troca ocorre somente quando **ambos** estão vivos, estáveis, apoiados em superfícies físicas reais, e ambos os destinos têm espaço, distância de borda/perigo e apoio sob a pegada. Dash em andamento, ar, lava, plataforma móvel, ausência de apoio, outro familiar ou obstáculo sólido causam a omissão do par inteiro, sem buscar uma nova vítima.

A transformação é uma regra fantástica do jogo: não chama respawn, não altera vida, mana, estados, pontuação, velocidades, cooldowns ou a configuração de colisores. A câmera acompanha a posição real do jogador. Os portais só fazem a confirmação luminosa nos pares efetivamente deslocados; propostas bloqueadas usam marca atravessada discreta. Ao sair, desaparecem as marcas — não se desfaz um deslocamento real nem a movimentação posterior dos jogadores.

## Autoridade e restauração

Os três eventos globais usam o diretor determinístico, seus avisos e o lease de atmosfera existentes. Não coexistem com outra anomalia ou uma ult em andamento. Uma ult aceita preempta e restaura a apresentação; uma tentativa rejeitada não cancela a anomalia. Reentrada, fim do duelo e lobby não conservam seleção, banco de carga, malhas temporárias nem efeitos. A opção gráfica não muda a regra. A implementação é local e prepara identificação e determinismo para futura autoridade de rede, sem alterar o protocolo ou servidor Godot.

## Validação no executável

**72 testes Unity** (19 EditMode e 53 PlayMode), 1.118 asserções Core, 114 arquivos C# analisados em Roslyn, 624 ativos verificados. A regressão do servidor original passou nos testes de balanceamento, smoke e ritual replicado. Duas matrizes no mesmo player: **36 provas de seleção e 36 de outras anomalias, total 72 casos nativos** sem falha. Cada caso de seleção executa as duas ações reais e verifica troca sem recarga, dano preservado, retorno e origem óptica; cada caso de mundo comprova conjuração normal e permutação ou deslocamento real, sem reset de estado.

Build Linux LZ4HC **356,194,909 bytes** (+72,998 desde a primeira anomalia), seis fingerprints físicos iguais. SHA-256 combinado `a5e6fb79c70bc39a5b1fff15e2b569a2622bc3ffc42a75513e56bdafb45e56eb`.

**Prova de origem visual:** 36 emissões verificadas, duas amostras de pose por emissão (72). Erro máximo mundo 0.000000 m, primeira pessoa 0.000000 m, contato 0.000000 m, núcleo óptico na linha 0.000000 m. Conexão viewport (erro máximo normalizado) 0.000014, junção do trecho mundo 0.000000 m. Em primeira pessoa, o caminho integral do corpo local não aparece como ramo duplicado. As capturas usam contatos próximos (junção no contato, progresso 1.0); a geometria de continuação longa não foi comprovada por essas imagens. O PlayMode também desliga a câmera óptica e confirma a linha integral no mundo. A leitura acompanha a mão; o contato é resolvido independentemente. A amostragem controlada comprova origem e geometria nesses casos, não velocidade de animação em tempo real.

| Arena | Projetor→lâmina | Lâmina→projetor | Grimório | Destinos |
|---|---|---|---|---|
| Cidadela | [Alto](media/chaos-switch-island-emitter.webp) · [Perfis](media/chaos-switch-island-emitter-profiles.webp) | [Alto](media/chaos-switch-island-blade.webp) · [Perfis](media/chaos-switch-island-blade-profiles.webp) | [Alto](media/chaos-world-island-shuffle.webp) · [Perfis](media/chaos-world-island-shuffle-profiles.webp) | [Alto](media/chaos-world-island-swap.webp) · [Perfis](media/chaos-world-island-swap-profiles.webp) |
| Ruínas Celestes | [Alto](media/chaos-switch-sky-emitter.webp) · [Perfis](media/chaos-switch-sky-emitter-profiles.webp) | [Alto](media/chaos-switch-sky-blade.webp) · [Perfis](media/chaos-switch-sky-blade-profiles.webp) | [Alto](media/chaos-world-sky-shuffle.webp) · [Perfis](media/chaos-world-sky-shuffle-profiles.webp) | [Alto](media/chaos-world-sky-swap.webp) · [Perfis](media/chaos-world-sky-swap-profiles.webp) |
| Floresta | [Alto](media/chaos-switch-forest-emitter.webp) · [Perfis](media/chaos-switch-forest-emitter-profiles.webp) | [Alto](media/chaos-switch-forest-blade.webp) · [Perfis](media/chaos-switch-forest-blade-profiles.webp) | [Alto](media/chaos-world-forest-shuffle.webp) · [Perfis](media/chaos-world-forest-shuffle-profiles.webp) | [Alto](media/chaos-world-forest-swap.webp) · [Perfis](media/chaos-world-forest-swap-profiles.webp) |
| Geleira | [Alto](media/chaos-switch-glacier-emitter.webp) · [Perfis](media/chaos-switch-glacier-emitter-profiles.webp) | [Alto](media/chaos-switch-glacier-blade.webp) · [Perfis](media/chaos-switch-glacier-blade-profiles.webp) | [Alto](media/chaos-world-glacier-shuffle.webp) · [Perfis](media/chaos-world-glacier-shuffle-profiles.webp) | [Alto](media/chaos-world-glacier-swap.webp) · [Perfis](media/chaos-world-glacier-swap-profiles.webp) |
| Vulcão | [Alto](media/chaos-switch-volcano-emitter.webp) · [Perfis](media/chaos-switch-volcano-emitter-profiles.webp) | [Alto](media/chaos-switch-volcano-blade.webp) · [Perfis](media/chaos-switch-volcano-blade-profiles.webp) | [Alto](media/chaos-world-volcano-shuffle.webp) · [Perfis](media/chaos-world-volcano-shuffle-profiles.webp) | [Alto](media/chaos-world-volcano-swap.webp) · [Perfis](media/chaos-world-volcano-swap-profiles.webp) |
| Santuário | [Alto](media/chaos-switch-traps-emitter.webp) · [Perfis](media/chaos-switch-traps-emitter-profiles.webp) | [Alto](media/chaos-switch-traps-blade.webp) · [Perfis](media/chaos-switch-traps-blade-profiles.webp) | [Alto](media/chaos-world-traps-shuffle.webp) · [Perfis](media/chaos-world-traps-shuffle-profiles.webp) | [Alto](media/chaos-world-traps-swap.webp) · [Perfis](media/chaos-world-traps-swap-profiles.webp) |

### Medições pareadas do player

Amostra curta de 8 frames antes/ativo, 960×540 em OpenGL Core/llvmpipe. Cada célula indica mediana antes→ativo, draw calls e memória usada Unity (MiB), não VRAM física. Não inferir FPS sustentado de uma GPU física.

| Arena / preset | Projetor→lâmina | Lâmina→projetor | Grimório | Destinos |
|---|---:|---:|---:|---:|
| Cidadela · Alto | 359.7→361.1 ms; 6262→6233 draws; 325.5→327.7 MiB | 324.2→345.9 ms; 6262→6219 draws; 324.8→326.3 MiB | 352.2→335.1 ms; 6158→6174 draws; 325.0→326.1 MiB | 340.5→343.0 ms; 6030→6763 draws; 325.4→326.6 MiB |
| Cidadela · Médio | 312.2→318.4 ms; 5924→5906 draws; 325.4→326.6 MiB | 289.1→304.8 ms; 5924→5892 draws; 325.4→326.7 MiB | 286.7→278.6 ms; 5830→5841 draws; 324.9→326.5 MiB | 282.2→288.8 ms; 5705→6472 draws; 324.8→326.5 MiB |
| Cidadela · Batata | 188.8→166.3 ms; 3008→2988 draws; 323.7→325.3 MiB | 166.8→162.7 ms; 3007→2973 draws; 323.7→325.9 MiB | 201.6→192.6 ms; 2942→2949 draws; 324.0→325.2 MiB | 168.7→161.7 ms; 2878→3161 draws; 323.8→324.9 MiB |
| Ruínas Celestes · Alto | 205.6→206.8 ms; 2505→2493 draws; 316.3→317.8 MiB | 206.5→216.4 ms; 2505→2451 draws; 316.4→317.6 MiB | 204.3→200.1 ms; 2410→2423 draws; 316.0→317.1 MiB | 222.1→263.3 ms; 2410→5173 draws; 316.5→318.7 MiB |
| Ruínas Celestes · Médio | 185.7→161.2 ms; 2394→2376 draws; 316.7→317.8 MiB | 170.2→169.7 ms; 2394→2348 draws; 316.9→318.3 MiB | 170.0→174.0 ms; 2300→2309 draws; 317.0→318.1 MiB | 164.6→205.1 ms; 2300→4664 draws; 316.6→319.0 MiB |
| Ruínas Celestes · Batata | 95.2→88.7 ms; 1151→1135 draws; 315.9→317.9 MiB | 95.0→98.9 ms; 1151→1121 draws; 316.0→318.0 MiB | 101.8→93.4 ms; 1087→1092 draws; 315.8→316.9 MiB | 94.0→119.8 ms; 1087→2172 draws; 316.3→317.7 MiB |
| Floresta · Alto | 394.8→398.5 ms; 5599→5587 draws; 312.4→313.6 MiB | 399.0→382.1 ms; 5599→5545 draws; 312.4→314.8 MiB | 396.4→410.3 ms; 5637→5651 draws; 312.6→314.3 MiB | 409.1→453.2 ms; 5637→7735 draws; 312.6→314.9 MiB |
| Floresta · Médio | 305.4→306.3 ms; 4740→4724 draws; 312.0→314.4 MiB | 319.0→298.7 ms; 4740→4696 draws; 312.4→315.1 MiB | 310.9→309.0 ms; 4747→4757 draws; 312.3→313.7 MiB | 325.6→317.3 ms; 4747→6028 draws; 312.6→314.6 MiB |
| Floresta · Batata | 174.4→167.4 ms; 2232→2214 draws; 310.5→313.3 MiB | 171.7→227.1 ms; 2232→2200 draws; 310.4→312.8 MiB | 166.9→159.6 ms; 2202→2209 draws; 310.3→312.0 MiB | 173.0→158.6 ms; 2202→2718 draws; 310.8→312.5 MiB |
| Geleira · Alto | 216.3→221.2 ms; 3459→3431 draws; 315.6→317.5 MiB | 237.0→212.1 ms; 3459→3417 draws; 316.2→317.5 MiB | 231.9→223.7 ms; 3357→3373 draws; 316.1→317.1 MiB | 240.4→259.0 ms; 3261→4561 draws; 315.4→317.0 MiB |
| Geleira · Médio | 204.2→186.7 ms; 3403→3371 draws; 316.3→317.9 MiB | 172.1→190.8 ms; 3403→3357 draws; 316.8→318.7 MiB | 200.3→187.6 ms; 3308→3320 draws; 316.2→317.5 MiB | 185.7→196.6 ms; 3180→4448 draws; 315.6→317.4 MiB |
| Geleira · Batata | 118.4→103.3 ms; 1729→1709 draws; 316.0→317.5 MiB | 111.0→94.6 ms; 1729→1695 draws; 315.5→317.5 MiB | 106.1→113.1 ms; 1666→1673 draws; 315.6→316.6 MiB | 109.6→122.0 ms; 1634→2023 draws; 315.5→316.5 MiB |
| Vulcão · Alto | 223.4→210.0 ms; 2120→2078 draws; 313.6→315.1 MiB | 201.7→212.3 ms; 2120→2078 draws; 313.4→315.4 MiB | 224.7→226.8 ms; 2025→2039 draws; 313.4→314.5 MiB | 204.8→223.8 ms; 1914→2636 draws; 313.2→314.1 MiB |
| Vulcão · Médio | 165.3→166.9 ms; 1994→1952 draws; 313.9→315.8 MiB | 183.1→163.9 ms; 1995→1952 draws; 313.2→315.1 MiB | 178.6→201.1 ms; 1898→1908 draws; 313.9→315.0 MiB | 167.7→188.8 ms; 1802→2610 draws; 314.2→315.3 MiB |
| Vulcão · Batata | 123.3→120.4 ms; 1208→1173 draws; 313.3→315.3 MiB | 125.5→144.9 ms; 1208→1172 draws; 313.2→315.2 MiB | 118.0→111.5 ms; 1146→1152 draws; 313.3→314.3 MiB | 117.7→129.9 ms; 1082→1479 draws; 313.2→314.1 MiB |
| Santuário · Alto | 219.4→222.3 ms; 1970→1934 draws; 294.6→296.7 MiB | 208.2→213.0 ms; 1970→1934 draws; 295.4→297.1 MiB | 215.7→222.4 ms; 1867→1878 draws; 294.8→296.0 MiB | 200.9→199.9 ms; 1771→1571 draws; 294.4→295.4 MiB |
| Santuário · Médio | 176.7→178.9 ms; 1892→1856 draws; 295.6→297.4 MiB | 171.3→187.9 ms; 1892→1856 draws; 295.6→297.2 MiB | 188.1→181.0 ms; 1789→1797 draws; 295.8→296.5 MiB | 169.9→163.5 ms; 1693→1545 draws; 294.7→295.8 MiB |
| Santuário · Batata | 113.0→103.7 ms; 1135→1103 draws; 294.9→296.4 MiB | 105.9→104.7 ms; 1135→1103 draws; 294.9→296.7 MiB | 105.3→104.0 ms; 1064→1068 draws; 294.4→295.8 MiB | 112.5→97.7 ms; 1000→875 draws; 294.6→295.6 MiB |

Os dois modelos originais somam 12,586 triângulos únicos, com malhas compartilhadas e cinco apresentações ativas (quatro no mundo e uma local). A seleção não reconstrói as malhas. Máscaras reais de pares deslocados registradas: 15. Os testes incluem omissão de pares com apoio/ocupação/perigo incompatíveis. Os cues sonoros originais são gerados localmente; não houve dispositivo de saída de áudio físico neste host.

[Relatório nativo da seleção e origem óptica](chaos-switch-report.json) · [Relatório nativo do mundo](chaos-world-report.json). A integração online Unity continua fora deste checkpoint.

### Inspeção dos dois equipamentos — captura direta

[Projetor do Paradoxo](media/chaos-projector-inspection.webp) · [Lâmina do Horizonte Partido](media/chaos-blade-inspection.webp)

São frames do player Unity na Cidadela, preset Alto, com o gesto de inspeção aceito. A composição conserva a linguagem fantástica, com acabamento contemporâneo contrastante no projetor e um prisma de luz na lâmina. Não reproduz armas reais ou modelos/animadores de CS:GO.
