# Brawl Arcano — estudo de combate e rituais


## Problema e proposta
O jogo é um duelo FPS em arenas com ring-out, portanto HP não é o único recurso: posição, controle, cobertura, altura e mana importam. Uma magia de 5 de dano que tira alguém da ilha pode valer mais que uma de 25. A versão anterior deixava alternar recargas independentes sem recuperação global, todos os debuffs de lentidão usavam o mesmo multiplicador na prática, pellets somavam impulso, raios podiam atravessar a cobertura entre amostras e a atribuição da queimadura podia mudar por um ataque de outro jogador.

**Escolha recomendada:** manter as oito famílias sempre presentes (uma escolha em cada linha), em vez de reduzir o jogador a um baralho de apenas 3–4 elementos ou apresentar 24 teclas. Três variações por família dão 3⁸ = 6.561 combinações, mas só oito decisões, nenhuma árvore de talentos ou vantagem permanente. O jogador não precisa decorar tudo: Duelista / Guardião / Tempestade equipam uma receita completa em um clique, e cada opção pode ser ajustada independentemente. O painel de inspeção mostra função, custo, recarga, dano ou utilidade e contrajogo. A escolha do Ritual é independente e também muda no lobby antes da partida; não há troca de feitiço equipada durante a luta.

| Receita | Para quem | Custo de oportunidade |
|---|---|---|
| Duelista | Aprender pressão, condução água → raio, fogo e gelo; cura e salto de resgate | Menos proteção instantânea da posição |
| Guardião | Dominar rotas com muro e poça, demolição, terremoto, barreira, raio de longo alcance | Menos dano explosivo imediato; cooldowns longos |
| Tempestade | Agressão próxima, leques, repulsão, tornado e lança de longo alcance | Sem cura/barreira nem salto de resgate |

### Regras fundamentais
- 100 PV, 100 mana, regeneração 12/s (antes 14/s); recuperação global de 0,34 s além da recarga individual. Evita despejar os oito slots na mesma fração de segundo. O cliente prevê a recarga e recebe correção se o servidor recusar.
- Cada pellet causa seu dano, mas só o primeiro por alvo do mesmo leque aplica reação/impulso. A repetição de impulsos em 0,4 s tem 40% do valor; barreira reduz impulso hostil em 35%. Crystal bursts originais continuam sendo hazards de todos.
- Atordoamento/congelamento não se encadeiam indefinidamente: após cessar, há 1,45 s de imunidade a novo hard CC. Lentidões usam intensidade real por efeito, a mais forte prevalece; não se multiplicam. Nenhuma resistência secreta por tipo de personagem.
- Projéteis testam o primeiro contato ao longo da trajetória, inclusive cobertura. Detonações e novas respeitam parede entre centro e inimigo. Terremoto só funciona no chão e não alcança quem saltou acima do seu plano. Lobs têm marca de chegada aproximada; estruturas podem interceptá-los antes.
- A Muralha de Gelo é colocada a 2,5–12 m, em piso válido e estático (sem sobrepor usuário, mago, estrutura ou beira). 52 PV, 6 s, uma ativa por jogador, bloqueia os dois times. Dano estrutural de fogo ×1,8, rocha ×1,35 e gelo ×0,35. Não custa mana/recarga se posição inválida.

### Reações verificadas (sem tabela arbitrária de vantagens)
1. **Fogo → queimadura:** dano por segundo não soma; tem dono correto. Água extingue e molha por 3 s. Fogo em molhado seca, gera vapor e reduz a potência da próxima queima a 45%.
2. **Água → molhado:** condutor de raio e catalisador de gelo. Maré molha também os aliados (apaga sua queima), mas só atrasa os rivais.
3. **Raio em molhado:** consome molhado, +5 PV de dano; breve atordoamento, não paralisia permanente.
4. **Gelo em molhado:** consome molhado, até 0,65 s de congelamento dentro da imunidade de controle. Gelo apagando fogo tem lentidão fraca/curta; fogo remove congelamento/geada, mas não o peso gravitacional.
5. **Terra:** alto impacto estrutural, cobertura e trajetória; o jogador pode esquivar/jump, em vez de precisar equipar obrigatoriamente um elemento.
6. **Gravidade:** puxa e organiza o espaço. Salto do Vento rompe lentidão e facilita sair de poços, dash também é escape. Repulsão é forte perto da borda, mas não causa grande dano.
7. **Vento:** deslocamento e resgate, pouco HP bruto. Cobertura e distância importam.
8. **Luz:** assistência e tempo. Cura limpa fogo, água, lentidão e gelo; barreira protege mas não é invulnerabilidade. Lança troca utilidade defensiva por precisão.

## Matriz das 24 escolhas
Números abaixo são de produção. Impacto = direto (sem queda, cura, escudo, splash, dano estrutural, reações ou DoT posterior). Cada papel tem ao menos uma resposta disponível por posicionamento ou por magia.

| Feitiço | Função | Mana / recarga | Impacto | Contrajogo |
|---|---|---:|---:|---|
| Bola de Fogo | Pressão | 16 / 0.85s | 12 + até 9 fogo | Água apaga; abrigo bloqueia. |
| Meteoro | Cerco | 36 / 5s | 25 + até 12 fogo | Saia da marca. Água apaga o fogo. |
| Leque de Chamas | Curto alcance | 19 / 1.3s | 6 × 3 + até 6 fogo | Recue; água extingue a queima. |
| Jato d'Água | Deslocamento | 16 / 1.1s | 7 | Muralha ou abrigo; barreira amortece. |
| Onda | Controle em linha | 29 / 4s | 7 | Salte para o lado; abrigo sólido. |
| Maré | Preparação | 23 / 5s | 4 | Saia da poça; fogo seca o alvo. |
| Raio | Precisão | 24 / 1.8s | 17 | Paredes bloqueiam; não fique molhado. |
| Tempestade | Negar espaço | 32 / 6.5s | 0 + 10/s na zona | Abandone o círculo; barreira reduz. |
| Faíscas | Dispersão | 21 / 1.5s | 5 × 3 | Abrigo e distância; evite água. |
| Rocha | Demolição | 24 / 1.5s | 20 | Desvie da trajetória; terreno elevado. |
| Terremoto | Defesa próxima | 30 / 5s | 16 | Pule antes do pulso; mantenha distância. |
| Estilhaços | Explosão curta | 23 / 1.6s | 5 × 5 | Fique fora do leque; ataque à distância. |
| Estalactite | Contenção | 14 / 0.95s | 10 | Fogo remove a geada; dash escapa. |
| Nova Gélida | Defesa próxima | 27 / 5s | 10 | Não se aproxime; fogo descongela. |
| Muralha de Gelo | Cobertura | 28 / 8s | muro 52 PV | Fogo derrete; rocha quebra; contorne. |
| Poço Gravitacional | Agrupar | 32 / 6s | 4 + 5/s na zona | Salto do Vento ou dash para fora. |
| Repulsão | Ring-out | 29 / 5.5s | 5 | Não lute na beirada; use barreira. |
| Esfera Densa | Peso | 25 / 2.8s | 17 | Evite o arco; saia do impacto. |
| Tornado | Ring-out | 20 / 1.8s | 5 | Paredes e distância; barreira amortece. |
| Rajada | Espaçamento | 12 / 0.9s | 3 | Abrigo; mantenha distância das bordas. |
| Salto do Vento | Mobilidade | 23 / 5s | mobilidade | Raio interrompe antes do salto; mire na chegada. |
| Cura | Sustento | 36 / 9s | cura 24 | Pressione depois da cura; separe os aliados. |
| Lança de Luz | Precisão | 20 / 1.25s | 16 | Abrigo, esquiva lateral ou barreira. |
| Barreira | Proteção | 33 / 10s | escudo 45% | Espere o brilho sumir; controle o espaço. |

## Sensibilidade quantitativa, não falsa taxa de vitória
`python3 tools/combat_study.py` gera CSV por feitiço e comparação dos três grimórios em 12 s, 320 amostras determinísticas por distância. Usa a mana, regeneração, recuperação global, cooldowns e dano do JSON, simula contatos com hipóteses explícitas de distância, velocidade, raio e leques, não soma queimaduras. A média de **dano bruto potencial** (pode exceder 100 PV porque não considera morte) obtida nesta revisão:

| Receita | 4 m | 12 m | 27 m |
|---|---:|---:|---:|
| Duelista | 147,1 | 132,5 | 113,2 |
| Guardião | 108,4 | 91,6 | 86,8 |
| Tempestade | 183,9 | 123,9 | 106,2 |

Este ensaio deliberadamente não recompensa paredes, cura, proteção, geada, controle, deslocamento de borda, reação elemental ou resposta do adversário. Isso permite detectar especializações (Tempestade próximo; Duelista consistente; Guardião sacrifica dano por sobrevivência e território), não declarar que a maior média vence. A primeira receita Guardião testada não tinha ataque a 27 m; foi revisada para usar Raio, conservando a muralha, barreira e outras ferramentas defensivas. Ajustes posteriores exigem telemetria humana: taxa por feitiço **quando equipado**, dano/abate/ring-out e uso defensivo por arena, TTK mediano, tempo sem ação, dano/impacto gasto por mana, mortes após ultimate e abandono. Meta inicial de playtest: confrontos sem eliminação instantânea, 4–12 s de duelo ativo quando ambos se expõem, nenhuma variante dominando o slot em todos os mapas; comparar 2v2/FFA separadamente.

## Rituais de ruptura — três ultimates
Três abates de inimigos (incluindo ring-outs creditados) na mesma partida competitiva carregam o Ritual. Progresso persiste na morte; não conta aquecimento, abate de aliado, suicídio ou abates da própria ultimate. **R**, uma ativação por jogador por partida, sem empilhamento de catástrofes, apenas vivo e não atordoado. Início com 1,8 s de anúncio/círculos visíveis autoritativos, não dano global surpresa. A escolha tem impacto visual e mecânico real, mas não encerra automaticamente a partida nem garante um abate.

| Ritual | Apresentação | Gameplay durante atividade | Contrajogo |
|---|---|---|---|
| Chuva do Fim (10 s) | Céu de cinzas carmesim, veios laranja, meteoros incandescentes descendentes, marcas de cratera, partículas e rumble | Até 8 impactos escalonados (raio 4 m, 27 PV no centro + até 6 de fogo); 58 dano estrutural. Impulso pequeno e cobertura real | Sair da marca antes do impacto, abrigar-se, água apaga fogo |
| Ruptura Astral (11 s) | Eclipse violeta gigantesco, órbitas, detritos ascendentes, chão com energia radial | Gravidade de todos ×0,46, até 6 pulsos de 13 PV e lançamento vertical; 28 dano estrutural. O mapa não gira fisicamente; é a física de movimento que muda para o servidor e clientes | Todos têm saltos mais longos; evitar pulsos, controlar aterrissagem e cobertura |
| Era do Silêncio (11 s) | Nevasca e aurora, superfície inteira coberta por geada facetada (segue pisos móveis), áreas congeladas legíveis | Aderência global ×0,36, até 7 pulsos de 15 PV, lentidão e placas de gelo temporárias de 3,1 s; 14 dano estrutural. Fogo derrete placas e limpa geada | Frear cedo, evitar círculos, derreter geada, sair das placas |

Máximo de um ritual da arena por vez. O servidor sincroniza tipo, origem, relógio de início/fim, marcas de impacto, multiplicadores e paredes; bots respeitam marcas e zonas. O clima afeta a arena inteira, mas os impactos evitam o conjurador e seus aliados. A atmosfera e os multiplicadores retornam ao perfil original no fim/sair/trocar mapa. Cada mapa começa/restaura o próprio céu, sem filtro global que suprima sua identidade. O jogo continua marcando eliminação e vitória normalmente.

## Direção de impacto e validação
As variantes usam silhuetas próprias (meteorito rochoso com chamas, leque fino, crista de onda, gota, faíscas, nuvem de raio, lascas, terremoto, pulso de gelo, muro facetado, esfera densa com aros, repulsão, rajada horizontal, salto com vórtice) sobre as oito famílias já originais. Cura e barreira preservam aura distinta. Cada fase tem escala e duração legíveis; tremor e áudio de oito timbres, mais três assinaturas dos rituais, mantêm a leitura da mira. Sem dependência de packs restritos.

- `npm --prefix server test`: regras determinísticas, smoke FFA/2v2, teste com 2 clientes Colyseus reais que constrói/bloqueia/destroi muro, conquista três ring-outs e ativa Ruptura Astral sincronizada.
- `python3 tools/art_pipeline/pipeline.py check-game`: regressões existentes + teste de todos os três climas em todas as seis arenas, restauração de céu/luz, colisão, marcas, perfis de presets, counters e remoção de muros.
- capturas do player Unity (`tools/unity_pipeline`) captura o renderer real usando os elementos que a produção renderiza a partir do estado (preview visual offline, não match manipulado).
