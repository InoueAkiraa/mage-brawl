# Grimório físico e instrumentos arcanos — checkpoint

**Checkpoint validado transversalmente nas seis arenas; por solicitação do colaborador, a execução foi encerrada após oito das doze rotas do grimório.** Este documento apresenta somente provas do player com a correção compacta, não mistura medições do executável anterior.

A preparação usa um livro renderizado pela própria Unity: capa de couro escuro, ferragens e encadernação, margem e volume do papel e uma folha de duas faces que se curva em torno da lombada. Não é uma imagem de um livro. Os controles nativos são projetados nos retângulos seguros das páginas físicas; a interface mantém nitidez e desabilita interação durante a virada. Os novos ornamentos vetoriais autorais usam bronze, tinta, entalhes e pigmentos elementais.

- **Duelo:** seis arenas, códices, resumo de oito elementos e ritual, entrar no treino.
- **Magias:** 24 opções, uma por elemento, com custo, recarga, dano e contrajogo reais.
- **Rituais:** três catástrofes, condição, duração e efeitos.
- **Ajustes:** Batata/Médio/Alto persistentes, anomalias opcionais e manual de controles.
- Mouse, PageUp/PageDown, setas e Tab/Shift+Tab para navegação. G durante combate abre pausa; o treino não é congelado e os controles do painel não conjuram.
- No combate, vida, mana, estado elemental, oito selos, recargas, ritual, cronômetro, avisos e carga temporária se integram à leitura sem cobrir a mira. A câmera do livro sai do stack; a volta preserva escolhas. Mapas, feitiços e autoridade de jogo não mudam.

## Provas reais deste checkpoint

- **76 testes Unity: 19 EditMode + 57 PlayMode, todos aprovados.** Core: 1.118 asserções; Roslyn: 122 arquivos analisados, zero erros de sintaxe; biblioteca de 624 assets verificada.
- Player Linux LZ4HC, **356.335.924 bytes**, +141.015 bytes (+0,040%) desde a expansão das anomalias. Fingerprint: `60440d7761d230c2631fdb7c4b453b95158e641c1eaafd6331327cf97491a310`. Seis assinaturas físicas preservadas.
- **Oito rotas completas do grimório**: Alto (16:9, 16:10, 21:9 e 4:3), Médio (16:9, 16:10 e 4:3) e Batata (4:3). Cada rota tem 66 cliques reais, 197 controles verificados e 15 capturas, totalizando 528 cliques, 1.576 controles e 120 capturas. Incluem as 24 magias, seis arenas, três códices, três rituais, três perfis, conjuração, pausa, resultado e reentrada. A pedido do colaborador, as quatro rotas restantes não foram concluídas: Médio 21:9 e Batata 16:9/16:10/21:9. Não são declaradas aprovadas ou reprovadas.
- Geometria real de 4.553 triângulos no bloco fixo, 2.756 na folha móvel, espessura de 0,35 e não planaridade da folha de 0,625 unidades.
- **18 revisões nativas de HUD**, seis arenas × três presets, 36 capturas de repouso e após dano/conjuração. Os estados mostrados no HUD batem com os do jogo, oito pinturas e recargas, texto em áreas seguras e mira centrada.
- **Oito lobbies nativos**, seis arenas Alto + Geleira e Vulcão Batata, com revisão visual do contraste e controles.
- **12 revisões nativas de regressão** dos fenômenos, um evento local por arena, três anomalias globais e três rituais. As faixas de aviso, selos, energia e estados normais recuperam corretamente sem alterar a lógica. É uma amostragem pós-HUD, não uma repetição integral da matriz de 18 eventos × três presets.

## Capturas e relatórios reais

[Lobby normal](media/grimoire-lobby-native.webp) · [Folha tridimensional](media/grimoire-leaf-native.webp) · [Magias](media/grimoire-loadout-native.webp) · [Ajustes](media/grimoire-settings-native.webp) · [HUD após dano e conjuração](media/grimoire-hud-native.webp).

| Preset | 16:9 | 16:10 | 21:9 | 4:3 |
|---|---|---|---|---|
| Alto | [✓](media/grimoire-high-16x9.webp) | [✓](media/grimoire-high-16x10.webp) | [✓](media/grimoire-high-21x9.webp) | [✓](media/grimoire-high-4x3.webp) |
| Médio | [✓](media/grimoire-medium-16x9.webp) | [✓](media/grimoire-medium-16x10.webp) | Pendente | [✓](media/grimoire-medium-4x3.webp) |
| Batata | Pendente | Pendente | Pendente | [✓](media/grimoire-potato-4x3.webp) |

[Relatório livro, 8/12](grimoire-review-report.json).

[Lobby nas seis arenas](media/grimoire-six-arenas.webp) · [Relatório lobby, 8/8](grimoire-arenas-report.json).

HUD (Alto · Médio · Batata): [Cidadela](media/battle-hud-island.webp) · [Ruínas Celestes](media/battle-hud-sky.webp) · [Geleira](media/battle-hud-glacier.webp) · [Vulcão](media/battle-hud-volcano.webp) · [Floresta](media/battle-hud-forest.webp) · [Santuário](media/battle-hud-traps.webp). [Relatório HUD, 18/18](battle-hud-report.json).

[Eventos locais](media/hud-local-regression.webp) · [Anomalias](media/hud-global-regression.webp) · [Rituais](media/hud-ritual-regression.webp) · [Relatório regressão, 12/12](hud-phenomena-report.json).

A revisão visual confirmou a legibilidade dos textos nos seis mapas e três presets, com redução de resolução apenas da camada decorativa no Batata. Ressalvas artísticas: o número selecionado no chanfro dourado compacto tem contraste inferior aos demais (mas é visível), e folhas próximas à câmera do lobby da Floresta tomam parte da vista da arena sem bloquear interface. Não impedem interação.

### Correção compacta

A segunda fila ocultava os números 1–4 na primeira revisão 4:3. Esses quatro números agora ficam dentro do próprio selo, sem cobrir a recarga, e a rota testa identidade, tamanho, limites e ausência de interseção com outro selo. [Imagem da correção](media/grimoire-compact-keys.webp) · [Piloto real Alto 4:3](grimoire-compact-fix-report.json). As oito rotas completas atuais já incluem a correção.

## Desempenho comparado

Dez pares lobby/combate medidos no mesmo host/modo/arena/preset e resolução 960×540, OpenGL Core/llvmpipe. **Não são FPS de GPU física.** Medianas de draws diminuíram 6–17 no lobby e 1–4 no combate; memória usada subiu 2,63–3,97 MiB no lobby e 2,35–3,46 MiB em combate (geometria e UI inativas ficam em memória para retorno imediato). RT subiu até 1,98 MiB no lobby; todos os pares de combate mantiveram os mesmos bytes de RT.

A mediana Batata/combate Cidadela foi 170,0 → 174,2 ms; as três repetições isoladas no player atual deram 171,8, 182,3 e 171,1 ms (mediana 171,8 ms). A dispersão e alertas de orçamento constam no relatório; não se afirma ganho universal nem causa única da diferença.

[Dez pares reais antes/depois](grimoire-performance-report.json) · [Repetições de combate Batata](grimoire-combat-remeasurement.json).

Os comandos usam Input System/EventSystem e janela real do player. O foco X11 atua apenas em Xvfb privado do pipeline. Arte, áudio e geometria são autorais, com couro, materiais, fontes e pinturas licenciados já catalogados. Nenhum novo pack externo de armamento foi integrado; [prospecção de equipamentos fictícios prontos](FICTIONAL_EQUIPMENT_ASSETS.md). Validação auditiva em saída física, GPU física e experiência online continuam externas.

## Matriz e automação

```bash
python tools/unity_pipeline/review_grimoire.py capture
python tools/unity_pipeline/review_grimoire.py report
python tools/unity_pipeline/review_hud_matrix.py capture
python tools/unity_pipeline/review_hud_matrix.py report
python tools/unity_pipeline/review_hud_phenomena.py capture
python tools/unity_pipeline/review_hud_phenomena.py report
python tools/unity_pipeline/review_grimoire_arenas.py capture
python tools/unity_pipeline/review_grimoire_arenas.py report
```

As capturas são retomáveis e vinculadas por hashes ao player e aos arquivos nativos. A matriz de fenômenos é representativa após o HUD; as matrizes integrais anteriores permanecem documentadas.
