# Iluminação integrada — seis identidades, um acabamento comum

[Prancha original](../reference/six-arena-mood-sheet.png) · [Metas de fidelidade](FIDELITY_TARGETS.md)

## Diagnóstico

A revisão após a segunda passagem do Santuário (commit `4564d76`) mostrou referências muito mais profundas que as imagens da Unity: cantaria lavada por uma segunda luz direcional forte, sombras de contato fracas, pouca separação de planos atmosféricos e folhas que pareciam recortes de cor quase sólida. A URP tinha `Light.shadows = Soft` no sol, porém `supportsSoftShadows` desligado no asset de pipeline. Os reflexos não tinham um ambiente especular explícito por arena. O céu e a luz precisam continuar específicos do mapa, não um filtro escuro aplicado a todos.

## Implementação

- `BiomeLook`: fonte única de perfis artísticos independentes para Cidadela, Geleira, Vulcão, Céu, Floresta e Santuário. Luz principal com direção/intensidade, preenchimento mais moderado, três cores de iluminação ambiente, névoa distante, cor de névoa próxima, altura, exposição e contraste próprios.
- O Editor gera seis cubemaps de ambiente especular com a própria longitude/tinta dos panoramas existentes. A Unity os importa com convolução Specular, mipmaps de rugosidade e resolução máxima de 128 por face. Nenhum serviço externo, nenhum recurso licenciado adicional, nenhuma textura de concept usada. As imagens que alimentam os cubemaps estão no inventário; os cubemaps são saídas reproducíveis em Baked, não arquivos-fonte.
- Uma sombra direcional real com atlas 2048, três cascatas com distâncias ajustadas à câmera de primeira pessoa e filtro de sombra suave PCF de quatro amostras. Luzes locais continuam sem shadowmap próprio: a lava, os braseiros e o fogo da fachada aumentam o rebatimento próximo, sem alterar sua propriedade física ou damage stage.
- SSAO nativo URP de meia resolução, profundidade reconstruída (não exige novos passes DepthNormals de todos os shaders), raio de 0,38 m, quatro amostras e blur bilateral. Atua sobre a iluminação indireta e levemente sobre a direta. O céu, partículas transparentes e a aparência das magias não são escurecidos indiscriminadamente por uma multiplicação global.
- `AtmosphericVeil.shader`: perspectiva aérea em altura antes das transparências; reconstrói a posição real pelas informações de profundidade, integra densidade por altura e limita a opacidade. A cor ganha dispersão perto da direção da luz. É uma camada de apresentação, não um perigo ou mecânica.
- O mesmo passe pode reconstruir o panorama pelos raios da câmera nos pixels de fundo, sem depender das bordas triangulares da geometria do skybox. Não o aplica a modelos, lua ou cenário distante. A composição de céu é suspensa durante os rituais, permitindo o shader animado original, e restaurada quando a autoridade termina o clima.
- Folhagem recebe luz ambiente do perfil, sombras suaves, contato e transmissão quente pelas folhas. O filtro de pigmento existente continua obrigatório; não foi removido ou transformado em opção.

## Processo de validação

Em todos os seis mapas, a câmera e resolução de referência da versão anterior foram preservadas. A primeira rodada de luz aumentou o contraste, mas deixou o Santuário e Vulcão escuros e algumas copas sem detalhe. A segunda rodada calibra o preenchimento e a iluminação local, a transmissão da copa, o sol frontal nas Ruínas no Céu, habilita as sombras suaves e reduz o número de amostras de SSAO. Compare pela captura nativa, não por uma pintura retocada.

O teste EditMode verifica que há uma única instância dos três passes (SSAO, perspectiva aérea e pigmento), filtro suave, seis cubemaps distintos, mips e convolução. PlayMode troca os seis mapas (e retorna à Cidadela), verifica seu perfil de luz, ambiente e cubemap, suspende a composição de céu durante a apresentação de uma Era Glacial e confirma que o céu, a névoa e a luz ambiente retornam aos valores próprios do mapa. Os demais testes de física e mecânicas continuam exigidos.

```sh
python tools/unity_pipeline/pipeline.py prepare
python tools/unity_pipeline/pipeline.py build
python tools/unity_pipeline/pipeline.py editmode
python tools/unity_pipeline/pipeline.py playmode
python tools/unity_pipeline/pipeline.py player
python tools/unity_pipeline/review_arenas.py --mode reference --frames 20 --glcore --out art-review/integrated-lighting/final
python tools/unity_pipeline/review_lighting.py --before art-review/sanctuary-production/all-maps --after art-review/integrated-lighting/final
```

O diretório de baseline precisa ser produzido na versão anterior (commit acima), com as mesmas câmeras e renderer. As métricas de luminância são diagnóstico de exposição e contraste, **não** uma porcentagem de semelhança com a concept. O custo é medido em llvmpipe/OpenGLCore na nuvem, não em GPU-alvo. Os mapas de concept são objetivos artísticos, não screenshots literalizados.

## Resultado da segunda rodada

[Comparação das seis concept arts, antes e depois da luz](media/lighting-comparison.webp) · [Relatório](media/lighting-report.json) · [Comparação atual do executável](media/six-arena-current-comparison.webp).

| Arena | Percentil 5 de luminância antes → depois | Luminância mediana antes → depois | Tempo mediano software (ms) antes → depois |
|---|---:|---:|---:|
| Cidadela Astral | 60 → 37 | 141 → 137 | 218.7 → 313.5 |
| Geleira Partida | 74 → 42 | 160 → 156 | 156.8 → 221.1 |
| Templo Vulcânico | 24 → 13 | 111 → 101 | 200.7 → 253.8 |
| Ruínas no Céu | 53 → 24 | 174 → 171 | 177.6 → 219.4 |
| Floresta Arcana | 8 → 9 | 91 → 74 | 283.5 → 377.1 |
| Santuário das Armadilhas | 38 → 26 | 79 → 62 | 171.6 → 213.1 |

O contraste e a separação de profundidade aumentaram sem aplicar uma paleta comum. A revisão final corrigiu o excesso de preto da primeira rodada: a área quase preta do Vulcão caiu de 7,68% para 2,42%, e a do Santuário de 4,50% para 1,09%. A Floresta recuperou detalhe de folha e o chão recebeu luz dourada; as Ruínas no Céu voltaram a ter a frente dos arcos iluminada. A linha vertical de rasterização visível na captura de referência da Geleira desapareceu nesta captura em OpenGLCore/llvmpipe. A costura do céu animado dos rituais e outros dispositivos precisam de verificação própria.

**Custo:** os passes de profundidade/SSAO, cor e sombras aumentam a mediana em software. Não extrapolar a medida para FPS em GPU. O próximo perfil de desempenho deve separar custo SSAO, cópia de cor, foliage, sombras e transparências em GPU real; manter o acabamento pigmentado em todos os perfis. O cenário ainda requer melhor organicidade do chão florestal, densidade vertical da copa e nuvens tridimensionais, elementos monumentais e detalhe localizado nas construções, além de game feel/avatares e multiplayer integrado. Não se declara 100% de fidelidade.

## Feitiços e clima sob a nova luz

O executável confirmou os 24 feitiços originais, os três rituais com retorno ao céu/clima base e um disparo neutro do Santuário. As capturas usam o clock visual fixo de 15 Hz do harness, e não o perfil de tempo de frame das arenas. O fogo, água, raio, terra, gelo, gravidade, vento e luz continuam com suas cores e formas; o céu de Chuva do Fim, Desvio Astral e Era Glacial muda de verdade durante a apresentação do ritual.

[24 feitiços](media/lighting-spellbook.webp) · [Três rituais](media/lighting-rituals.webp) · [Nova neutra do obelisco](media/lighting-trap.webp) · [Relatório nativo](media/lighting-vfx-report.json).

## Contraste da interface no combate

A primeira captura de combate das Ruínas no Céu revelou texto que se perdia sobre o horizonte azul e a pedra clara. O HUD ganhou um contorno fino de tinta violeta no texto e no ponto de mira, sem painéis retangulares adicionais; o relógio foi afastado do centro do ornamento. O teste PlayMode verifica as 15 inscrições do HUD e a mira. Capturamos novamente a Floresta, Ruínas no Céu e Santuário com a mesma iluminação e a versão de HUD final: [comparação de leitura](media/lighting-combat-comparison.webp) · [captura ensolarada](media/lighting-combat-sky.webp). As capturas de referência (HUD desligado) e de feitiços foram produzidas no executável imediatamente anterior com a mesma implementação de mundo/renderização.

A revisão final conserva **6/6 EditMode e 23/23 PlayMode**, 245 verificações do núcleo C# e 507 ativos catalogados. Build Linux 397.426.728 bytes, Unity 6000.3.30f1. A inspeção sintática não substitui esses testes nativos. O desempenho em hardware-alvo, áudio audível, teste humano e multiplayer continuam abertos.
