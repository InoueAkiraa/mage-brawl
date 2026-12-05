# Performance — qualidade gráfica, tamanho e iteração

Este checkpoint trata performance **sem remover a identidade artística do Brawl Arcano**, sem modificar Godot/servidor e sem alterar a simulação das magias, setores destrutíveis ou estruturas de nenhuma arena. O perfil Alto conserva o visual de produção; Batata e Médio reduzem custos de apresentação.

## Três níveis de qualidade

Escolha no grimório inicial ou no menu de pausa. O jogo salva o perfil em `PlayerPrefs`, Alto por padrão. `--graphics=potato|medium|high` substitui a escolha só para a execução de revisão, sem regravar a preferência. Três assets URP independentes evitam mutar o asset de Alto durante a partida; eles têm variantes de shader incluídas no player e compartilham o renderer final de viewmodel.

| Orçamento | Batata | Médio | Alto |
|---|---:|---:|---:|
| Escala de renderização interna | 0,65 | 0,83 | 1,00 |
| Pixels internos relativos | ~42% | ~69% | 100% |
| Anti-aliasing | FXAA | SMAA | SMAA |
| MSAA | 1× | 2× | 2× |
| Shadow map principal | 512 | 1024 | 2048 |
| Cascatas / distância | 1 / 24 m | 2 / 44 m | 3 / 64 m |
| Luzes adicionais por objeto | 2 | 4 | 8 |
| SSAO | não | sim | sim |
| Sombras suaves | não | sim | sim |
| Limite de mip de texturas elegíveis | 2 | 1 | 0 |
| LOD bias (para grupos compatíveis) | 0,55 | 0,78 | 1 |
| Orçamento das partículas cosméticas | 48% | 76% | 100% |
| Amostras relativas de nuvens | 42% | 70% | 100% |
| Detalhes pequenos não físicos, distância de referência | 28 m | 44 m | sem corte adicional |

**Permanece sempre:** grão e pigmento como direção artística (não há opção para desligar), pós-processamento final, atmosfera, silhuetas das construções, cores elementais, geometria física, sinalização dos perigos, conjuração, impacto, projeção dos resíduos, HUD e áudio. Os limites de partículas preservam um mínimo de apresentação. A seleção não reinicia a rodada nem muda o alcance ou dano das magias.

## Implementação

- **Geometria:** deduplicação exata de vértices de cada estágio visual, incluindo normal, tangente, UV0 e cor. Nenhuma simplificação por distância, mudança de triângulos ou alteração de colliders. O estágio de dano continua independente por setor.
- **Submeshes:** pigmentos de pavimento da Cidadela e Santuário compartilham as mesmas texturas PBR e resposta de material. A tonalidade é codificada no canal alfa anteriormente não usado dos vértices; os índices dos materiais de runas, bronze, terra e rocha permanecem estáveis. Um único draw substitui múltiplas variantes de cor quando presentes. No Santuário, slots idênticos de rebaixo também foram reunidos.
- **Culling:** lista explícita de pequenas decorações não físicas, com histerese de 3 m, ajuste pelo tamanho e avaliação a cada 250 ms. Não remove objetos, desativa colisões ou culla estruturas, terreno e obeliscos. Alto restaura a visibilidade original. Os mecanismos de armadilha ficam fora dos limites de emissores.
- **Renderização:** URP com budgets de resolução, sombras, iluminação, AA e iluminação ambiente diferentes; a nuvem volumétrica permanece com menos amostras nos perfis leves. A finalização pigmentada continua no último renderer, sem uma segunda película sobre o cajado.
- **Pacote:** build nativo usa LZ4HC por padrão, com descompressão em blocos pela engine; o modo `none` permite reproduzir o baseline e `lz4` pode ser usado para builds de iteração. Compactar não equivale a reduzir RAM; a leitura e os buffers devem ser medidos separadamente.
- **Instrumentação e automação:** contadores nativos via `ProfilerRecorder` quando disponíveis, Frame Timing Manager, alocação/reserva de memória, tempos de setup e relatórios do BuildReport. O fluxo incremental `dev.py` verifica o catálogo e usa hashes de conteúdo para reutilizar a biblioteca e/ou o player quando não há mudanças.

## Método de comparação

Baseline do código anterior ao checkpoint de performance (`63c9d9f` com a mesma instrumentação inserida antes das alterações de qualidade/geometria); player Linux x86_64 sem compressão versus player novo LZ4HC. Unity 6000.3.30f1, OpenGL Core, Xvfb/llvmpipe LLVM 19.1.7. Cada caso abre um processo novo, navega para a mesma arena/câmera de referência, aguarda 3 s e coleta 30 frames a 1280×720. As gravações são da engine real. A renderização é **por software**, não uma GPU física; tempos comparativos não são uma promessa de 60/120 FPS. Esta primeira passagem tem uma amostra por caso e tempos de carregamento também sujeitos ao cache do sistema.

A [galeria de capturas](media/performance-profiles.webp) compara Antes/Alto/Médio/Batata na Cidadela, Floresta, Ruínas Celestes e Santuário. O [JSON auditável](performance-report.json) conserva os dados de cada caso, incluindo contadores indisponíveis, memória, p90, parâmetros efetivos e assinaturas físicas das seis arenas.

## Resultados medidos — 05/12/2026

### Tamanho do pacote e geometria

| Métrica | Antes | Depois | Diferença |
|---|---:|---:|---:|
| BuildReport Linux (MB decimais) | 583,42 | 345,09 | **−40,85%** |
| BuildReport da Unity (s, uma execução) | 19,61 | 54,59 | maior custo de build LZ4HC |
| Vértices de estágios visuais (seis mapas) | 3.309.291 | 3.258.437 | −50.854 |
| Submeshes não vazios (contagem de inspeção) | 9.886 | 9.538 | −348 |
| Assinatura de colisão e triângulos de cada arena | seis | seis | **idênticas** |

O pacote contém os mesmos 624 assets derivados verificados; a principal economia de disco é compressão do conteúdo serializado. O resultado útil não inclui apagar fontes de Blender ou de Godot.

### Tempo de frame e chamadas de desenho

Cada célula é **mediana de frame em ms / chamadas de desenho medianas por frame** (inclui passes de sombra). Menor é melhor. A carga de software muda entre execuções; não converter estes números em meta de FPS de hardware.

| Arena | Antes | Alto | Médio | Batata |
|---|---:|---:|---:|---:|
| Cidadela | 402.2 / 8.742 | 406.9 / 8.462 | 347.6 / 7.670 | 190.9 / 3.843 |
| Floresta | 495.6 / 6.543 | 476.2 / 6.075 | 365.1 / 5.040 | 192.8 / 2.316 |
| Ruínas Celestes | 272.6 / 2.952 | 268.6 / 2.961 | 213.0 / 2.690 | 114.6 / 1.203 |
| Santuário | 320.7 / 2.889 | 312.3 / 2.878 | 249.4 / 2.397 | 141.5 / 1.261 |

No perfil Alto, a Cidadela perdeu 280 chamadas de desenho (−3,2%) e a floresta 468 (−7,2%), enquanto a medida de tempo da Cidadela ficou 1,2% mais lenta nesta amostra. As Ruínas Celestes tiveram contagem de draws quase igual; não afirmar ganho generalizado de Alto. Em Batata, o tempo por frame de software caiu entre 52,5% e 61,1% em relação ao baseline nesses quatro casos. O perfil Médio conserva SSAO e sombras suaves, portanto não tem a mesma redução de custo.

### Memória e carregamento

| Arena | Memória Unity usada mediana, antes/alto/médio/batata (MiB) | Texturas de render antes/alto/médio/batata (MiB) | Setup de arena antes/alto/médio/batata (ms) |
|---|---|---|---|
| Cidadela | 334.4 / 332.1 / 332.5 / 330.8 | 51.8 / 51.8 / 31.1 / 12.0 | 24 / 24 / 27 / 24 |
| Floresta | 336.7 / 335.1 / 335.1 / 332.6 | 51.8 / 51.8 / 31.1 / 12.0 | 66 / 169 / 55 / 21 |
| Ruínas Celestes | 333.2 / 330.9 / 331.2 / 330.5 | 51.8 / 51.8 / 31.1 / 12.0 | 41 / 156 / 61 / 17 |
| Santuário | 333.5 / 331.5 / 331.8 / 331.1 | 51.8 / 51.8 / 31.1 / 12.0 | 32 / 61 / 20 / 15 |

O render target de menor escala caiu de 51,8 MiB para 31,1 MiB (Médio) ou 12,0 MiB (Batata) no contador real de texturas de render. A reserva/uso total da Unity mudou pouco porque as fontes continuam disponíveis para as seis arenas; **não** equivale a uma economia de 40,85% de memória. O setup Alto da Floresta e das Ruínas Celestes cresceu na amostra (pode incluir leitura/descompressão/cache e coleta da hierarquia); o lobby ficou aproximadamente entre 2,7 e 2,9 s. A próxima passagem deve atacar o custo de inicialização e separar biblioteca global de recursos realmente ativos, sem presumir o efeito da compressão no SSD do usuário.

### Integridade visual

No mesmo enquadramento, a diferença absoluta média de canais RGB de Alto contra antes foi:
- Cidadela: 1.819/255; 95.81% dos pixels a até 8 níveis em todos os canais.
- Floresta: 0.035/255; 99.88% dos pixels a até 8 níveis em todos os canais.
- Ruínas Celestes: 1.657/255; 96.36% dos pixels a até 8 níveis em todos os canais.
- Santuário: 1.772/255; 95.31% dos pixels a até 8 níveis em todos os canais.

São frames reais, não uma prova de equivalência pixel-a-pixel ou de fidelidade à concept: nuvens, partículas e animação do cajado variam com o relógio. As capturas preservam linguagem, materiais, relevo e composição de Alto; Batata apresenta naturalmente menos nitidez de resolução/sombras. A Floresta manteve quase todo o frame dentro da tolerância.

![Comparação real dos quatro mapas](media/performance-profiles.webp)

## Testes e automação verificados

- 624 assets SHA-256, 254 asserções Core, 85 scripts Roslyn e **47 testes Unity nativos** (14 EditMode e 33 PlayMode). Os testes novos confirmam perfil independente, click real do botão do grimório e da pausa, persistência, troca em sessão ativa, setor/estrutura/HP/posição intactos, acabamento pigmentado e paletas sem interpolar o índice em cada face.
- `dev.py build --reuse-prepared` reutilizou a biblioteca verificada; `dev.py profile`, `dev.py test` e `dev.py preview` realmente pularam preparação e fundação quando os hashes correspondiam. Profile/preview também reutilizaram o executável. O preview iniciou um Xvfb temporário sem depender de uma sessão manual.
- Três capturas de lobby reais confirmam a existência dos botões e o perfil mostrado.

## Limites e próximos alvos

- Os contadores Render Thread, GC Allocated In Frame, Gfx Used Memory, Texture Memory, Mesh Memory e FrameTiming GPU ficaram indisponíveis no backend de software. Não foram inventados.
- Repetir séries com pelo menos três execuções e captura durante oito elementos/rituais intensos em uma **GPU física**, medindo GPU ms, CPU main/render, GC, VRAM e percentis 1%/0,1%. Alvos de projeto: 60 FPS em 1080p no hardware-alvo a definir e 30 FPS no mínimo suportado; não certificamos essas metas neste ambiente.
- Aprofundar batching/instancing seguro por região ou setor destrutível, LOD real para decoração orgânica distante, liberação seletiva de cópias CPU de meshes e descarregamento por arena. Não reduzir cegamente normal maps, substituir objetos interativos por impostores nem combinar objetos de donos físicos diferentes.
- Investigar custo de CPU do HUD (strings/atualização de Canvas) e do setup de mapa, com profiling antes/depois.
- Otimizar Android/macOS/Windows em builds e drivers reais quando houver os módulos do target; esta comparação é Linux.

## Segunda passagem — setup, LOD real e HUD

A descoberta de partículas/decorações e dos pares de LOD agora ocorre durante o Build Foundation e é serializada no prefab de cada arena. A abertura de uma arena usa as referências já preparadas, sem percorrer toda a hierarquia; Alto não executa varreduras periódicas de distância. A troca de perfil ainda restaura os valores originais.

A Geleira reaproveita cinco pares de maciços derivados do mesmo relevo SRTM (18.432 → 4.608 triângulos por maciço). Em Médio e Batata, o próprio `MeshFilter.sharedMesh` troca para a variante de menor resolução a distância (75/45 m, histerese ±5 m), sem acrescentar objetos, colisores, material novo ou fontes ao pacote. Alto restaura exatamente a malha original. Na câmera medida, Médio ativou três LODs (41.472 triângulos a menos na geometria ativa) e Batata cinco (69.120); Alto ativou zero. Isso é LOD real, além do culling de decorações, não apenas um multiplicador de qualidade. Ainda não se aplica a toda a biblioteca.

O HUD mantém a mesma atualização de barras, retículo, animação e feedback. A formatação de números e temporizadores só ocorre quando o valor exibido muda, buffers de texto de estados/placar são reutilizados e o HUD oculto não executa refresh. Não atribuir uma redução de GC medida a essa mudança: o contador de GC continua indisponível no player release de software. O seletor ganhou placa de contraste e seleção dourada legível, sem desligar o acabamento artístico.

| Arena / perfil | Setup anterior (ms) | Setup após cache (ms) | Custo direto de inicializar orçamento (ms) |
|---|---:|---:|---:|
| Floresta / Alto | 169.18 | 82.32 | 0.0023 |
| Geleira / Alto | sem amostra | 40.39 | 0.0040 |
| Ruínas Celestes / Alto | 156.29 | 23.54 | 0.0026 |
| Floresta / Médio | 55.36 | 24.92 | 0.0361 |
| Geleira / Médio | sem amostra | 11.38 | 0.0136 |
| Ruínas Celestes / Médio | 61.22 | 10.57 | 0.0236 |
| Floresta / Batata | 20.62 | 28.47 | 0.0550 |
| Geleira / Batata | sem amostra | 10.77 | 0.0137 |
| Ruínas Celestes / Batata | 16.88 | 9.32 | 0.0246 |

A montagem de Alto nas Ruínas Celestes caiu de 155,7 para 23,5 ms nesta comparação e a Floresta de 169,0 para 82,3 ms. O custo direto do orçamento pré-calculado ficou abaixo de 0,06 ms nos nove casos. A renderização em Alto nas duas arenas manteve tempos similares (480/270 ms versus 476/269 ms), Médio melhorou na amostra e Batata oscilou; não prometer melhora universal de FPS. Na Geleira, os três perfis mediram 298,2 / 226,3 / 120,3 ms, sem amostra anterior equivalente a comparar. O pacote final desta passagem tem 345.058.421 bytes LZ4HC; as seis inspeções completas de geometria e colisão são **idênticas** ao checkpoint anterior.

**Validação:** 15 EditMode + 34 PlayMode = 49 testes nativos, zero falhas, 254 asserções Core e 624 assets verificados. Testes adicionais conferem os cinco pares LOD no prefab, a troca real por mesh reduzido e a recuperação do mesh original em Alto. A [segunda galeria](media/performance-refinement.webp) cobre Floresta, Ruínas Celestes e Geleira nos três perfis; [dados completos](performance-refinement-report.json) incluem comparações apenas quando dispositivo, resolução, modos e amostragem coincidem. O script genérico `review_comparison.py` automatiza comparações futuras entre duas pastas de profiling.

![Comparativo após otimização de setup e LOD](media/performance-refinement.webp)

O seletor com contraste e o HUD após cache foram também inspecionados no executável: [grimório Alto](media/performance-quality-menu.webp) · [combate Alto / preview 960×540](media/performance-combat-hud.webp).

## Terceira passagem — física indexada, sombras reunidas e cópias CPU

Esta é uma otimização estrutural de Alto, não um perfil que oculta arte.

- **Broad phase de terreno:** células planares conservadoras de 8 m, com folga de borda, índices dos setores na ordem original e fallback para plataformas móveis/transformações não convencionais. A consulta final ainda usa o polígono exato, collider real e terraços existentes. Consultas de área continuam avaliando distância, vida e reforço de cada candidato; a ordem de dano não muda.
- **Loop de respawn:** a consulta de apoio de uma estrutura é necessária apenas quando ela está destruída e seu tempo de reaparecimento terminou. Antes, o jogo fazia o raycast de apoio até para estruturas intactas a cada tick. A checagem foi movida para depois desse filtro, sem alterar o momento ou as regras de reaparecimento.
- **Shadow batching:** nos estágios intactos com pelo menos três submeshes opacos compatíveis com o mesmo URP Lit ShadowCaster, um mesh exclusivamente para sombras concatena os índices e deduplica tuplas exatas de posição/normal. Sem quantização, mudança de winding, bias, recorte, materiais visíveis ou colisão. Materiais sem pass ShadowCaster não entram, e estados incompatíveis são rejeitados. Quando o setor perde material, volta ao ShadowCaster original do estágio de dano; quando o setor cai, ambos desaparecem; ao restaurar, volta ao proxy intacto.
- **Cópias CPU:** no player nativo, ao usar uma malha visual de estágio, a cópia CPU é descartada via `UploadMeshData(true)`. A malha de colisão separada permanece intacta. Os resíduos usam o mesh e seus metadados, não os arrays CPU. O editor conserva as cópias para geração e testes. Proxies de sombra também liberam a cópia CPU quando usados.
- **A/B real:** `--physics-queries=linear`, `--terrain-shadows=original` e `--retain-visual-mesh-cpu` são flags de diagnóstico, não opções de estética. Elas permitem desligar cada otimização isoladamente no mesmo executável, preservando o comportamento e o acabamento. Um novo cenário `stress` executa casts reais de quatro atores no tick fixo, com mana, recarga, projéteis e impactos reais, sem relógio fixo de captura. Registra duração simulada, ticks, casts aceitos, impactos confirmados e consultas do terreno.

### Resultado de Alto no executável (antes: 43c5388)

| Arena / câmera | Frames ms (antes → agora) | Draw calls (antes → agora) | Memória Unity usada (MiB, antes → agora) |
|---|---:|---:|---:|
| Cidadela / referência | 413.3 → 395.3 | 8.462 → 5.942 | 332.6 → 321.0 |
| Cidadela / partida com HUD | 496.1 → 458.1 | 10.178 → 7.226 | 334.4 → 323.6 |
| Floresta / referência | 475.5 → 483.0 | 6.075 → 5.613 | 334.4 → 308.7 |
| Floresta / partida com HUD | 557.0 → 560.7 | 8.655 → 8.187 | 338.4 → 311.9 |
| Santuário / referência | 331.1 → 314.1 | 2.878 → 2.118 | 332.4 → 292.4 |
| Santuário / partida com HUD | 384.2 → 377.2 | 4.957 → 3.609 | 334.3 → 294.3 |
| Ruínas Celestes / referência | 287.3 → 270.2 | 2.957 → 2.268 | 331.1 → 312.9 |
| Ruínas Celestes / partida com HUD | 320.5 → 312.7 | 6.303 → 5.087 | 334.2 → 315.5 |

Em Alto, a Cidadela perdeu 2.520 draws (−29,8%) na referência e 2.952 (−29,0%) na partida. O Santuário e as Ruínas Celestes também reduziram chamadas de desenho; a Floresta reduziu cerca de 5–8%, mas ficou ligeiramente mais lenta nesta amostra de software. Nos casos isolados do mesmo player, trocar os ShadowCasters originais pelo proxy reduziu os draws de 8.462 para 5.942 na Cidadela e 2.958 para 2.268 nas Ruínas Celestes; as contagens de Shadow Casters foram 4.145 → 1.625 e 1.301 → 613. As sombras desenhadas, texturas e silhuetas permanecem visíveis. Em quatro capturas de referência, a diferença média RGB antes/depois ficou entre 0,41 e 1,84 níveis de 255 (95,69–98,39% dos pixels a até oito níveis em todos os canais; animação do cajado/nuvens/partículas varia).

![Alto antes e depois](media/performance-third-high.webp)

### Custo de memória e tamanho

O BuildReport real subiu de **345.058.421 para 355.260.804 bytes** (+2,96%) devido aos buffers extras de sombra; ainda é 39,1% menor que os 583,42 MB do baseline original sem compressão. Os seis fingerprints, vértices/triângulos da geometria visível, estruturas, setores e demais métricas anteriores de inspeção são idênticos. Os 379 proxies novos (120 Cidadela, 36 Floresta, 76 Ruínas Celestes, 87 Santuário, 60 Vulcão) aparecem separadamente no inventário; a Geleira usa seus ShadowCasters originais porque seus materiais não passaram o filtro conservador.

No A/B de **cópia CPU na Cidadela**, em player idêntico com o proxy ativo, conservar as cópias manteve 120 meshes visuais ativos legíveis e 356,6 MiB de memória Unity usada mediana. Liberá-las resultou em **0 meshes ativos legíveis e 321,0 MiB** (−35,6 MiB). A geometria de colisão não entra nessa operação. Em comparação com o checkpoint anterior, as quatro arenas reduziram uso mediano entre 10 e 40 MiB mesmo com os proxies. A montagem de arena cresceu de 18,7 para 27,3 ms na Cidadela e de 19,1 para 31,0 ms na Floresta; nas Ruínas Celestes/Santuário foi semelhante ou menor. Não atribuir um ganho universal de carregamento ao upload: este é o trade-off medido.

### Simulação sob carga (A/B no mesmo player)

O teste automatizado de paridade percorreu as seis arenas, coordenadas dentro/fora, centros, três instantes de movimento e setores destruídos, comparando a altura física e a lista de candidatos efetivamente dentro de cada raio na ordem original. **82.966 checagens indexadas contra 1.779.904 lineares (−95,34%)**, sem divergência.

A captura `stress` usa o ciclo real de quatro familiares com mana/recarga/impulso e não toca no estado para inventar acertos. Na Cidadela, ambas as execuções confirmaram **26 conjurações e 34 impactos**. A duração medida foi 240 ticks para linear e 247 para indexada (8,00 e 8,23 s de simulação); normalizamos a contagem por tick.

| Métrica | Linear (ordem anterior) | Indexada + filtro de respawn |
|---|---:|---:|
| Consultas de piso por tick | 57,73 | **4,71** |
| Checagens de candidatos de piso por tick | 3.461,68 | **16,45** |
| Consultas de área | 49 | 49 |
| Candidatos de área acumulados | 5.880 | **380** |
| Mediana de frame em software | 322,6 ms | 314,5 ms |

A carga de rasterização ainda domina nesta máquina virtual; as 99,52% menos checagens de candidatos não devem ser convertidas diretamente em um percentual de FPS. São operações reais do código de jogo e não alteram autoridade, colisão, condições de respawn, mana, danos ou sinais elementais.

![Carga real de conjuração e HUD](media/performance-third-stress.webp)

Os três perfis também foram capturados na Cidadela e Ruínas Celestes, e a destruição de terreno/restauração foi retestada. Nenhuma opção remove o pigmento ou sinais de magia. [Buraco físico no player nativo](media/performance-third-destruction.webp).

![Três perfis com as novas otimizações](media/performance-third-tiers.webp)

**Evidências:** [JSON completo do A/B](performance-third-pass-report.json), 624 assets SHA-256, Core 254 asserções, 88 scripts de análise sintática, 16 EditMode + 36 PlayMode (**52 testes nativos**), zero falhas. Parte das métricas de GPU e GC permanece ausente no release por software; não certificar FPS em GPU física.

### Diagnóstico com player de desenvolvimento

A variante `dev.py --development` foi realmente compilada (LZ4, 471.273.230 bytes) e executada com a carga de combate. Obteve 27 conjurações, 35 impactos e 247 ticks; agora o backend expôs `GC Allocated In Frame` (17.952 bytes de mediana, 32.884 p90), `Gfx Used Memory`, `Texture Memory` e `Mesh Memory`. O player de desenvolvimento carrega instrumentação adicional e a resolução por software afeta quantos ticks cabem por frame. As categorias de memória podem se sobrepor, portanto não somá-las nem compará-las diretamente ao release. `Render Thread` e `FrameTiming GPU` continuam indisponíveis. [Relatório real do Development](performance-development-stress.json).

O diagnóstico permite localizar os próximos alvos: a biblioteca ainda mantém referências globais a modelos/materiais e todas as arenas, e o Mesh Memory reportado no desenvolvimento é elevado. Antes de adotar Addressables ou outro pacote, avaliar carregamento sob demanda das arenas e descarregamento controlado, com transição de lobby e evidência de memória/tempo. Rever pools de objetos/transientes para minimizar GC durante magias, preservando suas assinaturas visuais.

### Automação: não rebuildar para cada preview

O cache incremental v2 conserva os relatórios de arquivos por fingerprint e variante. Foram realmente compilados três players da mesma base, em saídas separadas:

| Variante | BuildReport (bytes) | Tempo de build informado (s) |
|---|---:|---:|
| Release LZ4HC final | 355.260.926 | 44,74 |
| Iteração LZ4 | 389.000.906 | **16,27** |
| Development LZ4 | 471.273.230 | 45,72 |

O build LZ4 de iteração é maior, mas levou cerca de 36% do tempo de compressão/build do release nesta amostra. Ideal para criar a primeira prévia após mudanças de código; nas revisões seguintes, o player já compilado é reutilizado. O preview real Batata do Santuário foi capturado em 960×540 com o player de iteração. As três variantes retornaram `recipe MATCH / foundation MATCH / player MATCH` depois de construídas, comprovando que uma não invalidou a outra. O release final difere por 122 bytes do candidato medido, devido ao rebuild após a ferramenta de variantes; a implementação de runtime é a mesma.

A revisão cruzada após os três builds realmente reutilizou o Development e o Release sem rebuild. No Development sem conjurações (câmera de referência, HUD oculto), o GC mediano foi 3.148 bytes/frame contra 17.952 no stress; são cargas distintas, úteis para investigar objetos transientes. O release final repetiu exatamente 5.942 draws / 1.625 Shadow Casters / zero meshes visuais ativos legíveis da Cidadela; a mediana de tempo oscilou para 414,1 ms, reforçando por que os tempos em software precisam de várias amostras e GPU física. Os dois relatórios finais estão no JSON Development.
