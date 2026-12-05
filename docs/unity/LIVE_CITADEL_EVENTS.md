# Cidadela — cartas de estrelas, ilhas em movimento e relíquias impossíveis

Segunda vertical do sistema de [eventos ao vivo](LIVE_EVENTS_DESIGN.md), que soma seis eventos jogáveis em duas arenas. Não depende de eliminações e não substitui ults ou armadilhas. As referências são o observatório e os distritos orbitais autorais da própria Cidadela.

## O que acontece

| Evento | Aviso | Clímax | Retorno | Efeito real |
|---|---:|---:|---:|---|
| Alinhamento do Arquivo Celeste | 3,8 s | 13 s | 4 s | Gravidade global 0,86 |
| Desfile dos Distritos Perdidos | 3,5 s | 14 s | 4 s | Dez distritos cenográficos giram ao redor da arena |
| Feira dos Relicários Impossíveis | 3,2 s | 15 s | 3,4 s | Quatro carcaças alternativas; inspeção opcional |

**Arquivo Celeste.** O céu diurno se transforma em uma carta de estrelas índigo, mantendo uma abertura na direção da fonte solar da arena; a intensidade solar diminui sem girar. Três armilas monumentais preenchidas por gravações e quatro placas de constelações giram em diferentes planos, o instrumento do observatório acelera e brilha. A própria gravidade dos magos é reduzida moderadamente depois de um aviso; não há dano extra nem plataforma movida. Um instrumento destruído não reaparece durante o evento.

**Desfile dos Distritos Perdidos.** Dez ilhas arquitetônicas realmente percorrem órbitas em torno da Cidadela, com rastros de bronze/ciano, oscilação vertical e inclinação temporária. Apenas raízes de cenografia com zero colliders são elegíveis, a partir de poses salvas. A malha de combate, pilares já danificados e suas colisões não se movem. A recuperação retorna exatamente posição, rotação e escala de cada raiz, portanto não se acumulam erros a cada desfile.

**Feira.** Os magos continuam conjurando as mesmas magias com os mesmos cristais, e o cajado muda para um utensílio impossível — bule do oráculo de porcelana, sino do riso de bronze, lamparina do caos ou ampulheta desastrada. Quatro malhas autorais com seis submateriais, criadas por lofts/círculos e modelagem paramétrica, compartilham o ponto de empunhadura e cristal. A seed determina as quatro variantes distintas em partida. Mãos, dedos, manga, foco, recarga, dano e alcance permanecem. Modelos fictícios e sem novo collider ou mecânica de arma. **I / D-pad acima** inspeciona o utensílio por 1,45 s; é um gesto de câmera/pose do viewmodel, não trava o controle nem muda a mira. Conjuração realmente aceita, dash, respawn e retorno do evento interrompem o gesto. As carcaças e flags de renderização originais reaparecem sem duplicatas.

Cada evento tem cue e acento de clímax sintetizados originalmente, selo de regra e contagem de fase no HUD. Não há áudio externo novo; escuta final depende de dispositivo de áudio real.

## Técnica e orçamento

- Catálogo estende apenas a arena `island` com três IDs estáveis. As regras e propriedade de atmosfera são as mesmas da primeira vertical: agenda determinística por seed, tempo de simulação, aviso, clímax, retorno, prioridade da ult aceita e restauração na saída. Nenhuma alteração de protocolo.
- A carta celeste usa uma função HLSL compartilhada pelo panorama e pela reconstrução por profundidade do passe de atmosfera, com envelope **zero** fora do evento. Não gira o panorama nem desloca a fonte de luz. Anéis e trilhas são malhas translúcidas com teste de profundidade e sem sombras adicionais. Transformações do observatório respeitam estágio de destruição.
- Limites Alto/Médio/Batata: 7/5/4 inscrições do Arquivo e 10/8/5 rastros do Desfile. Todas as dez ilhas se movem em todos os níveis, todas as quatro relíquias aparecem nos três níveis (uma quinta apresentação é o viewmodel local). Cada forma é criada uma vez durante o evento e compartilhada onde necessário. O Arquivo soma 8.496 triângulos de malhas únicas; o Desfile, 1.584 (instanciados em vários rastros); a Feira, 39.136 nas quatro formas, utilizadas por cinco apresentações. Nenhum novo render target.
- O diretor mantém a propriedade de estado; uma ult recusada não encerra a Feira. A ult realmente aceita restaura os renderizadores e cancela a inspeção antes de iniciar seu próprio clima. Nenhum evento restaura HP, colisões ou terreno destruído.

## Como reproduzir

```sh
python tools/unity_pipeline/dev.py build --reuse-prepared --fast-build
python tools/unity_pipeline/review_live_events.py capture --arena island --quality high --work art-review/art-next/live-citadel/pilot --player unity/Builds/Iteration/BrawlArcano.x86_64 --width 1024 --height 576 --frames 12 --glcore
# Release, três perfis:
python tools/unity_pipeline/dev.py build --reuse-prepared
python tools/unity_pipeline/review_live_events.py capture --arena island --glcore --frames 30
python tools/unity_pipeline/review_live_events.py report --arena island
```

A revisão registra seis fases por combinação, e para a Feira três imagens extras (a pose de inspeção e duas vistas de outros artefatos, além da vista ampla usada como a terceira relíquia de mundo); o PNG da vista ampla também entra na galeria de relíquias. A ferramenta exige igualdade dos seis prefabs de arena com a inspeção anterior, contadores nativos e restauração.

## Revisão nativa e custo

Player Linux release LZ4HC (Unity 6000.3.30f1), OpenGL Core/llvmpipe, 1280×720, 30 frames medidos antes e 30 durante o clímax por combinação. Nove reviews, 54 capturas de fase e nove vistas adicionais de inspeção/artefatos (63 imagens únicas). Todos confirmaram retorno completo, direção luminosa preservada e mesmo número de colisores. A inspeção da geometria e fingerprints de **todos os seis prefabs de arena** permaneceu idêntica ao checkpoint anterior.

| Evento | Perfil | Objetos de evento | Draw calls antes → ativo | Frame mediano de software (ms) antes → ativo | RT ativo (MiB) | Memória utilizada ativa (MiB) |
|---|---|---:|---:|---:|---:|---:|
| Arquivo Celeste | Alto | 7 | 6.166 → 6.170 | 471.3 → 440.6 | 51.78 | 325.59 |
| Arquivo Celeste | Médio | 5 | 5.828 → 5.831 | 337.6 → 348.1 | 31.15 | 325.64 |
| Arquivo Celeste | Batata | 4 | 2.943 → 2.946 | 199.3 → 195.9 | 11.97 | 324.06 |
| Desfile dos Distritos Perdidos | Alto | 10 | 6.166 → 6.165 | 426.3 → 445.9 | 51.78 | 324.57 |
| Desfile dos Distritos Perdidos | Médio | 8 | 5.828 → 5.827 | 346.2 → 349.5 | 31.15 | 325.26 |
| Desfile dos Distritos Perdidos | Batata | 5 | 2.943 → 2.943 | 204.1 → 197.7 | 11.97 | 324.17 |
| Feira dos Relicários Impossíveis | Alto | 5 | 6.166 → 6.077 | 433.2 → 427.0 | 51.78 | 325.75 |
| Feira dos Relicários Impossíveis | Médio | 5 | 5.828 → 5.744 | 353.2 → 353.2 | 31.15 | 326.92 |
| Feira dos Relicários Impossíveis | Batata | 5 | 2.943 → 2.901 | 195.5 → 191.7 | 11.97 | 325.66 |

A comparação é de uma câmera fixa antes/ativo, não do pior caso da partida. O custo varia conforme visibilidade e substituição das carcaças; o menor número de draws na Feira não prova ganho de FPS em hardware físico. A assinatura artística permanece no Batata (carta noturna, ilhas realmente movidas, utensílios e inspeção). O driver llvmpipe é software: **não é benchmark de GPU física**, e a meta de desempenho real permanece aberta.

**59 testes Unity aprovados** (19 EditMode + 40 PlayMode), 305 asserções Core e sintaxe de 97 arquivos. Os testes verificam movimento apenas de cenografia, gravidade real, mudança de qualidade durante o evento, fonte luminosa, dano anterior preservado, cristal/mão, conjuração e cancelamento de inspeção pelo próprio cast, respawn, rejeição/aceitação de ult e restauração integral. A primeira execução detectou uma referência de teste incorreta: comparava colisores antes de um dano deliberado ao observatório. A prova corrigida compara a pose física na entrada de cada evento; a segunda execução aprovou os 40 PlayMode, sem alteração na regra de runtime.

Build release **355.901.127 bytes**, ante 355.833.846 (+67.281 bytes, aproximadamente 66 KiB). Sem banco novo de texturas ou dependências, 624 assets revisados.

![Antes, clímax e vista ampla no executável](media/live-island-comparison.webp)

![Fases de cada evento, incluindo retorno](media/live-island-phases.webp)

![Alto, Médio e Batata](media/live-island-profiles.webp)

![Primeira pessoa e os quatro utensílios durante a Feira](media/live-island-festival-artifacts.webp)

[Arquivo em vista ampla](media/live-citadel_alignment-wide.webp) · [Desfile em vista ampla](media/live-citadel_parade-wide.webp) · [Feira em primeira pessoa](media/live-citadel_festival-active.webp) · [Relatório nativo](live-island-report.json).

Próximos gates: 12 eventos de Geleira, Vulcão, Floresta e Santuário, aprofundar as três ults e validar o conjunto em GPU física. Esta entrega não afirma equivalência multiplayer online.
