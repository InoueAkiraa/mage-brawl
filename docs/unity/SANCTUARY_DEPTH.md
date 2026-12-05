# Cantaria do Santuário, escala das lajes e legibilidade da magia

[Prancha das seis arenas](../reference/six-arena-mood-sheet.png) · [Santuário anterior](SANCTUARY_PRODUCTION.md) · [Cidadela anterior](CITADEL_RELIEF.md)

A revisão anterior encontrou um quadro com uma grande chama atravessando a câmera do Santuário. A decisão foi reproduzir o problema durante o combate real, sem mover a câmera para um ângulo mais favorável nem desabilitar os obeliscos. Ao mesmo tempo, o acabamento dos pisos precisava de uma escala mais próxima da prancha: lajes de cantaria irregulares na Cidadela, cursos de pedra retangulares e desgastados no Santuário.

## Causa de visibilidade e correção

O novo modo nativo `traps-camera` posiciona o ator no mesmo ponto da captura de referência, com a câmera de primeira pessoa ligada e os obeliscos funcionando. Aguarda o disparo neutro de fogo e confirma o evento real de impacto perto do ator, registrando o contato, o nome dos renderers transparentes, a distância/caixa das malhas e três frames sucessivos. A captura anterior mostrou que não era o braseiro: volumes de `Swept tongues of flame` e de combustão, fumaça e partículas eram projetados muito perto da câmera.

- `FxMeshLibrary.Flow` tem cauda de 3,65 unidades. A altura solicitada da língua de fogo de impacto era usada como escala longitudinal diretamente. Ela passa a ser convertida em metros pela dimensão da própria malha, sem alterar a trajetória, raio, dano nem duração canônica.
- `SpellVolume` recebe o centro e extents reais de cada MeshFilter via property block, inclusive as malhas com cauda fora do centro. A opacidade interior, angular e por distância ao olho diminui perto da câmera; a silhueta externa continua visível de longe. `SpellField`, selos, avisos de obelisco, colliders, HUD e mira não são retirados.
- Partículas de mundo e fumaça usam transição de distância por fragmento, evitando um quad incandescente ou fumaça colados ao olho. O foco minúsculo do cajado em primeira pessoa tem exceção explícita no seu próprio material, preservando a conjuração local.
- O teste de regressão verifica o comprimento métrico do volume, os bounds fornecidos ao shader e a ausência de colliders no efeito. Os testes de carga/impacto dos obeliscos continuam executando autoridade real.

## Pisos e arquitetura

- Cidadela: a zona interior alterna a malha original de 7–9 lajes com um padrão de 4×4 sementes irregulares por setor, com variação coerente. A escala se reduz nos caminhos de combate; bordas e grandes lajes do observatório mantêm a linguagem anterior. Detalhes de musgo, chanfros, lascas, inlays e estágio de destruição continuam vinculados aos setores.
- Santuário: cursos globais de ardósia de altura aproximada 1,27 m e largura variável em torno de 1,48 m, alternados e recortados pelo polígono real de cada setor. O desenho atravessa as fronteiras de setores, sem introduzir obstáculos nem mudar o MeshCollider. Pequenas lascas e lichen nas frestas, tonalidade correlacionada, relevo de bordas. Os símbolos dos obeliscos são a mesma geometria em bronze nos estágios existentes.
- Oito novos mapas PBR gerados a partir das fontes CC0 já auditadas `rock_boulder_cracked` e `rock_pitted_mossy`: paleta de ardósia e lichen seco, cor, normal, AO e smoothness. A fachada, os plintos, os degraus e o terreno usam o mesmo idioma de material; as duas variantes de piso usam máscara de abrigo e de distância da fresta por vértice.
- Relicário monumental: aro e diamante maiores, pilastras e frisos gravados, decoração pertencente aos quatro estágios. Os oito obeliscos recebem relevos reais no pedestal e filetes de bronze; seus selos, tipo de magia e colisão permanecem iguais.
- As falésias CC0 já adaptadas no Vulcão são reaproveitadas como escarpas frias: mesmo atlas/UV com material específico do Santuário, alinhadas à face externa do volume fechado. Fundações de alvenaria e fragmentos CC0 reaproveitados pertencem à superfície do setor, sem novos colliders nem novos caminhos falsos no perímetro.
- O editor registra agora uma impressão digital dos vértices/índices de todos os MeshColliders de terreno/terraços e as flags de reforço, mais o total de células de pavimentação visual. A quantidade de peças decorativas pode mudar, mas a impressão física deve permanecer idêntica.

## Reprodução

```sh
python tools/unity_pipeline/pipeline.py prepare
python tools/unity_pipeline/pipeline.py verify
python tools/unity_pipeline/pipeline.py build
python tools/unity_pipeline/pipeline.py editmode
python tools/unity_pipeline/pipeline.py playmode
python tools/unity_pipeline/pipeline.py player
python tools/unity_pipeline/review_arenas.py --arena traps --mode reference --mode traps-approach --mode traps-obelisk --mode traps-ground --mode traps-edge --mode overview --mode traps-break --glcore --frames 20 --out art-review/sanctuary-depth/final
python tools/unity_pipeline/review_arenas.py --arena island --mode reference --mode ground-detail --mode composition --mode destruction --glcore --frames 20 --out art-review/sanctuary-depth/final
unity/Builds/BrawlArcano.x86_64 --arena=traps --review=traps-camera --capture="$PWD/art-review/sanctuary-depth/final-camera/impact.png" -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -force-glcore
python tools/unity_pipeline/review_sanctuary_depth.py
```

O relatório comparativo precisa do baseline nativo e da inspeção física antes da alteração; o script não inventa dados quando faltarem.

## Evidência e resultados

[Contato neutro antes/depois](media/sanctuary-camera-comparison.webp) · [Santuário antes/depois](media/sanctuary-depth-comparison.webp) · [Escala na Cidadela](media/citadel-scale-comparison.webp) · [Concept e jogo](media/sanctuary-depth-concept.webp) · [Física/ruína](media/sanctuary-depth-physics.webp) · [Modelos Blender](media/sanctuary-depth-gateway.webp) · [Inspeção dos colliders](media/sanctuary-depth-inspection.json).

- O baseline artístico/físico é `7fc1faa`. No contato real do fogo neutro, distância ao olho de **0,6709 m em ambas as execuções**. O proxy de pixels luminosos quentes na região fixa esquerda (735×620; não é porcentagem exata de oclusão) atingiu 58,56% no baseline; a terceira montagem mantém as partículas/silhuetas perto do olho com pico de 8,75% nessa região. O disparo, a confirmação, o contato e o movimento de câmera são reais. [Relatório](media/sanctuary-camera-report.json).
- As seis impressões digitais de terreno/terraços são idênticas às do prefab anterior. Cidadela, 1.255 pedras visuais, 120 setores, 53 estruturas, 731.243 triângulos instanciados (697.628 anteriormente). Santuário, 1.928 pedras, 87 setores, 27 estruturas, 353.478 triângulos instanciados (208.322 anteriormente). Os 12 recortes CC0 de falésia e os apoios inferiores permanecem filhos de setores. A terceira montagem corrigiu especificamente a compensação do tamanho de lanternas montadas em estágios FBX; o teste verifica suas dimensões reais no prefab.
- Unity 6000.3.30f1: **11/11 EditMode e 32/32 PlayMode (43 testes aprovados)**; 254 verificações C# do núcleo, 81 arquivos analisados com Roslyn sem erros sintáticos. 624 ativos catalogados (228 modelos/330 texturas), verificação de hashes aprovada. Build Linux nativo de 583.417.472 bytes. O aumento de tamanho dos meshes detalhados é registrado como baseline da próxima fase de otimização, solicitada pelo usuário.
- As seis arenas foram recapturadas no executável final. Seis magias reais foram recapturadas (17 fases; fogo, meteoro, água, tempestade, gravidade e barreira), preservando voo/impacto/aftermath, 4–14 marcas e estágios reais de ruína. [Galeria](media/camera-clearance-spells.webp) · [Relatório de magias](media/camera-clearance-spells-report.json). Os impactos distantes mantêm a leitura de combustão, ondas, campo e barreira; o limite de câmera não elimina a magia.
- OpenGLCore/llvmpipe 1280×720: mediana de referência do Santuário 214,8 → 312,9 ms e da Cidadela 386,8 → 422,3 ms. A passagem acrescentou detalhe geométrico e luz, com custo claro no renderizador de software; as medidas de antes/depois da composição não são um benchmark controlado em GPU. [Galeria atual](media/six-arena-current-comparison.webp), [relatório de câmeras](media/sanctuary-depth-report.json).
- A composição periférica agora tem fundações; o ângulo técnico externo da borda ainda intercepta parte de uma montanha cenográfica distante. As pranchas continuam mais densas em formas e efeitos, portanto a meta de fidelidade permanece aberta. Próxima solicitação expressa: otimização de desempenho/tamanho, presets Batata/Médio/Alto e automação de previews/build/testes; depois retomar a lapidação artística, perfil de GPU física e áudio.
