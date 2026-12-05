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
