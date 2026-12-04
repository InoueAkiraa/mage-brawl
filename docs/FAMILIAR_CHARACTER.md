# Familiar Arcano — personagem jogável

## Conceito e integração

O avatar anterior foi substituído no jogo por uma espécie inédita do Brawl Arcano: um pequeno familiar mineral animado, de olhos âmbar expressivos, aletas laterais, focinho curto, mãos de três dedos mais polegar, capuz curvo, roupas rúnicas e cajado. A inspiração discutida com o usuário foi a direção de fantasia excêntrica e criaturas invocadas, sem reproduzir personagens ou assets de jogos existentes. O familiar funciona em todos os seis mapas, cada um conservando a sua luz e atmosfera. O mago veterano anterior ainda decora as estátuas e serve de fallback se a nova cena não estiver disponível.

- **Malha original com skin**: `client/assets/art/citadel/models/arcane_familiar.glb`, armadura hierárquica de 17 ossos e pesos interpolados em cotovelos e joelhos. Albedo, normal e roughness de tecido/metais/roupa reutilizam os materiais da Cidadela; pele e olhos usam materiais próprios.
- **Rig**: Root, Torso, Head, HoodFold, EyeL/R, Mantle, ShoulderL/R, ElbowL/R, HandL/R, HipL/R, KneeL/R. Godot usa pose local do esqueleto importado. O cajado e o orbe seguem o osso HandR através de BoneAttachment3D.
- **Estados**: respiração, piscadas com fase por personagem, passada articulada, flexão dos joelhos, pose aérea local e remota, conjuração com os dois braços, oscilação do capuz e manto, reação visual ao impacto. A roupa preserva cores de equipe separadas da cor elemental. Sem alteração em colisão, atributos, regras, dados de spells, protocolo ou servidor.
- **Primeira pessoa**: `familiar_staff_fp.glb` conserva cajado/gema e os pontos de animação de CameraRig; a mão tem os mesmos três dedos e materiais do familiar. A posição do viewmodel foi ajustada para mostrar a mão sem encobrir a mira. A altura de câmera continua em 1,62 m; a cápsula mede 1,8 m com raio 0,45 m.
- **Orçamento**: 6.984 triângulos para a malha de pele/vestes; 8.056 incluindo cajado e orbe de mundo. FP: 3.948 triângulos para a mão e cajado, além de orbe/tassel já existentes. Ambos sob seus limites. 17 ossos, 17 superfícies de material; LOD pela importação Godot. Não há dependência ou download novo.

## Edição e regeneração

```sh
blender --background --factory-startup --python tools/art_pipeline/familiar.py
python3 tools/art_pipeline/pipeline.py validate --write-manifest
python3 tools/art_pipeline/pipeline.py check-game
npm --prefix server test
```

Fonte editável: `tools/art_pipeline/source/familiar.blend`. Gerador canônico: `tools/art_pipeline/familiar.py`; `generate models` também o executa. O arquivo fonte possui a malha skinned, esqueleto nomeado e viewmodel separado. Preserve os nomes dos ossos e os pivôs em metros para não deslocar o cajado. O manifesto valida 17 ossos, pesos e UVs em todas as primitivas. O teste de regressão verifica o rig importado, o vínculo de HandR/orbe, animação de cast e piscada, materiais distintos das equipes e o modo primeira pessoa shadow-only.

## Revisão visual

Capturas in-engine (sem imagens conceituais), Mobile / Vulkan em 1280×720. Na nuvem, llvmpipe em CPU; valores de FPS não são medidas do hardware alvo.

```sh
# Em um display gráfico e com driver Vulkan disponível:
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 1280x720 res://tests/visual_review.tscn -- --arena=island --view=character --pose=idle --output=art-review/familiar/idle.png
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 1280x720 res://tests/visual_review.tscn -- --arena=island --view=character --pose=cast --output=art-review/familiar/cast.png
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 1280x720 res://tests/visual_review.tscn -- --arena=island --view=character --pose=run --output=art-review/familiar/run.png
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 1280x720 res://tests/visual_review.tscn -- --arena=island --view=character --angle=back --team=3 --output=art-review/familiar/back.png
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 1280x720 res://tests/visual_review.tscn -- --arena=island --view=ground --output=art-review/familiar/first-person.png
```

Para revisão estática, `--pose=cast` congela apenas a pose e brilho do orbe depois da amostragem, sem um flash estourado na câmera próxima. O teste de gameplay usa o evento real `play_cast`. Os arquivos de revisão ficam fora do Git.

## Validação desta revisão

- Manifesto e orçamentos: 66 assets originais, 8.056 triângulos para o familiar completo, 179.692 para a estimativa conservadora do kit da Cidadela.
- `check-game` passou: seis arenas, rig/24 variantes de feitiço, menu, destruição/restauração e TypeScript. O teste estendido também foi reexecutado após verificar a passada, flexão do joelho, mão em primeira pessoa e correspondência de equipe.
- `npm --prefix server test`: PASS.
- `gameplay_probe.tscn` no renderer Mobile com servidor local e três bots: PASS, 4 personagens, 66 impactos, 34 hits, 6 estruturas destruídas, 2 respawns. Captura `art-review/familiar/gameplay.png`. A ferramenta de revisão ainda emite o aviso preexistente de limpeza de ObjectDB ao encerrar o jogo, sem falha nos testes.
