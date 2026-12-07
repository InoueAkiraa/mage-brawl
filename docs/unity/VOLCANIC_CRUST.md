# Templo Vulcânico — crostas, caldeira e escarpas

[Concept das seis arenas](../reference/six-arena-mood-sheet.png) · [Produção monumental anterior](VOLCANO_PRODUCTION.md).

A superfície anterior da lava tinha pouco relevo e ocupava quase todo o panorama com laranja emissivo. A prancha pede o contrário: basalto maciço, pedra cinza-violeta e brilho alaranjado restrito ao material fundido. Esta passagem preserva o layout canônico (nove poças, nove raios, dano/queimadura, spawns, 23 estruturas locais e o collider de todos os setores), refinando sua leitura física.

## Matéria e luz

- `MoltenLava` usa o campo periódico gerado por `volcano_material.py`, com 35 centros irregulares, deslocamento de domínio e distância à fissura. O canal vermelho armazena distância de borda, o verde é temperatura ondulada, o azul é tonalidade persistente da placa. A cobertura fria estimada em dados é ~68% para o limiar 0,20 e ~82% para 0,105 (antes de transição, iluminação e máscara geológica). As crostas se movem lentamente, a corrente líquida é mais rápida. Não é uma textura pintada de brilho.
- Basalto PBR usando o scan tileable de rocha fissurada já auditado na Cidadela (em vez do atlas liso da pedra lunar), mapas de normal e roughness, gradiente de relevo da borda das crostas, incidência de luz e sombra URP, amostragem métrica mundial e brilho especular do URP. A emissão está no magma, não nas placas. Anel interno ainda marca a borda do perigo; não introduz fogo fictício em piso seguro. Os materiais de canal e de bacia são distintos da poça.
- A caldeira é uma malha nativa de relevo, não um disco plano. Uma função compartilhada entre malha e shader escava canais sinuosos sob a arena, com elevação do material resfriado fora dos rios. Os seis véus de lava descem por baixo do verdadeiro limite jogável, com propriedade do setor e sem collider.
- Pequenas brasas, baixo orçamento, nascem em centroides de triângulos reais de magma; cada emissor é filho da superfície desse setor e some com o colapso. Luzes locais reais dão calor à pedra, incluindo as luzes das seis quedas de magma, que também desaparecem com seus setores. O céu e o sol têm um mood específico do vulcão; a caldeira ativa tem duas camadas de partículas, picos de fundo e luz localizada.
- O relicário monumental recebeu um halo de bronze maior e um selo incandescente em relevo, no mesmo envelope e nos mesmos quatro grupos de dano; nenhuma passagem falsa foi aberta.

## Reaproveitamento da geologia

[Coastal Cliff 01](https://polyhaven.com/a/coastal_cliff_01) (Rob Tuytel e Rico Cilliers, CC0) é um escaneamento real de cerca de 92 metros. A fonte original de 1K com mapas e geometria foi verificada e está em [volcanic-cliff](../../tools/unity_pipeline/third_party/volcanic-cliff/NOTICE.md). Três recortes independentes preservam a UV do atlas, são simplificados no Blender e reimportados de fato como FBX de 4.300, 4.299 e 4.300 triângulos. Material PBR graduado para basalto; quatro mapas originais derivados (cor, normal, AO e smoothness). A decoração aproveita também os blocos de basalto e rochas CC0 já auditados. A orientação foi determinada pelas normais do FBX já convertido dentro do prefab Unity, corrigindo a face inicialmente voltada para dentro. As peças abertas da fotogrametria funcionam como superfície de relevo sobre a infraestrutura de rocha volumétrica preexistente, não como plataformas jogáveis. Todo o cenário fora do piso real é sem colisão. Corrigimos adicionalmente os quatro slots de materiais da malha de voussoirs compartilhada por outros biomas, mantendo argamassa, ornamento de bronze e pedra coerentes com cada um.

## Reprodução

```sh
python tools/unity_pipeline/pipeline.py prepare
# ou, depois da primeira preparação, regenerar só os 21 recursos do Vulcão:
python tools/unity_pipeline/pipeline.py refresh_volcano
python tools/unity_pipeline/pipeline.py build
python tools/unity_pipeline/pipeline.py editmode
python tools/unity_pipeline/pipeline.py playmode
python tools/unity_pipeline/pipeline.py player
python tools/unity_pipeline/review_arenas.py --arena volcano --mode reference --mode volcano-approach --mode volcano-edge --mode overview --mode volcano-lava --mode volcano-eruption --mode volcano-break --glcore --frames 20 --out art-review/volcano-crust/final
python tools/unity_pipeline/review_volcanic_crust.py
```

A regeneração localizada usa exatamente a mesma receita da preparação completa, verifica hashes dos insumos, valida os FBX, atualiza os catálogos e se recusa a mudar a lista de membros do grupo. Ela não instala nada nem escreve no projeto Unity.

## Evidência da produção

[Quatro câmeras idênticas antes/depois](media/volcanic-crust-comparison.webp) · [Concept e jogo](media/volcanic-crust-concept.webp) · [Crostas e destruição](media/volcanic-crust-physics.webp) · [Modelos reimportados no Blender](media/volcanic-crust-assets.webp) · [Dados nativos](media/volcanic-crust-report.json) · [Inspeção dos prefabs](media/volcanic-crust-inspection.json).

- O baseline é o player em `59bf785`, antes desta revisão. Foram iteradas três montagens visuais; a última equilibrou o valor do basalto, posicionou a queda de magma à frente da falésia e reforçou a luz na nuvem eruptiva. As três peças CC0 totalizam 12.899 triângulos únicos; o relicário original soma 13.216 triângulos em quatro estágios (11.504 antes).
- A inspeção real do Vulcão conta 60 setores, 23 estruturas (21 em estágios), 118 colocações de biblioteca, 375 renderers e 470.766 triângulos instanciados (antes 299.268). As novas superfícies, brasas e seis cascatas não acrescentam colliders. O teste de material verifica as quatro submalhas dos arcos, a orientação das 18 fachadas rochosas e o relevo da bacia.
- Unity 6000.3.30f1: **10/10 EditMode e 31/31 PlayMode, 41 testes nativos aprovados**; 254 verificações C# do núcleo, 81 arquivos em Roslyn sem erro sintático, 616 ativos catalogados (228 modelos/322 texturas), hashes verificados. Executável Linux nativo de 516.441.904 bytes. Sem erros C# ou shader nos logs finais.
- 11 frames nativos no relatório (quatro baseline + sete atuais) e as seis arenas recapturadas no player final. OpenGLCore/llvmpipe, 1280×720, mediana de 20 frames: reference: 258,6 → 307,6 ms, volcano-approach: 247,1 → 242,9 ms, volcano-edge: 278,1 → 386,7 ms, overview: 216,0 → 337,9 ms. O custo de relevo/normal e do material iluminado da bacia é perceptível por software; perfilar GPU-alvo e avaliar LOD/proxy e custo de sombras antes de publicar. Estes números não comprovam FPS em hardware real.

A direção ainda está em evolução. Os canais abaixo do piso, as massas rochosas e a iluminação são mais coerentes visualmente, mas o concept continua mais rico em arquitetura, fendas naturais e nuvens esculpidas. As nove poças circulares correspondem à regra original e não foram substituídas por perigo inventado. Revisão de GPU real, áudio, multiplayer e de fidelidade dos demais biomas continuam abertas.
