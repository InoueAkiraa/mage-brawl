# Auditoria de luz celeste — seis arenas

A direção de uma sombra é evidência de onde vem a luz. Não basta escolher um ângulo de sol que ilumine bem o modelo: o céu, o relevo e a fonte precisam pertencer à mesma cena. Esta passagem parte dos seis panoramas **reais** usados por `ArtCatalog.Panorama`, não de uma imagem conceitual aplicada ao jogo.

## Metodologia

- Inspeção das texturas equiretangulares originais/derivadas, com leitura de patches luminosos na metade superior. Para Cidadela e Vulcão, a abertura de nuvem é difusa, não um disco solar nítido; a escolha artística representa o centro da região quente. Nas Ruínas Celestes, Floresta e Geleira, a mancha clara superior tem direção bem definida.
- O shader `SeamlessPanorama` usa (u=.5-atan2(z,x)/(2π)+rotation/360), (v=.5+asin(y)/π). As coordenadas abaixo são UV com origem **inferior esquerda**. A direção da fonte é `-sun.transform.forward`; azimute medido a partir de +Z, girando para +X. Elevação é positiva acima do horizonte.
- `BiomeLook` agora deriva o pitch e o longitude do panorama da abertura marcada. Nas quatro cenas de céu difuso, mantém-se o azimute artístico anterior sempre que possível; muda-se a longitude do panorama, não se inventa um segundo sol. O reflexo especular pré-filtrado é rebakeado com a mesma rotação.
- No Vulcão e Santuário, a fonte visual é respectivamente a cratera elevada/pluma incandescente e a lua geométrica texturizada. As posições são constantes compartilhadas entre o rig e `ExtremeDressing`. A abertura quente do panorama vulcânico alinha o azimute à pluma; o ângulo vertical vem da cratera física cenográfica. A lua é o emissor visível, não um ponto arbitrário no panorama violeta.
- O preenchimento representa o céu/solo espalhando luz. Continua **sem projetar sombras**. Reforço moderado de preenchimento no mapa Céu, Cidadela, Vulcão e Santuário conserva leitura de silhuetas mesmo de contraluz. O pigmento, tonalidades e outras características dos mapas permanecem próprios.

| Arena | Fonte | UV (quando há abertura) | Azimute da fonte | Elevação | Rotação da textura | Desalinhamento anterior aproximado |
|---|---|---|---:|---:|---:|---:|
| Cidadela | Abertura dourada do crepúsculo | .096, .588 | 151° | 15,84° | 153,56° | 116,6° |
| Floresta | Abertura clara acima da copa | .590, .711 | 325° | 37,98° | 157,40° | 20,0° |
| Ruínas Celestes | Abertura solar nas nuvens | .602, .750 | 38° | 45° | 88,72° | 40,8° |
| Geleira | Abertura solar fria | .598, .715 | 151° | 38,70° | 334,28° | 57,8° |
| Vulcão | Cratera/pluma em (-16, 35,6, -68) | .262, .565 (azimute da nuvem) | 193,24° | 27,0° | 171,08° | 102,9° |
| Santuário | Lua em (-30, 44, -95) | — | 197,53° | 23,83° | 105° (panorama difuso) | 102,1° |

O erro anterior é o ângulo tridimensional entre a antiga fonte direcional e a referência escolhida, não uma alegação de medição radiométrica do sol escondido em uma pintura de nuvem. Para fonte difusa a direção é uma aproximação artística fundamentada; para a lua e cratera, usa-se a posição real da cena.

## Verificação

`CelestialKeysMatchAuthoredSkyAndVisibleLandmarks` compara as quatro UVs invertidas pelo shader e as duas referências de cena com a direção do rig (tolerância 0,1°). O teste PlayMode de reentrada de todos os biomas confirma luz real, rotação, preenchimento sem sombras, cubemap e restauração após clima ritual. O modo nativo de inspeção permite observar a fonte e sombras do lado oposto, sem trocar o material ou esconder a iluminação original:

```sh
python tools/unity_pipeline/dev.py preview --arena sky --mode light-study --glcore
# ou, com display real/virtual:
python tools/unity_pipeline/review_arenas.py --mode light-study --glcore --frames 30 --out art-review/light-study
```

O JSON nativo registra origem, vetor da luz principal, elevação, azimute, longitude da textura e alinhamento com o rig. A referência de perfil ainda é a câmera de jogo. Para eventos ao vivo e futuras ults que alteram a fonte celeste, preservar esta mesma regra de direção e restaurar exatamente o rig ao fim.

As seis capturas nativas `light-study` foram realizadas no player release Linux, OpenGL Core/llvmpipe, 1280×720. Cada registro retornou alinhamento de 0,0° (na precisão da medida Unity). A revisão visual inclui contraluz da abertura do crepúsculo, sombra de copa na Floresta, fonte clara nas nuvens do Céu/Geleira, cratera incandescente no Vulcão e lua visível no Santuário. A iluminação é consistente com a fonte especificada; a posição aparente de uma abertura difusa continua sendo decisão artística.

![Seis fontes e sombras do player Unity](media/celestial-lighting-audit.webp)

[Relatório nativo e vetores do rig](sky-districts-report.json) · [Comparação com a direção artística](media/six-arena-current-comparison.webp).

### Custo observado da nova direção

Mesma câmera de referência, player release, Alto, 1280×720 e 30 frames. As contagens de sombras mudam com a direção/altura, mesmo sem mover a geometria. A revisão do Céu também acrescentou arquitetura; não atribuir todos os deltas à luz.

| Arena | Draw calls antes → agora | Memória usada mediana (MiB) antes → agora | Frame mediano de software (ms) antes → agora |
|---|---:|---:|---:|
| Cidadela | 5.936 → 6.148 | 321,61 → 322,03 | 420,8 → 418,4 |
| Floresta | 5.613 → 5.613 | 308,94 → 309,25 | 476,4 → 492,3 |
| Ruínas Celestes | 2.269 → 2.364 | 313,18 → 313,52 | 274,8 → 295,1 |
| Geleira | 3.342 → 3.345 | 312,35 → 313,17 | 286,9 → 300,1 |
| Vulcão | 2.639 → 2.114 | 310,25 → 310,26 | 324,5 → 346,9 |
| Santuário | 2.118 → 1.691 | 291,97 → 292,72 | 321,2 → 310,8 |

O perfil Alto continua com a geometria/colisão preservada. A Cidadela mantém a redução substancial sobre o baseline original pré-otimização de 8.462 draws. Variação de tempo de software não certifica FPS em GPU física. As tomadas auxiliares foram usadas para inspeção visual, não como baseline de desempenho (algumas foram capturadas durante testes do Editor).
