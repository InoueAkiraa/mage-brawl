# Anomalias de Caos — Curto-circuito da Realidade

> Registro histórico da primeira vertical; o catálogo e a seleção posteriores estão em [CHAOS_EXPANSION.md](CHAOS_EXPANSION.md).

## Uma surpresa dentro do duelo normal

O seletor **ANOMALIAS DE CAOS** do grimório é uma opção do duelo existente, desativada por padrão. Não é uma fila, mapa, modo ou partida separados. Com a opção desligada, continuam elegíveis somente os três eventos próprios da arena; com ela ligada, a agenda determinística pode acrescentar uma anomalia global. O limite de tempo e uma ult aceita podem impedir o acontecimento: ele não é garantido em toda partida.

A primeira assinatura global, **Curto-circuito da Realidade**, tem 3,5 s de aviso, 18 s ativos e 3,5 s de recuperação. Apenas durante a fase ativa, dois magos recebem o Projetor do Paradoxo e outros dois a Lâmina do Horizonte Partido, com ordem determinada pela seed. O conjunto normal de oito magias permanece intacto e não pode ser conjurado durante essa fase; em recuperação volta a funcionar. A opção não modifica o protocolo nem pressupõe implementação multiplayer.

- **Projetor do Paradoxo:** instrumento industrial fictício, com ótica prismática aberta e materiais trabalhados de polímero, aço, esmalte e cromado. A ação de pulso ótico tem alcance virtual maior; feedback ciano geométrico.
- **Lâmina do Horizonte Partido:** objeto impossível formado por matéria facetada suspensa, com guarda de metal usinado. A ação curta de crescente ótico tem contato distinto e feedback magenta.
- **Mouse esquerdo:** ação temporária. **I** / D-pad acima: inspeção original, de aproximadamente 2,05 s ou 2,25 s, dependendo do equipamento. A ação confirmada, o dash, a morte ou a mudança de fase cancelam o gesto.
- O HUD apresenta o nome do objeto, a própria carga e disponibilidade de ação. Os slots de magia ficam ocultos durante a fase ativa e reaparecem com a ordem e os timers originais na recuperação. Mana, vida, estado elemental, pontuação, temporizadores normais e ult permanecem reais.

O acabamento industrial contrasta deliberadamente com o universo arcano. Não reproduz armas reais, mecanismos, procedimentos, animações ou conteúdo proprietário de outro jogo. Os equipamentos são modelos virtuais fictícios; suas ações de jogo utilizam regras abstratas.

## Autoridade, contrajogo e recursos

A classe `ChaosCombat` é o adaptador temporário do combate local. Sua carga particular regenera no relógio de simulação, não no frame rate; não altera a mana, os custos ou o cooldown das magias. A fase ativa, identidade do ator, vida, stun, intervalo de ação e carga são verificados antes de autorizar o contato. O dano usa a autoridade já existente (incluindo cobertura e escudos), e não um collider cosmético ou raios derivados da animação. O elemento neutro não cria reações elementais. Bots usam o mesmo adaptador e só tentam a ação quando estão dentro do alcance virtual.

O projetor e a lâmina têm custos, tempos, alcances e danos distintos, com a vantagem de distância de um e de impacto próximo do outro. São parâmetros de jogo sujeitos a playtesting, não uma afirmação de equilíbrio competitivo final. Gravidade, atrito e colisores das seis arenas não mudam por esta anomalia. A ult mantém precedência: uma tentativa rejeitada não interrompe o efeito; uma ult aceita termina o evento e devolve a conjuração normal.

A apresentação usa duas malhas procedurais originais, compartilhadas entre quatro magos no mundo e a instância local de primeira pessoa. Alinha-se à mão e ao mesmo cristal do familiar. Inspirações de material são PBR industriais, não modelos operacionais. A malha permanente e seus flags visuais são restaurados na saída. Ragdolls não conservam malhas temporárias já descartadas pelo evento. Os sons eletrônicos curtos são síntese autoral, executada apenas durante o evento, usando o pool de vozes existente; não são gravações de armas. Os efeitos, carga e cues são encerrados em recuperação, preempção, fim do duelo, lobby ou destruição da sessão. A limpeza da anomalia não cura os atores nem reverte dano real.

## Novas assinaturas em desenvolvimento

A opção foi desenhada para que o equipamento seja apenas uma das surpresas. Nesta vertical inicial, a atribuição é fixa pela seed; o pedido seguinte de troca entre os dois equipamentos e acabamento contemporâneo menos alienígena será implementado e validado na próxima passagem. Ela também acrescentará **Grimório Embaralhado** (ordem temporariamente permutada, mesmo conjunto e cooldowns) e **Troca de Destinos** (troca de posições por pares, condicionada à segurança física real). Essas duas propostas não são declaradas implementadas neste checkpoint; recebem seus próprios gates, telegráficos, orçamentos e capturas reais.

A pesquisa de arte externa prioriza licença de redistribuição comercial, proveniência e qualidade, sem réplicas de armas reais. O [Blaster Kit de Kenney](https://kenney.nl/assets/blaster-kit) e o [Sci-Fi Gun Pack de Quaternius](https://quaternius.com/packs/scifigun.html) são CC0, mas seus modelos de acabamento predominantemente estilizado não são uma melhoria automática. O [Alien Charge Blaster, de piacenti](https://opengameart.org/content/alien-charge-blaster), candidato ficcional de autoria humana, tem licença CC-BY 3.0 e requer atribuição e adaptação do material/pivot; foi baixado e inspecionado em Blender, mas permanece reservado apenas a uma eventual anomalia alienígena, não a estética contemporânea principal. Outros candidatos industriais não satisfizeram conjuntamente silhueta ficcional, aparência, acesso público e redistribuição verificável. A próxima passagem refinará a peça autoral em grafite/metal/ótica, sem copiar objeto ou animação proprietária. Um novo asset só entra após integração, verificação de licença e captura.

## Evidência nativa da vertical inicial

A matriz do mesmo executável percorreu **36 pares arena/equipamento/preset** (6 × 2 × 3) sem falha, com 396 PNGs distintos de antes, aviso, clímax, visão do mundo, inspeção, ataque, recuperação e retorno. O ensaio confirma dano de 13 e 23 pontos de HP respectivamente no alvo virtual controlado, cancelamento da inspeção, mesmos colliders, mana e cooldowns canônicos inalterados e uma conjuração real aceita depois da restauração.

![Opção desligada e ligada no grimório real](media/chaos-lobby.webp)

| Arena | Fases Alto, duas variantes | Perfis do projetor: ação/inspeção | Perfis da lâmina: ação/inspeção |
|---|---|---|---|
| Cidadela | [Galeria](media/chaos-island.webp) | [Alto/Médio/Batata](media/chaos-island-emitter-profiles.webp) | [Alto/Médio/Batata](media/chaos-island-blade-profiles.webp) |
| Ruínas Celestes | [Galeria](media/chaos-sky.webp) | [Alto/Médio/Batata](media/chaos-sky-emitter-profiles.webp) | [Alto/Médio/Batata](media/chaos-sky-blade-profiles.webp) |
| Floresta | [Galeria](media/chaos-forest.webp) | [Alto/Médio/Batata](media/chaos-forest-emitter-profiles.webp) | [Alto/Médio/Batata](media/chaos-forest-blade-profiles.webp) |
| Geleira | [Galeria](media/chaos-glacier.webp) | [Alto/Médio/Batata](media/chaos-glacier-emitter-profiles.webp) | [Alto/Médio/Batata](media/chaos-glacier-blade-profiles.webp) |
| Vulcão | [Galeria](media/chaos-volcano.webp) | [Alto/Médio/Batata](media/chaos-volcano-emitter-profiles.webp) | [Alto/Médio/Batata](media/chaos-volcano-blade-profiles.webp) |
| Santuário | [Galeria](media/chaos-traps.webp) | [Alto/Médio/Batata](media/chaos-traps-emitter-profiles.webp) | [Alto/Médio/Batata](media/chaos-traps-blade-profiles.webp) |

### Medições pareadas

Amostra curta de 8 frames por fase, 960×540, OpenGL Core em llvmpipe. Os números são tempos/memória do player neste host de software, não FPS em GPU física. Para cada linha, dados do Projetor (P) e da Lâmina (L). Memória usada mediana do Unity, não VRAM física.

| Arena / preset | P: mediana ms antes → ativo | L: mediana ms antes → ativo | P/L draws antes → ativo | P/L memória usada MiB antes → ativo |
|---|---:|---:|---:|---:|
| Cidadela · Alto | 353.4 → 351.1 | 353.7 → 341.1 | 6262 → 6233 / 6262 → 6233 | 325.3 → 327.4 / 324.8 → 327.0 |
| Cidadela · Médio | 278.7 → 282.7 | 292.5 → 280.0 | 5924 → 5906 / 5924 → 5906 | 325.3 → 327.4 / 325.2 → 328.2 |
| Cidadela · Batata | 163.1 → 156.8 | 147.8 → 157.2 | 3008 → 2988 / 3007 → 2987 | 323.8 → 326.1 / 323.8 → 325.8 |
| Ruínas Celestes · Alto | 205.5 → 200.1 | 219.4 → 195.2 | 2505 → 2493 / 2505 → 2493 | 316.2 → 317.9 / 316.0 → 317.0 |
| Ruínas Celestes · Médio | 164.0 → 175.5 | 172.8 → 153.4 | 2392 → 2374 / 2392 → 2374 | 316.6 → 318.8 / 316.7 → 318.4 |
| Ruínas Celestes · Batata | 103.0 → 96.1 | 105.3 → 98.5 | 1151 → 1135 / 1151 → 1135 | 315.7 → 317.4 / 316.1 → 317.8 |
| Floresta · Alto | 382.6 → 376.5 | 375.8 → 390.8 | 5599 → 5587 / 5599 → 5587 | 313.2 → 314.8 / 312.6 → 313.9 |
| Floresta · Médio | 297.0 → 294.8 | 305.3 → 310.1 | 4740 → 4724 / 4740 → 4724 | 312.6 → 314.2 / 312.1 → 313.5 |
| Floresta · Batata | 154.7 → 171.7 | 168.3 → 183.7 | 2232 → 2214 / 2232 → 2214 | 310.6 → 312.3 / 310.6 → 311.9 |
| Geleira · Alto | 231.0 → 215.0 | 220.8 → 224.1 | 3459 → 3431 / 3459 → 3431 | 316.0 → 317.5 / 315.8 → 317.7 |
| Geleira · Médio | 176.2 → 184.9 | 188.0 → 181.9 | 3403 → 3371 / 3403 → 3371 | 316.0 → 317.6 / 316.6 → 318.6 |
| Geleira · Batata | 110.2 → 106.9 | 121.9 → 95.6 | 1729 → 1709 / 1729 → 1709 | 315.5 → 317.4 / 315.5 → 316.4 |
| Vulcão · Alto | 228.8 → 196.0 | 204.6 → 192.2 | 2120 → 2078 / 2120 → 2092 | 313.3 → 315.2 / 313.2 → 314.2 |
| Vulcão · Médio | 170.4 → 168.8 | 185.3 → 168.6 | 1995 → 1953 / 1994 → 1967 | 313.9 → 315.9 / 313.8 → 315.5 |
| Vulcão · Batata | 115.8 → 101.7 | 110.8 → 108.0 | 1208 → 1172 / 1208 → 1186 | 313.0 → 314.7 / 312.9 → 315.0 |
| Santuário · Alto | 195.4 → 208.9 | 226.3 → 203.7 | 1970 → 1934 / 1970 → 1948 | 294.3 → 295.2 / 295.3 → 296.3 |
| Santuário · Médio | 191.7 → 163.9 | 178.9 → 179.1 | 1892 → 1856 / 1892 → 1870 | 295.6 → 297.0 / 295.5 → 297.0 |
| Santuário · Batata | 113.7 → 113.6 | 120.9 → 109.4 | 1135 → 1103 / 1135 → 1117 | 294.8 → 296.6 / 295.3 → 296.3 |

Duas malhas somam 15,564 triângulos únicos e cinco representações em cada evento: quatro no mundo e a local. Build Linux release LZ4HC: 356,121,911 bytes. SHA-256 combinado: `ae699fe0bd3923f2a86b74f76c8109636c07a50870a6200e7019e021f2df62f5`. Sem dispositivo físico de áudio neste executor; os cues foram gerados/limpos, mas não houve avaliação auditiva.

Ressalva do ensaio inicial: o HUD de alguns frames de ataque mostra a carga anterior porque a captura congela a sessão e ainda não atualiza o HUD após o contato. O estado real de gasto/cooldown foi testado em PlayMode e a atualização normal ocorre em LateUpdate. O próximo ensaio de seleção corrigirá o frame de captura e registrará os valores de carga antes/depois.

[JSON de revisão nativa](chaos-anomaly-report.json) · [Contexto ambiental e build](CONTEXT_REFINEMENT.md).
