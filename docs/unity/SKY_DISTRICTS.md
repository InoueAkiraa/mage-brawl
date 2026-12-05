# Ruínas Celestes — cidade suspensa e escarpas

A concept autoral apresenta cantaria dourada, escadas, arcos em profundidade, jardins tomados pela hera e uma cidade que parece ter sido rompida pelo vento. A arena existente tem 9 pisos (5 estáticos, 4 móveis), 29 estruturas e 76 setores físicos. A passagem preserva a travessia descontínua, as plataformas móveis, o cabo de guincho, os degraus reais, as zonas de queda, os estados de dano e o gameplay.

## Produção

A fonte Blender `sky_production.py` passou de três ilhas cônicas muito similares a três distritos com silhuetas verdadeiramente distintas:

1. **Claustro de peregrinação:** duas arcadas, torre/finial de bronze, dois patamares, escadaria e hera nos capitéis.
2. **Aqueduto interrompido:** dois vãos inteiros, um semivão, cornija quebrada, parapeito e braço de ponte partido. Não comunica com nenhum piso jogável.
3. **Templo dos ventos:** arco partido, instrumento com geometria real, escadaria sobe por patamares e vegetação quebra a cantaria.

Os recifes têm seções fechadas, estratos horizontais e falhas assimétricas. As escarpas nas ilhas jogáveis deixam de ser uma repetição de colunas hexagonais; suas lâminas de calcário, raízes, juntas verdes e terraços abaixo do piso pertencem ao setor físico existente. Adição de 20 pequenas samambaias dos modelos CC0 já licenciados junto às bordas estáticas, evitando spawns e coberturas, sem collider. Não se criou uma textura/asset proprietária, uma ponte falsa ou uma nova passagem.

Os 18 conjuntos cenográficos foram recompostos em seis grupos de três profundidades e andares verticais. Um teste usa a AABB real para exigir separação de pelo menos quatro metros além do raio jogável; as águas também não têm collider. Seis cascatas partem agora da malha nomeada `SkySpillwayMouth` exportada do Blender, não de uma altitude aproximada. A água se dissolve no mar de nuvens. As cinco nascentes das plataformas físicas continuam vinculadas ao dono do setor.

| FBX | Antes (triângulos) | Agora no Blender e Unity |
|---|---:|---:|
| sky_limestone_cliff_1 | 1.942 | 1.618 |
| sky_limestone_cliff_2 | 1.942 | 1.618 |
| sky_scenic_island_1 | 4.622 | 6.258 |
| sky_scenic_island_2 | 4.138 | 5.970 |
| sky_scenic_island_3 | 4.706 | 6.134 |

Na primeira importação piloto, o Unity detectou polígonos não planares e descartou algumas faces. **A correção não foi esconder os avisos:** os cinco FBX são triangulados explicitamente no Blender e a fundação compara a soma real de triângulos importados com o inventário de produção, abortando se houver discrepância. Todos os cinco no build final coincidem exatamente; os outros seis FBX da família preservam suas contagens. UVs, normais finitas e zero faces degeneradas foram validados na reimportação Blender.

## Iteração nativa incremental

```sh
python tools/unity_pipeline/pipeline.py refresh_sky_geometry
python tools/unity_pipeline/dev.py build --reuse-prepared --fast-build
python tools/unity_pipeline/dev.py preview --fast-build --arena sky --mode sky-district --glcore
python tools/unity_pipeline/dev.py preview --fast-build --arena sky --mode sky-drain --glcore
```

O refresh gera os 11 FBX em diretório temporário, checa a associação exata ao catálogo, fontes e hashes e verifica os 624 assets; a receita é compartilhada com `prepare`. Alterar a quantidade de membros exige preparação integral. O Builder comprova a paridade Blender/Unity. A revisão isolada dos FBX com `review_model.py` utiliza os mapas de calcário e estratos existentes; o resultado do jogo vem do player, não do render de estúdio.

## Orçamento, luz e validação

A inspeção real do Céu passa de 490.446 para 507.535 triângulos instanciados, 512 → 550 renderers, 120 → 140 colocações licenciadas. O relevo geológico repetido ficou mais barato (cada escarpa -16,7% de triângulos); a margem foi usada nas silhuetas e hera da cidade, nas bocas de água e nos detalhes das bordas. As outras cinco arenas têm inspeção de geometria idêntica. Não houve mudança em setores, estruturas, contagem de lajes ou vértices de estágio e os seis fingerprints físicos são idênticos. O build release LZ4HC passou de 355.614.568 para 355.758.226 bytes (aproximadamente +0,14 MB).

A [auditoria celeste](CELESTIAL_LIGHTING.md) corrigiu também a origem das sombras, com abertura luminosa no panorama do Céu a 45° de elevação e preenchimento frio de nuvens sem uma segunda sombra. O aspecto solar e a profundidade dos três perfis permanecem. As grandes diferenças em relação à concept ainda incluem a geometria desconectada da travessia (uma regra do projeto), a densidade de superfícies arquitetônicas e a escala das massas de nuvens. Não confundir a composição nova com fidelidade completa.

### Perfis gráficos no player

| Perfil | Mediana de draw calls | Texturas de render (MiB) | Tempo mediano de frame em software |
|---|---:|---:|---:|
| Alto | 2.364 | 51,78 | 295,1 ms |
| Médio | 2.247 | 31,15 | 221,2 ms |
| Batata | 1.053 | 11,97 | 121,6 ms |

Antes, a mesma referência Alto era 2.269 draws, 653.443 triângulos enviados, 313,18 MiB de memória usada e 274,8 ms. Agora: 2.364 draws, 681.108 triângulos enviados, 313,52 MiB, 295,1 ms. Os novos modelos/vegetação e o ajuste de sombras implicam custo mensurável, enquanto Batata mantém a identidade e reduz os draws em 55,5% em relação ao Alto atual. A comparação é do **player real em llvmpipe/OpenGL Core**, não FPS de GPU física. O pacote ganhou apenas 0,14 MB.

**55 testes Unity de fato aprovados:** 19 EditMode, 36 PlayMode; 254 asserções do núcleo, 88 scripts analisados, 624 assets verificados. As escarpas seguem os quatro transportadores físicos e desaparecem/restauram com o setor. O guincho real perde cabo e roda na etapa de dano, sem bloquear a passagem; os 18 distritos não têm piso físico. Os testes e os dados do player verificam o rig de luz nos seis mapas.

![Concept e antes/depois na câmera de jogo](media/sky-districts-comparison.webp)

![Composição, bordas e horizonte nativos](media/sky-districts-context.webp)

![Guincho, dano e água da boca esculpida](media/sky-districts-physics.webp)

![Os três perfis no mesmo player e câmera](media/sky-districts-profiles.webp)

![FBX reais reimportados em Blender, separadamente do gameplay](media/sky-districts-assets.webp)

[Relatório com todos os resultados](sky-districts-report.json) · [As seis arenas atuais](media/six-arena-current-comparison.webp) · [Auditoria da luz](CELESTIAL_LIGHTING.md).
