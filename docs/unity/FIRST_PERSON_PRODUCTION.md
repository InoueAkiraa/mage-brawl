# Relicário do Guardião — primeira pessoa e instrumentos arcanos

Esta passagem parte do cajado da concept do familiar aprovado, sem trocar o Wizard adaptado, copiar props de outros jogos ou modificar valores de dano, colisão, mana, velocidade, cooldown ou protocolo. O objetivo é acabamento percebido em jogo, não apenas aumentar a quantidade de polígonos.

## Modelo e materiais

- Dois FBX autorais substituem os anteriores sob as chaves existentes `hero_staff_fp` e `hero_staff_world`; 16.566 e 13.026 triângulos, 11 e 5 malhas, respectivamente. A versão de mundo não leva a mão de primeira pessoa. Os dois foram exportados/reimportados realmente no Blender e verificados por UV, normais finitas e ausência de triângulos degenerados.
- Madeira escura entalhada com veio longitudinal, ferragens forjadas em chapas de bronze chanfradas, veios e aros ornamentados, couro espiralado, cristal irregular alongado, dois anéis e pingente articulado. A gema é separada do encaixe e apresenta suspensão, brilho localizado e ótica interna dependente da posição/ângulo da visão. O shader é opaco, sem simular uma refração física de raios.
- O punho tem volumes separados de palma, três dedos e polegar, bainha de tecido dobrada e costura geométrica. Os pivôs permitem pressão discreta da pegada durante o feitiço e oscilação do pingente; não alteram o rig de 22 ossos do familiar nem sua cápsula. A mão e manga continuam com os recursos CC0 de mineral e lã já auditados.
- [Dark Wood](https://polyhaven.com/a/dark_wood) e [Metal Plate 02](https://polyhaven.com/a/metal_plate_02): scans **CC0**, 1K, quatro mapas originais cada. A biblioteca cria quatro superfícies (madeira, bronze, aresta dourada, pátina), com cor graduada, normal, AO e metallic/smoothness reais. [Atribuições e locks](../../tools/unity_pipeline/third_party/staff-surfaces/NOTICE.md). Não existe API/comércio externo em runtime.
- O shader `StaffGem` usa facetas geométricas, inclusões procedurais, deslocamento interno dependente da visão, Fresnel, reflexos e pulso elemental. Um segundo efeito local concentra luz e partículas apenas na gema no evento de conjuração confirmado; oito famílias têm padrões de concentração diferentes. Os projéteis, danos, impactos e interações continuam na simulação física de mundo. A apresentação do projétil próprio nasce menor e converge para escala integral após percorrer a distância de segurança, sem tocar raio ou trajetória físicos; o halo local duplicado foi suprimido. Volumes translúcidos reduzem a opacidade quando o jogador está dentro ou muito próximo da superfície, preservando a mira, sem remover o efeito no mundo.

## Câmera e animação

A câmera principal mantém a mira e FOV 78. O mouse acumula exatamente os deltas no alvo angular, e a apresentação converge com meia-vida de 12 ms, limitado a 4° de atraso em yaw e 3° em pitch; limite vertical ±86°. A direção de movimento usa o yaw apresentado, e a mira física continua usando o raio que o jogador vê. Translação horizontal visual limitada a 10,5 cm de atraso, altura ajustada à física e reset imediato no respawn. Sem alteração do motor CharacterController, velocidade ou alcance.

O cajado é apresentado por uma câmera URP Overlay com camada exclusiva `Viewmodel`, profundidade limpa, FOV fixo de 73° e sem colisores. A câmera de mundo nunca desenha a malha de primeira pessoa. O renderer Overlay não duplica neblina e SSAO do mundo. O último renderer da pilha resolve cor, bloom, SMAA e o acabamento permanente de pigmento uma única vez sobre cenário e cajado, antes da UI; quando a camada é desativada, a câmera de mundo volta a ser o renderer final. O material usa texturas e iluminação reais da peça. Em morte/lobby, a camada é desligada/removida. A luz pontual da gema tem alcance curto, sem sombras, somente camada do viewmodel.

Pose aditiva com gait por velocidade percorrida, balanço de mão por movimento do mouse, queda/pouso, dash, impulso, retorno e recuperação do cajado. Seis gestos — impulso, arco, varredura, bloqueio, invocação e salto — seguem o tipo de feitiço e sua intensidade. A pressão dos dedos e o pingente seguem a mesma pose, com limitação de amplitude para manter a pegada. O efeito local nunca antecipa um feitiço rejeitado pela autoridade de combate.

## HUD

O HUD de combate usa instrumentos vetoriais originais, desenhados como malhas uGUI, na paleta de metal/pátina do cajado. Vida e mana são pequenos relicários com arco de preenchimento, número e graduações; o rastro de vida perdida é visual, e o número vem imediatamente do estado. Os oito feitiços usam máscaras octogonais para a pintura aprovada, molduras pequenas, recarga radial e segundos efetivos. Só o selecionado ganha tamanho, acento e nome/estado de conjuração. Retícula de centro exato com pequenos traços escuros, relógio com filigrana e marcas reais de carga de ritual. Estados queimando, molhado, lento, congelado, atordoado e escudo aparecem apenas quando ativos. O menu/grimório mantém a arte aprovada e seus controles.

Os gráficos são resolução-independentes; a tipografia OFL Marcellus/Alegreya mantém contorno fino para leitura sob neve, lava e céu. Sem grandes barras opacas ou imagens de outra interface. O HUD fica acima do passe de mundo, sem ruído aplicado ao texto.

## Reprodução

```sh
python tools/unity_pipeline/pipeline.py bootstrap
python tools/unity_pipeline/pipeline.py editmode
python tools/unity_pipeline/pipeline.py playmode
python tools/unity_pipeline/pipeline.py player
# Dentro de uma sessão gráfica, não em -nographics:
unity/Builds/BrawlArcano.x86_64 --arena=island --review=first-person --capture=art-review/first-person-refine/native-final/keeper.png -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -force-glcore
unity/Builds/BrawlArcano.x86_64 --arena=forest --review=first-person-hud --capture=art-review/first-person-refine/native-final/forest.png -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -force-glcore
unity/Builds/BrawlArcano.x86_64 --arena=glacier --review=first-person-hud --capture=art-review/first-person-refine/native-final/glacier.png -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -force-glcore
blender -b --factory-startup --python-exit-code 1 --python tools/unity_pipeline/review_model.py -- unity/Assets/BrawlArcano/Generated/Models/hero_staff_fp.fbx art-review/first-person-refine/staff-production-blender.png unity/Assets/BrawlArcano/Generated/Textures
python tools/unity_pipeline/review_first_person.py
```

Os modos acima registram a câmera real, movimento, giro, dash, pouso, seis gestos confirmados e status de combate. Não são mockups. A validação em software não substitui teste de latência e desempenho em monitor/GPU real.

### Evidências da revisão executada

[Modelo Blender e comparação](media/keeper-staff-blender.webp) · [Antes/depois nativo](media/keeper-feel-comparison.webp) · [Seis gestos](media/keeper-six-gestures.webp) · [HUD em três arenas](media/keeper-hud-comparison.webp) · [Familiar no mundo](media/keeper-world-familiar.webp) · [Relatório de primeira pessoa](media/keeper-first-person-report.json) · [Relatório do familiar](media/keeper-familiar-report.json).

O executável Linux Unity 6000.3.30f1 (488.804.920 bytes) produziu 17 imagens de primeira pessoa: 13 casos isolados na Cidadela, dois na Floresta em 1600×900 e dois na Geleira em 1280×720. Os seis gestos correspondem a conjurações reais aceitas; movimento horizontal de 1,2677 m, atraso angular máximo de 4°, posição horizontal normalizada da gema entre 0,733 e 0,807. O familiar percorreu 3,9198 m e apresentou cast, mecanismo, queda física de 10 corpos e nove juntas. A inspeção visual corrigiu a ótica interna inicialmente opaca e oclusão pelos projéteis próprios ao nascer. 9 EditMode + 29 PlayMode, 254 verificações de núcleo e 80 arquivos C# sem erros de sintaxe. Catálogo: 592 ativos, 224 modelos e 302 texturas.

As seis arenas foram novamente capturadas no mesmo build (OpenGLCore, llvmpipe, 1280×720, 20 frames): Cidadela 337,9 ms, Floresta 483,5 ms, Céu 319,3 ms, Geleira 298,9 ms, Vulcão 283,8 ms e Santuário 233,9 ms de mediana. [Galeria atual](media/six-arena-current-comparison.webp). Não representam desempenho em uma GPU real. As imagens confirmam a melhoria de apresentação; não certificam latência percebida por um jogador ou paridade com a concept. A qualidade dos efeitos de mundo, impactos, persistência elemental, áudio em hardware e multiplayer permanecem em revisão.
