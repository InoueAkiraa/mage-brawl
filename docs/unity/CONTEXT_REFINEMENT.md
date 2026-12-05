# Profundidade ambiental — Geleira e Santuário

A passagem resolve duas lacunas levantadas na [comparação das seis arenas](FIDELITY_TARGETS.md): continuidade e variação dos maciços de rocha/neve na Geleira e contexto construído vertical no Santuário. Altera a camada cenográfica; não refaz os mapas, setores de combate ou física para imitar uma imagem de conceito.

## Geleira

Dez maciços de relevo DEM existentes passam a ter posições, escalas e rotações específicas de perto/longe, com alturas e contornos distintos. A abertura das fendas e o corredor do Titã continuam visíveis. A composição mantém escarpas, colunas de gelo e relíquias do mundo jogável. O shader alpino reutiliza as texturas PBR CC0 já inventariadas (albedo, normal, AO/superfície de rocha, neve); o peso do vértice medido no DEM é combinado com declive, altitude, campo mineral contínuo e exposição ao sol. As normais e oclusão só acrescentam detalhe às superfícies reais, sem geometria de colisão. A primeira revisão nativa mostrou rocha excessivamente escura e neve esparsa; a segunda passagem ajustou cobertura e tonalidade antes da nova captura.

## Santuário

Quatro grupos de ruínas erguem-se sobre um embasamento escalonado. Os 12 conjuntos de torres, arcadas e suportes dos dois vãos compõem a leitura de um claustro gótico maior, sem repetir uma muralha plana ao redor de todo o disco. As ligações são cenário distante sem collider, não caminhos falsamente atravessáveis. A arquitetura usa as malhas e materiais já licenciados. O portal central, obeliscos, lua, zonas de perigo e oclusão útil permanecem legíveis.

O objetivo é aumentar profundidade e coerência física/visual dentro do jogo sem sacrificar identidade dos mapas. Nenhuma geometria de combate foi trocada. A referência artística continua sendo uma orientação, não prova de fidelidade pixel a pixel.

## Comparação no executável

Doze capturas antes e doze depois, com o mesmo modo/câmera/resolução e preset, 1280×720 e 20 frames em cada amostra. Os seis prefabs mantêm seus fingerprints físicos; a Geleira mantém a contagem de geometria e o Santuário acrescenta 7.424 triângulos de contexto cenográfico. As duas fontes celestes (vetor, azimute/elevação e rotação do panorama) não mudaram; a captura de luz confirma alinhamento 0° em ambos.

![Comparativo Geleira](media/context-glacier-comparison.webp)

![Comparativo Santuário](media/context-traps-comparison.webp)

[Geleira: três presets](media/context-glacier-profiles.webp) · [Santuário: três presets](media/context-traps-profiles.webp) · [Relatório nativo](context-refinement-report.json).

| Arena / preset | Mediana ms antes → depois | Draw calls | Memória usada (MiB) |
|---|---:|---:|---:|
| Geleira · Alto | 312.2 → 318.1 | 3345 → 3345 | 313.9 → 313.9 |
| Geleira · Médio | 242.1 → 255.9 | 3289 → 3289 | 314.1 → 314.6 |
| Geleira · Batata | 134.0 → 132.7 | 1647 → 1647 | 313.3 → 313.9 |
| Santuário · Alto | 324.2 → 331.3 | 1692 → 1838 | 293.4 → 292.8 |
| Santuário · Médio | 250.1 → 265.9 | 1637 → 1783 | 293.4 → 294.1 |
| Santuário · Batata | 156.8 → 158.1 | 987 → 1059 | 292.7 → 293.1 |

As capturas em software têm alta variância e não são benchmarking de GPU física. A camada extra do shader alpino e os distritos do Santuário têm custo, não uma suposta otimização de FPS. A revisão artística constatou maior variedade de silhuetas e neve visível nas cristas; as bordas abertas de alguns recortes DEM no horizonte amplo permanecem uma limitação conhecida, sem alterar as áreas jogáveis. O claustro ganhou leitura de escala/degraus/arcadas mais clara, mantendo lua, portal e armadilhas.

### Regressão dos seis eventos locais em Alto

As três assinaturas da Geleira e as três do Santuário foram recapturadas e passaram no mesmo fingerprint após os ajustes de contexto. As imagens mantêm a leitura do Titã/aurora/fissuras, sinos/altares/lua e o retorno dos estados físicos. [Relatório](context-events-high-report.json).

![Eventos no cenário refinado](media/context-events-high.webp)

### Repetição isolada das medições

Na primeira rodada, uma breve renderização de arte externa em Blender coincidiu com medições do player por software. Repetimos isoladamente, no **mesmo fingerprint**, as referências da Geleira em Médio/Batata e o estudo de luz do Santuário em Alto. As referências repetidas (255,9 ms e 132,7 ms) substituem as amostras inicialmente afetadas (319,5 ms e 205,6 ms). Estudo de luz do Santuário: 337,3 ms. Os JSONs de captura e a tabela refletem a repetição real; a variância de llvmpipe e a ausência de GPU física continuam limitações. Não houve alteração de cena, física ou resolução entre a captura inicial e a repetição.
