# Eventos ao vivo e catástrofes — direção de produção

**Estado: 18/18 eventos implementados** no duelo local Unity — [Ruínas Celestes](LIVE_SKY_EVENTS.md), [Cidadela](LIVE_CITADEL_EVENTS.md) e [quatro outras arenas](WORLD_PHENOMENA.md). A segunda família de [relíquias impossíveis](FESTIVAL_V2.md) e a [produção das três ults](ULTIMATES_V2.md) ampliam as assinaturas. A arquitetura por ID, seed e tempo prepara a futura autoridade host, sem afirmar nova integração online nem modificar o protocolo Godot/servidor. O diagnóstico inicial abaixo foi preservado como histórico da direção de produção.

## Diagnóstico original das ults e resposta de produção

O grimório já oferece três catástrofes, desbloqueadas após três eliminações, uma por partida por mago. `RitualController.TryStart` gera círculos a partir de adversários, spawns e estruturas, valida piso, evita sobreposição e aplica 1,8 s de aviso. `Tick` ativa a atmosfera e, em tempos escalonados, chama `SpellCombat.RitualImpact`. O estado de combate é separado das partículas. O controlador é local à partida Unity; não há sincronização de eventos novos no servidor Godot.

| Ult | Duração | Interação efetiva (preservada) | Problema antes do refinamento |
|---|---:|---|---|
| Chuva do Fim | 10 s | 8 marcas no máximo, raio 4; impacto 27 de dano com queda radial, queimadura, impulso, dano de estrutura 58 e terreno | O meteoro desenhado durante a fase ativa chega tarde para o primeiro alvo; céu e escala da trajetória ainda não transmitem a aproximação de um corpo distante. |
| Ruptura Astral | 11 s | 6 marcas no máximo, raio 4,8; gravidade global 0,46, impulsos ascendentes, dano 13 e estrutura 28/terreno | Levitação de fragmentos é visual; faltam horizonte que se dobra, progressão espacial, silhuetas e transição que justifiquem a gravidade alterada. |
| Era do Silêncio | 11 s | 7 marcas no máximo, raio 4,4; atrito global 0,36, dano 15, lentidão, geada local, estrutura 14 | A nevasca/aplicação de material existem; evolução da frente de congelamento, grandes formações cristalinas e degelo ainda não têm personalidade de catástrofe. |

Valores de dano antes de mitigação/cobertura e queda por distância; número de marcas é limite, não garantia (pisos reais e separação). O diagnóstico apontava o risco de um evento apagar o clima de uma ult. A solução implementada usa propriedade explícita da atmosfera, preempção após aceitação real da ult e limpeza por lease; a geada agora possui sua própria camada de mesh/MPBs, sem sobrescrever o material de combate. O clima e a aproximação do meteoro começam durante o aviso real, antes do dano. Consulte [Ults v2](ULTIMATES_V2.md).

### Direção das ults

O objetivo é uma sequência em escala de arena, com assinatura visual própria, não uma recompensa de dano indiscriminado.

- **Chuva do Fim:** clarão celeste distante → rasgo de fogo, rastros em arco durante o aviso real → corpos incandescentes com núcleo e cauda, escala crescente → onda de choque local, poeira e reação progressiva física. A primeira queda deve ter trajetória durante o aviso; os círculos permanecem legíveis. A queda apocalíptica no horizonte amplia a escala sem inventar área de atingimento. Linhas são telemetria dos impactos reais, não hitboxes novas.
- **Ruptura Astral:** estrelas reorganizam-se em eclipse, anéis gravitacionais atravessam o céu; colunas de poeira e fragmentos ascendem visivelmente quando a gravidade muda. Pulsos têm miolo/contorno próprios, a câmera não inverte involuntariamente, as ilhas de fundo podem parecer se reorientar sem alterar a malha física. Reentrada suave da gravidade e queda dos detritos cosméticos.
- **Era do Silêncio:** halo boreal e frente fria avança com direção, cantaria congela em ondas reconhecíveis, cristais emergem visualmente e neve ganha profundidade e contraluz. Mantém atrito e zonas reais; fogo remove a geada onde a regra se aplica. Degelo por rachaduras e dissipação.
- Uma futura catástrofe cômica pode trocar temporariamente o visual de todos os instrumentos por artefatos impossíveis, com animação de inspeção própria. A magia continua a ser conjurada e confirmada pelo mesmo sistema. Evitar imitação de armas reais, assets de jogos, interface, animações copiadas; o humor vem de uma ferramenta absurda com acabamento inesperadamente realista (bule cromado, relicário de bolso, brinquedo mágico, adaga cenográfica cerimonial), não de simular funcionamento de armamento.

## 18 eventos únicos — catálogo por arena

Eventos de mundo independem de eliminações. Devem parecer fenômenos locais, não mais três ults repetidas em todos os mapas. Cada evento tem três fases (anúncio, clímax, saída). Cenas distantes só têm apresentação; efeitos físicos usam a autoridade, aviso e terreno real. A tabela documenta a direção de produção e as assinaturas realizadas; detalhes de orçamento e testes estão nos relatórios por arena.

| Arena | Evento | Assinatura e interação proposta |
|---|---|---|
| Cidadela | Alinhamento do Arquivo Celeste | Instrumento astronômico e constelações se alinham; anéis monumentais atravessam nuvens, cristais pulsam em sequência; breve redução moderada de gravidade, anunciada. |
| Cidadela | Desfile dos Distritos Perdidos | Arquitetura suspensa gira como mapas de um planetário, fragmentos e trilhas de bronze; movimentação somente cenográfica, sem ponte falsa ou obstáculos extras. |
| Cidadela | Feira dos Relicários Impossíveis | Instrumentos dos magos recebem aparências absurdas, douradas ou realistas de ferramentas e adornos fictícios, inspeção expressiva; projéteis, alcance, recarga e dano continuam mágicos. |
| Ruínas Celestes | Maré de Nuvens | Frente de cúmulos sobe ao redor das ilhas, rios de nuvem e luz solar mudam suavemente; bordas e plataformas mantêm contraste durante passagem. |
| Ruínas Celestes | Cortejo dos Leviatãs de Nuvem | Formações gigantes com silhuetas orgânicas atravessam o horizonte, ocultam e revelam o sol; deslocamento lento, sombra ampla controlada, nunca collider ou criatura inimiga falsa. |
| Ruínas Celestes | Virada dos Ventos | Guinchos, bandeiras e cascatas respondem a um vendaval de cima para baixo; descida desacelerada temporariamente após aviso global, sem teletransportar plataformas nem mudar spawns. |
| Geleira | Aurora nas Fendas | Cortinas boreais volumétricas, reflexos frios no gelo e pulso de cristais; apresentação de luz direcional coerente, sem obscurecer chão. |
| Geleira | A Rachadura Antiga | Fraturas luminosas desenham fisicamente a superfície dos setores elegíveis e surgem lascas cenográficas; seguem a plataforma, desaparecem com o setor destruído, sem dano neutro novo. |
| Geleira | Sopro do Gigante Adormecido | Silhueta mineral do titã emerge no maciço distante; cristais/névoa descem em uma onda; aviso de breve redução de atrito, zonas de segurança claras. |
| Vulcão | Respiração do Caldeirão | Cratera inicia clarão, plume gigante e chuva de material incandescente distante; somente círculos reais anunciados podem atingir jogadores. |
| Vulcão | Cinzas de Obsidiana | Nuvem escura encobre fonte, brilho das fendas e canal de lava pulsa, sombra e cinzas atravessam cenário; contraste dos perigos não é removido. |
| Vulcão | Nascente Invertida | Lava e cinzas cenográficas fluem para o céu em colunas; gravidade visual invertida nos detritos, impulso físico moderado apenas se anunciado/validado. |
| Floresta | Floração Miraculosa | Flores de luz e esporos abrem dos troncos, raízes e copa em uma onda. Mantém o chão e as coberturas físicas; folhas dançam ao redor das conjurações. |
| Floresta | Caminhada da Mata | Silhuetas de árvores ancestrais animam-se na distância, copas oscilam, raízes cenográficas recuam. Não mover colliders nem fechar rotas durante combate. |
| Floresta | Carnaval dos Familiares | Chapéus/amuletos tornam-se adereços vegetais e fungos gigantes por alguns segundos, com foley próprio e expressões; animais e familiares conservam sua leitura. |
| Santuário | Marcha dos Sinos Fantasmas | Grandes sinos espectrais e sombras atravessam arcadas; ondas de luz percorrem obeliscos, aviso distinto das armadilhas reais. |
| Santuário | Ressonância dos Oito Altares | Sequência cromática dos oito elementos entre altares e céu, ecos nos pilares e cenário; se um altar real reagir, apenas por seu estado e regras normais, sem ativação silenciosa. |
| Santuário | Lua Espelhada | Miragem lunar e arquitetura celeste invertida; a lua original e a direção de sombra são preservadas, sem rotação forçada da câmera ou inversão de controles. |

## Fundação técnica e ordem de execução

1. Catálogo de eventos orientado a dados, IDs estáveis, arena, duração/fases, categoria (cosmético, modificador global, dano neutro explicitamente permitido), limites por qualidade e seeds persistentes. Começar com a autoridade local Unity; não fingir rede implementada. Uma partida atual dura até 180 s ou dez eliminações: primeiro anúncio por volta de 30–40 s, intervalo mínimo entre eventos, ordem sem repetição por seed; partidas curtas não precisam executar todos os três. O modo de revisão aciona eventos explicitamente pelo mesmo diretor, sem transformar debug em opção de gameplay.
2. Diretor por partida, estado `Idle/Warning/Active/Recovery`, no máximo um evento e uma transição. A ult tem prioridade; evento é suspenso/encerrado de forma determinística antes do início visual da ult, com regra explícita de reagendamento. Não consumir carga se uma transição rejeitar a ult. Não confundir `Time.time` com relógio de simulação. Replay/host podem emitir ID, seed, instante e parâmetros no futuro.
3. Camada de apresentação com ownership separado, sem alterar materiais compartilhados. Captura/restauração idempotente de céu, luz, fog, propriedades de material e objetos. Não restaurar HP/colliders destruídos por gameplay só para encerrar uma animação.
4. Modificadores globais em um único ponto de `TrainingSession`, composição documentada de gravidade/atrito e efeito em bots/local, mesmas regras por preset. Eventos cosméticos não alteram hitbox, velocidade de magia ou dano. Mapas com movimento e armadilhas usam seus componentes de autoridade; não adulterar a posição do piso visualmente.
5. Primeira entrega vertical: os três eventos nas Ruínas Celestes, simultaneamente prova de lifecycle, interação com ults, HUD discreto e capturas. Depois outras 15 experiências, usando módulos e sabores específicos em vez de multiplicar partículas sem orçamento. Refinar as três ults com a mesma disciplina.
6. Revisão automática: capturas de aviso/clímax/saída, perfil nos três níveis, retorno de céu/iluminação/gradação/MPBs, ausência de objetos órfãos; início/fim/pausa/ult/troca de arena/partida terminada, teste de determinismo e regras de dano; native driver e dispositivo explícitos. Para artefatos cômicos, inspeção e troca/restauração provadas em primeira pessoa e em terceira pessoa. Não aprovar só com Blender/conceito.

Este desenho amplia a identidade autoral e não altera o gate de fidelidade ou de desempenho já contratado.

## Primeiro checkpoint implementado

O catálogo habilitou os três eventos das Ruínas Celestes — [Maré, Leviatãs e Virada dos Ventos](LIVE_SKY_EVENTS.md). Diretor, arbitragem, HUD, áudio e pipeline nativo de seis fases foram introduzidos.

## Segundo checkpoint: Cidadela

[Arquivo Celeste, Desfile dos Distritos Perdidos e Feira dos Relicários Impossíveis](LIVE_CITADEL_EVENTS.md) ampliam o catálogo a seis acontecimentos em duas arenas. O arquivo transforma o panorama em carta noturna, o desfile move exclusivamente as dez ilhas decorativas e a feira troca as carcaças dos cajados, não a conjuração real. A inspeção original por I / D-pad acima é cancelável. Este foi o checkpoint intermediário (6/18).


## Terceiro checkpoint: catálogo completo e ults ampliadas

Os doze novos fenômenos das quatro arenas estão no catálogo e no diretor, totalizando **18**. A Feira ganhou duas famílias de quatro carcaças distintas, clássica e moderna, com inspeção própria e empunhadura preservada. As três ults têm antecipação, clímax e recuperação atmosféricos, mantendo as regras de dano e modificadores originais. [Fenômenos](WORLD_PHENOMENA.md) · [Relicários v2](FESTIVAL_V2.md) · [Ults](ULTIMATES_V2.md) · [Índice de evidência nativa](PHENOMENA_VALIDATION.md).
