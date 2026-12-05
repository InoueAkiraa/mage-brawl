# Grimório físico e instrumentos arcanos — checkpoint

**Checkpoint funcional publicado a pedido do colaborador; matriz nativa transversal ainda em andamento.** Este documento não afirma que todos os formatos, presets ou mapas já foram recapturados após a mudança.

A preparação usa um livro renderizado pela própria Unity: capa de couro escuro, ferragens e encadernação, margem e volume de papel, folha de duas faces com curvatura geométrica. Não é uma imagem plana de um livro. Os controles nativos são projetados nos retângulos seguros das páginas físicas; a interface mantém nitidez e desabilita interação durante a virada. Os novos ornamentos vetoriais autorais usam bronze, tinta, entalhes e pigmentos elementais.

- **Duelo:** seis arenas, códices, resumo de oito elementos e ritual, entrar no treino.
- **Magias:** 24 opções, uma por elemento, com custo, recarga, dano e contrajogo reais.
- **Rituais:** três catástrofes, condição, duração e efeitos.
- **Ajustes:** Batata/Médio/Alto persistentes, anomalias opcionais e manual de controles.
- Mouse, PageUp/PageDown, setas e Tab/Shift+Tab para navegação acessível. G durante combate abre pausa; o treino não é congelado pela pausa, e os controles do painel não conjuram.
- O HUD de combate integra vida, mana, estado elemental, oito selos, recargas, ritual, cronômetro, avisos e carga temporária sem cobrir o centro. A câmera do livro é removida do stack no duelo, e a volta preserva escolhas. Os mapas, feitiços, equipamentos fictícios e autoridade existentes não são modificados.

## Provas reais deste checkpoint

- **76 testes Unity: 19 EditMode + 57 PlayMode, todos aprovados.** Core: 1.118 asserções; Roslyn: 122 arquivos analisados, zero erros de sintaxe; biblioteca de 624 assets verificada.
- Player Linux real LZ4HC, **356.333.994 bytes**, +139.085 bytes (+0,039%) desde a expansão das anomalias. Fingerprint: `b589a787f3cda3139d9638f5f732a55cadfc4bf3450ee90b61c5a8822288db29`. Seis assinaturas físicas preservadas.
- Três rotas completas de preparação **Alto 1280×720, 1280×800 e 1680×720**, 66 cliques reais e 197 controles verificados em cada uma. Incluem 24 magias, 6 arenas, 3 códices, 3 rituais, 3 perfis gráficos, conjuração, pausa, resultado e reentrada, com 15 capturas cada.
- Geometria real: 4.553 triângulos no bloco fixo, 2.756 triângulos na folha móvel, espessura de 0,35 e não planaridade da folha de 0,625 unidades. O piloto adicional curto foi visualmente aprovado.
- Primeira revisão nativa do HUD em Alto na Cidadela: repouso e após dano/conjuração, valores visíveis e os oito selos confrontados com o estado real, área segura e mira central aprovadas.
- [Relatório parcial do livro: 3/12](grimoire-review-report.json) · [Relatório parcial de HUD: 1/18](battle-hud-report.json). A matriz restante (todos os aspectos/presets, seis arenas e fenômenos representativos) está prevista no pipeline abaixo; não está incluída nestes totais.

### Capturas individuais deste player

[Lobby normal](media/grimoire-lobby-native.webp) · [Folha tridimensional](media/grimoire-leaf-native.webp) · [Magias](media/grimoire-loadout-native.webp) · [Ajustes](media/grimoire-settings-native.webp) · [HUD com dano, status e recarga](media/grimoire-hud-native.webp).

[Galeria Alto 16:9](media/grimoire-high-16x9.webp) · [Galeria Alto 16:10](media/grimoire-high-16x10.webp) · [Galeria Alto 21:9](media/grimoire-high-21x9.webp).

## Desempenho comparado

Dez pares de lobby/combate foram medidos no mesmo host, modo, arena, resolução (960×540) e preset, OpenGL Core/llvmpipe. **Não são FPS de GPU física.** As medianas de draws variaram −15 a 0; memória usada subiu 2,90–3,92 MiB no lobby e 2,05–3,15 MiB em combate (livro/informações inativos permanecem disponíveis para retorno imediato). RT subiu até 1,98 MiB no lobby; todos os pares de combate mantiveram os mesmos bytes de RT.

A mediana Batata/combate Cidadela foi 170,0→190,5 ms na primeira comparação; repetições isoladas no player final deram 168,6, 180,9 e 185,3 ms. A dispersão software e os alertas de orçamento constam no relatório; não se afirma ganho universal nem causa única da diferença.

[Dez pares reais antes/depois](grimoire-performance-report.json) · [Repetições de combate Batata](grimoire-combat-remeasurement.json).

Os comandos de revisão usam entrada real do Input System e EventSystem; o foco X11 é resolvido apenas no Xvfb privado criado pelo pipeline, não no desktop do usuário. Arte, áudio de navegação e geometria são autorais, com couro, materiais, fontes e pinturas previamente catalogados. Não foram integrados novos pacotes externos de armamento. A validação auditiva em saída física e a performance em GPU real continuam externas.

## Matriz restante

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

As capturas são retomáveis e vinculadas por hashes ao player e aos arquivos nativos. A matriz de fenômenos é uma revisão representativa após o HUD; as matrizes integrais de eventos anteriores permanecem documentadas.

## Correção do layout compacto — novo checkpoint

A revisão visual em 1024×768 mostrou que a segunda fila de selos encobria os atalhos 1–4. Esses quatro números agora ficam no canto interno do próprio selo; a recarga mantém o centro livre, e os atalhos 5–8 e a fila larga preservam suas posições. A rota nativa passou a exigir os oito números corretos, tamanho mínimo, limites da tela e ausência de sobreposição com os demais selos.

O novo player LZ4HC tem **356.335.924 bytes** (+1.930), fingerprint `60440d7761d230c2631fdb7c4b453b95158e641c1eaafd6331327cf97491a310`, mesmas seis assinaturas físicas. 19 EditMode + 57 PlayMode aprovados, 1.118 asserções Core e 122 scripts analisados. O piloto curto em Alto 4:3 passou com entrada real (40 cliques, 95 controles verificados) e inspeção visual dos oito atalhos, inclusive durante recarga. [Imagem nativa](media/grimoire-compact-keys.webp) · [Relatório do piloto](grimoire-compact-fix-report.json).

As três rotas completas e as medições anteriores acima são do checkpoint anterior à correção. A matriz completa está sendo recapturada com a nova fingerprint; não se reutilizam as medições anteriores como evidência deste novo executável.
