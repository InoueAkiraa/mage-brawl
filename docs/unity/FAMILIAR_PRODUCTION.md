# Familiar arcano — adaptação de personagem CC0 e cajado astrolábio

A revisão do jogador começou com um [estudo de direção visual](../reference/mineral-familiar-concept.png). O usuário preferiu um modelo pronto, o **Wizard Creation**, com olhos grandes e um cajado expressivo. A versão Unity usa sua silhueta de mago e a adapta a uma criatura invocada original. Goblins ficam reservados para futuros inimigos. A referência de gênero é a expressividade de criaturas pequenas, roupas de magia e humor de movimento; não são usados modelos, roupas, texturas ou personagens proprietários de YAPYAP.

## Pesquisa e seleção

Foram baixados, conferidos e inspecionados no Blender seis modelos CC0 gratuitos; não basta uma imagem de catálogo. Os arquivos temporários de comparação não entram na build.

| Modelo | Fonte/licença | Geometria/rig observados | Decisão |
| --- | --- | --- | --- |
| Wizard Creation | [Johannes Nienaber Creations](https://opengameart.org/content/wizard-creation), CC0 | 5.069 triângulos; rig 24 ossos; um clip de conjuração | Base escolhida pelo usuário |
| Wizard Lizard | [mess110](https://opengameart.org/content/wizard-lizard-0), CC0 | 15.360 triângulos; 52 ossos; 9 ações | Reaproveitar cabeça não humana; não o corpo/cauda/língua |
| Frog Guy | [Drummyfish](https://opengameart.org/content/frog-guy), CC0 | 356 triângulos; 15 ossos; sem clip | Cabeça anatômica e textura fotográfica, descartado para o jogador |
| Low Poly Goblin (Rigged) | [OpenGameArt](https://opengameart.org/content/low-poly-goblin-rigged), CC0 | 1.198 triângulos; 31 ossos | Não usar como jogador, proporção simples |
| Goblin clássico | [OpenGameArt](https://opengameart.org/content/goblin-1), CC0 | 3.648 triângulos; 57 ossos; 12 ações | Não usar como jogador |
| Goblins | [Daniel Gruginski](https://github.com/danielgruginski/Goblins), CC0, revisão `080a8e45e0fda8f1cbb269463bd9bd9b6e658b20` | 8.260 triângulos incluindo roupa; 66 ossos | **Arquivado para inimigos futuros, não importado na arena** |

A [biblioteca de fontes](../../tools/unity_pipeline/third_party/character-library/NOTICE.md) inclui o FBX de mago, a topologia de lagarto, o FBX de goblin rigado, texturas de pele/equipamento e dois clips Shaman originais. Proveniência, licenças e hashes SHA-256 registrados. O Blender abre a fonte .blend com scripts desabilitados; nenhum add-on externo instalado.

## Adaptação do jogador

- 3.827 triângulos reais da roupa, chapéu e botas do Wizard Creation foram retidos e reformatados; preservação e remapeamento dos pesos originais. O rosto e barba humanos são removidos. O chapéu é inclinado e ajustado, com contorno bordado; o colar e o medalhão são geometria nova.
- 4.788 triângulos da cabeça da criatura Wizard Lizard, redimensionados e sem língua/cauda. Olhos grandes originais com esclerótica marfim, pupila âmbar, brilho e pálpebras separadas. O total do FBX é **12.669 triângulos**, 22 ossos, 6.498 vértices de skin verificados, sem vértice sem peso, UV e normais finitas, zero degenerações no roundtrip. A altura visual inclui o chapéu; a cápsula de gameplay permanece 1,8 m × 0,45 m de raio.
- A paleta simples das fontes serve apenas para segmentar a roupa antes de gerar UVs para superfícies PBR. Três novos conjuntos de mapas: lã espinha de peixe, couro marrom e pedra viva jade com veios. CC0 [Poly Wool Herringbone](https://polyhaven.com/a/poly_wool_herringbone), [Brown Leather](https://polyhaven.com/a/brown_leather) e [Sandstone Cracks](https://polyhaven.com/a/sandstone_cracks), com mapas de 1k e hashes auditados. [Proveniência](../../tools/unity_pipeline/third_party/familiar-surfaces/NOTICE.md).
- O Builder alinha a direção real dos olhos à direção física do CharacterController. As quatro cores de personagem atuam na lã; as cores elementais atuam no cajado.

## Cajado astrolábio e game feel

O mesmo desenho tridimensional está na mão em terceira pessoa e no viewmodel. A gema facetada e suspensa foi ampliada, os dois anéis recebem suas próprias malhas e pivôs e os ornamentos pequenos giram junto com a órbita. Blender roundtrip: 8.496 triângulos na primeira pessoa, 7.580 no modelo sem mão; os dois FBX contêm as três peças móveis. O componente StaffRelic usa cor de seleção e de cast confirmado, aceleração e pulso de emissão. O shader StaffGem usa a cor como pigmento real, em vez de multiplicar uma gema turquesa estática. O objeto não cria hitboxes diferentes.

Animação em pés/quadril/joelhos, braços, olhos, pálpebras, capa e ponta do chapéu deriva da velocidade real, corrigindo a base do eixo dos ossos FBX. Cast, impacto, dash e aterrissagem usam poses sobrepostas sem atrasar a autoridade. Câmera mantém altura 1,62 m, mira imediata, suavização vertical limitada, balanço proporcional ao deslocamento e ruído de impacto centrado; o cajado é deslocado para o quadrante inferior direito. Ragdoll usa cápsulas e esfera ajustadas ao rig, quadris ligados ao torso por juntas explícitas, reação ao impulso fatal e limites de velocidade; visual cosmético, sem colisão com atores vivos e sem atingir raios de magia.

## Reprodução

```sh
python tools/unity_pipeline/pipeline.py prepare
python tools/unity_pipeline/pipeline.py verify
python tools/unity_pipeline/pipeline.py build
python tools/unity_pipeline/pipeline.py editmode
python tools/unity_pipeline/pipeline.py playmode
python tools/unity_pipeline/pipeline.py player
# Executável Linux, com sessão gráfica disponível:
unity/Builds/BrawlArcano.x86_64 --arena=island --review=familiar --capture="$PWD/art-review/familiar-production/final/familiar.png" -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -force-glcore
python tools/unity_pipeline/review_familiar.py
```

O modo de revisão usa o ator, chão, magia e autoridade física reais; não é uma cena de apresentação de personagem desconectada. A galeria comparativa exige também as capturas de base da revisão anterior e previews Blender das fontes.

## Evidência e correções de integração

- [Fontes CC0 e adaptação no Blender](media/familiar-source-comparison.webp) · [Cajado e órbitas no Blender](media/familiar-staff-blender.webp) · [Goblin guardado para futuros inimigos](media/goblin-enemy-reserved.webp).
- [Comparação do avatar no executável, frente, face, costas, corrida e conjuração](media/familiar-native-comparison.webp) · [Sequência do ragdoll](media/familiar-ragdoll-sequence.webp) · [Relatório nativo](media/familiar-native-report.json) · [Inspeção dos prefabs](media/familiar-production-inspection.json).
- A primeira revisão nativa encontrou escala FBX 100 no armature e um cajado de mundo excessivamente grande apesar dos testes iniciais passarem. O Builder agora normaliza o mount pelo `lossyScale` da mão em cada eixo; testes verificam dimensão de mundo em metros e bounds da skin. O encaixe do rosto e do cajado não modifica a cápsula.
- A gema estática da arena continuava presa à paleta turquesa; o cajado usa agora um shader dedicado `StaffGem`, que varia o pigmento, a profundidade e a emissão pela cor elemental real sem recolorir os cristais do cenário. O teste verifica o material, a emissão e a cor após cast confirmado.
- A captura de corrida escolhe uma faixa válida pelos envelopes físicos de cobertura e piso. A revisão se orienta para o sol real para mostrar a roupa e o rosto e restaura a direção de movimento. O impacto de magia e o ragdoll vêm da autoridade, e as duas etapas de queda são capturadas no player.
- Orçamento: 12,7k triângulos no personagem e 7,6k no cajado de mundo (quatro magos no máximo no treino). É expansão sobre a primeira versão de rig; LOD e perfil em GPU física serão necessários para dezenas de criaturas. Não é uma estimativa de FPS-alvo.
- Validação final: Unity 6000.3.30f1, build Linux 451.858.688 bytes, **8/8 EditMode + 26/26 PlayMode**. O avatar percorreu 3,9198 m em piso real; cast do ator e cast de raio em primeira pessoa confirmados, oito capturas, 10 rígidos e nove juntas conectadas no ragdoll. Cor amarela da gema observada durante o raio em primeira pessoa. A captura antiga e a nova têm enquadramentos distintos para corrigir a orientação invertida do modelo anterior; não é uma sobreposição pixel a pixel.
- [Seis arenas com o cajado deste build](media/six-arena-current-comparison.webp), 245 verificações C# do núcleo, 72 arquivos sem erros sintáticos, 551 ativos com hashes verificados. Capturas em llvmpipe, não teste de FPS em hardware-alvo.
