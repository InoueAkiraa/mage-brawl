# Geleira Partida — terceira passagem: relevo real, neve e gelo

O objetivo desta passagem é aproximar a composição da concept aprovada: montanhas alpinas recortadas, neve clara de verdade, gelo mineral em profundidade, granito antigo e círculo ritual elevado. A geometria e os materiais são renderizados na própria Unity. A prancha é referência de arte, não um plano de fundo usado para simular a aparência do jogo.

## Fontes e biblioteca reproduzível

- **Poly Haven CC0:** Snow 01, Snow 02 e Rock Face 03. **ambientCG CC0:** Ice003 e Ice004. Mapas de cor, normal, rugosidade e altura/oclusão reais, 1024². O script preserva as variações das superfícies, aplica a paleta alpina e converte as propriedades para a convenção URP. São cinco conjuntos, quatro mapas por conjunto.
- **USGS SRTM / Mapzen Terrain Tiles:** doze tiles de elevação Terrarium RGB em domínio público, três regiões reais. Mosaicos de 512², recortados a 488², amostrados em grades de 97² e 49². As proporções foram adaptadas a um espaço de fantasia; nenhum mapa real é reproduzido em escala geográfica. O peso de neve por vértice acompanha elevação, exposição e inclinação.
- **Blender:** seis FBX de maciços (18.432 ou 4.608 triângulos, dependendo da resolução), três escarpas de seracs e dois modelos de pingentes. Todos passam por exportação e reimportação real, verificação de UV, normais, triângulos degenerados e, nos maciços, peso de neve. A biblioteca é armazenada com os arquivos-fonte e [atribuição e locks](../../tools/unity_pipeline/third_party/glacier-alpine/NOTICE.md).
- Os scripts `glacier_alpine_material.py` e `glacier_alpine_models.py` são executados no pipeline existente; não há dependência de serviço externo durante o jogo. O download é separado, por `fetch_glacier_alpine.py`, para preservar a reprodutibilidade offline.

## Geologia, arquitetura e interação

O chão contém um campo contínuo de neve acumulada e gelo compactado, em coordenadas físicas das floes. A passagem é menos coberta para continuar legível no combate, com deposição mais forte nas margens. A mesma função de relevo (pequenas ondulações até 17,5 cm adicionais) alimenta a superfície visual e a colisão, em vez de deslocar só o shader. O material `GlacierGroundBlend` mistura as superfícies escaneadas com normais e propriedades PBR. O gelo estratificado usa duas superfícies escaneadas, normal, oclusão, reflexo e uma amostragem interna deslocada pela direção da visão; trata-se de uma aproximação estilizada opaca, não de refração física nem de ray tracing.

Um altar ritual de três níveis reais foi adicionado ao floe central. Cada curso é recortado pelos seus setores de terreno; alturas adicionais de 0,17, 0,34 e 0,51 m, com colisão pela própria malha. O selo é um pigmento gravado no material da superfície superior; o cristal central é colocado em cima da estrutura. O arco de cantaria congelado recebeu aureola segmentada, cristais maiores, neve e pingentes associados aos estágios de destruição existentes. Os pingentes nas margens acompanham a superfície do setor dono e somem junto com o colapso dele.

Cinco maciços em resolução alta e cinco em resolução baixa, mais doze paredes de gelo de cenário, ficam além das plataformas reais e não fornecem colisão. Um leito geológico irregular, abaixo da altura de queda, conecta visualmente as escarpas externas sem receber colisor; uma camada de névoa baixa translúcida acompanha a profundidade da garganta. A revisão comparativa reduziu o branco uniforme: caminhos expostos recuperam pedra cinza-azul, cumes e sombras voltam a ter maior contraste e as fraturas escaneadas do gelo são alongadas na vertical. As dez superfícies físicas, as três pontes estreitas, os seis spawns, os perigos e as doze coberturas canônicas permanecem; não se cria um piso invisível sobre as fendas. As quinze coberturas de treino incluem a expansão Unity anterior, sem mudar o contrato do servidor Unity.

## Reprodução e avaliação

```sh
python tools/unity_pipeline/pipeline.py bootstrap
python tools/unity_pipeline/pipeline.py editmode
python tools/unity_pipeline/pipeline.py playmode
python tools/unity_pipeline/pipeline.py player
python tools/unity_pipeline/review_arenas.py --arena glacier --mode reference --mode glacier-bridge --mode glacier-edge --mode overview --mode glacier-break --mode glacier-dais --mode glacier-alpine --mode glacier-snow --glcore --frames 20 --out art-review/glacier-alpine/final
python tools/unity_pipeline/review_glacier_alpine.py
```

A comparação foi executada em oito enquadramentos nativos e com validação de colisão. Não considerar a meta de fidelidade aprovada somente pela geração dos FBX; a avaliação deve observar a câmera do jogador, o combate e a qualidade da iluminação em hardware real.

### Evidências reais

- [Concept, antes, câmera equivalente, relevo, neve e altar](media/glacier-alpine-comparison.webp)
- [Passagem, fenda, visão geral e ruptura física](media/glacier-alpine-physics.webp)
- [FBX no Blender: relevo e parede glacial](media/glacier-alpine-assets.webp)
- [Relatório JSON de captura](media/glacier-alpine-report.json) e [inspeção de prefab](media/glacier-alpine-inspection.json)
- [Galeria atual de todas as seis arenas](media/six-arena-current-comparison.webp).

A inspeção da Unity registra 76 setores de terreno na Geleira, 15 coberturas (12 com estágios geométricos), 346 renderizadores e 417.773 triângulos somados dos MeshFilters do prefab, incluindo objetos de cenário e estados não simultâneos. Os doze colisores de curso do altar têm donos físicos; o teste de PlayMode verifica alturas reais, desaparecimento e restauração dos pingentes e a ausência de superfície walkable em cada posição de serac.

Unity 6000.3.30f1, build Linux, 8 EditMode e 27 PlayMode aprovados, 245 verificações de núcleo C#, 74 arquivos Roslyn sem erro sintático, 576 ativos com hashes verificados (224 modelos e 286 texturas). A mesma câmera de referência passou de 215,7 para 289,7 ms de mediana em OpenGLCore/llvmpipe, 1280×720, 20 frames; essa diferença é custo de renderização **por software**, não FPS em GPU real. Capturas dos demais mapas: Cidadela 320,0 ms; Geleira 289,7 ms; Vulcão 278,6 ms; Céu 277,1 ms; Floresta 479,1 ms; Santuário 223,3 ms.

A silhueta e a profundidade evoluíram de forma visível; a concept ainda pede mais detalhe arquitetônico, rocha/neve em camadas, cristais mais orgânicos, efeitos atmosféricos e aceite em hardware. Não há alegação de reprodução 100%.
