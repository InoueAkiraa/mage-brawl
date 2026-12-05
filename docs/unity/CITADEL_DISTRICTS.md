# Cidadela Astral — coroa, cantaria e a cidade suspensa

## Direção

O alvo continua sendo a [concept autoral](../reference/citadel-concept.png) e a prancha de [construção](../reference/citadel-construction-sheet.png): observatório monumental de bronze/pátina e mineral turquesa, pedra esculpida iluminada pelo crepúsculo, ruínas que pertencem a uma civilização, não uma repetição de pilares sobre um disco. A imagem não foi usada como textura ou cenário em runtime.

A revisão começou com uma tentativa de materiais e composição. As capturas reais mostraram que a coroa ainda era fina e escura e as ilhas pareciam cones repetidos. Por isso a produção voltou à modelagem 3D, em vez de aplicar somente outro filtro.

### Observatório

- Os quatro grupos visuais ligados ao dano físico continuam `RuinBase`, `DamageLower`, `DamageMiddle` e `DamageTop`. O astrolábio continua separado, ligado ao estágio real do observatório. Não aumentamos o cilindro de colisão nem os HPs.
- O compass rose recebeu aro maior, oito pequenas peças de ligadura, medalhão mais legível, molduras de porta polidas e painéis de pátina mais largos. A geometria da porta permanece lacrada.
- A coroa usa três aros inclinados com seção chanfrada, faces de bronze/pátina, dois suportes em crescente, plinto em cursos, quatro pequenos minerais âmbar e uma estrela zenital tridimensional. O cristal é uma peça facetada grande de dois terminais; a animação original de rotação mantém a leitura de instrumento astronômico.
- Ligas e pedra do observatório reutilizam os mapas existentes de bronze e cantaria, com parâmetros próprios. A radiância mineral da coroa é uma propriedade do seu `MaterialPropertyBlock`, não da textura/tela inteira. Os outros cristais conservam o shader/resposta anterior. Duas pequenas luzes de fonte mineral/âmbar não projetam sombras e desaparecem quando a estrutura perde a coroa.
- Só o perfil de luz da Cidadela recebeu um preenchimento frio ligeiramente mais forte e névoa distante mais densa. O pôr do sol e o pigmento permanente se mantêm; Geleira, Floresta, Vulcão, Céu e Santuário não recebem esta paleta.

### Cidade exterior

O modelo anterior tinha um núcleo radial que convergia a um único ponto. As três novas variantes são massas fechadas, com camadas minerais em coordenadas deslocadas, saliências horizontais e estratos partidos, suportando arquiteturas diferentes:

1. Distrito do observatório, com pequeno torreão e galerias.
2. Aqueduto horizontal, dois vãos inteiros e outro quebrado, canais e base de retenção.
3. Bastião, muralha interrompida, porta aberta e duas torres de alturas distintas.

Há dez ilhas cenográficas, em três distâncias e alturas deliberadas, com proporções distintas por distrito. Mantêm-se além da área jogável, sem collider ou sombra projetada no tabuleiro. O revestimento da massa rochosa reutiliza o mapa CC0 `library_rocksurface` e a ardósia autoral, em vez de fingir que um rochedo inteiro é parede de tijolos. Os degraus e arcos nas ilhas distantes são arquitetura visual, não passagens jogáveis.

O anel de vinte posições exteriores tem agora oito grandes arcos e doze galerias interrompidas (lancetas, cortinas quebradas e fachadas arqueadas). São os mesmos módulos CC0 do KayKit já auditados no catálogo, adaptados à cantaria da Cidadela. Cada galeria pertence ao setor físico exterior e desaparece com ele; não há colisores invisíveis ou cobertura nova.

## Produção e orçamento de assets

| FBX reimportado | Antes (triângulos) | Agora (triângulos) | Limite |
|---|---:|---:|---:|
| `hero_observatory` | 30.932 | 33.596 | 34.000 |
| `hero_orrery` | 7.012 | 8.516 | 12.000 |
| `citadel_far_monument_1` | 3.954 | 5.850 | 14.000 |
| `citadel_far_monument_2` | 3.568 | 4.760 | 14.000 |
| `citadel_far_monument_3` | 4.098 | 6.700 | 14.000 |

UVs, normais finitas e triângulos sem degeneração foram verificados na exportação/reimportação real do Blender. Nenhuma fonte externa nova foi adicionada. O inventário de proveniência passou a registrar também os hashes dos helpers compartilhados da geração. As seis outras peças de monumentos continuam com as contagens anteriores; o compass rose compartilhado por estátuas/contrafortes não foi alterado pela variação exclusiva da porta.

### Desenvolvimento incremental

Depois de alterar `hero_observatory.py` ou `citadel_monuments.py`, não é necessário regenerar os 624 assets:

```bash
python tools/unity_pipeline/pipeline.py refresh_citadel_hero
python tools/unity_pipeline/dev.py build --reuse-prepared --fast-build
python tools/unity_pipeline/dev.py preview --fast-build --arena island --mode citadel-crown
python tools/unity_pipeline/dev.py preview --fast-build --arena island --mode citadel-district
```

O refresh realmente regenera apenas onze FBX derivados desses dois scripts, verifica a identidade de membros do catálogo e as respectivas fontes/hashes. Uma mudança de membros exige o `prepare` completo. A receita é compartilhada pelo refresh e pelo preparo integral. Os novos modos de revisão são capturas da Unity, sem uma câmera ou objeto de debug no gameplay.

## Validação no executável

Baseline: `12e7e96` (terceira passagem de performance), referência High e câmeras livres do mesmo player anterior. A nova revisão foi construída para Linux x86_64, Unity 6000.3.30f1, URP, LZ4HC. A câmera de referência e resolução 1280×720 são as mesmas. O dispositivo é OpenGL Core/llvmpipe, portanto a cadência de software não certifica FPS de uma GPU física.

| Medição da referência Alto | Antes | Agora |
|---|---:|---:|
| Draw calls medianas | 5.942 | **5.936** |
| Shadow Casters medianos | 1.625 | 1.627 |
| Triângulos enviados (mediana, inclui passes de sombra) | 2.047.147 | 2.084.835 |
| Memória Unity usada mediana (MiB) | 321,3 | 321,6 |
| Mediana de frame em software (ms) | 414,1 | 420,8 |
| BuildReport (bytes) | 355.260.926 | 355.614.568 |

Os modelos acrescentaram 15.928 triângulos à inspeção da geometria visível da Cidadela (731.243 → 747.171); o número de renderers visuais continua 761. O orçamento de chamadas de desenho de Alto foi mantido e o pacote aumentou aproximadamente 0,35 MB. Nenhuma mudança de triângulos/renderers/quantidade de estruturas das outras cinco arenas foi detectada na inspeção. As seis assinaturas de colisão, contagem e malhas dos estágios de piso, setores e estruturas continuam idênticos. O batching de sombras permaneceu nos mesmos setores, e a referência nativa continuou com zero cópias CPU de malhas de estágio ativas.

**53 testes Unity aprovados** (17 EditMode + 36 PlayMode), 254 asserções Core, 88 scripts analisados e 624 assets verificados. Os novos testes verificam que a radiância não altera os demais minerais, as duas luzes desaparecem/restauram com a coroa, as galerias não têm collider e pertencem ao setor real que se destrói e retorna, as massas distantes não interceptam a área física. As medidas de desempenho são dados reais de uma execução de referência, não promessa de FPS.

Os três presets foram recapturados no mesmo player release. Alto mediu 5.936 draws / 51,8 MiB de texturas de render, Médio 5.720 / 31,1 MiB e Batata 2.887 / 12,0 MiB. A coroa e as massas arquitetônicas permanecem nos três níveis. O cenário artístico é parte do jogo e não uma opção de pós-processamento que se desliga.

## Revisão visual

![Concept autoral, referência anterior e novo jogo](media/citadel-districts-comparison.webp)

![Contexto da borda e após destruição no player](media/citadel-districts-context.webp)

![Perfis gráficos no mesmo player e câmera](media/citadel-districts-profiles.webp)

![Três FBX reimportados e renderizados no Blender](media/citadel-districts-assets.webp)

Os três modelos isolados foram também renderizados no Blender, separadamente das capturas nativas acima. A vista de destruição do player mostra a abertura de um setor de piso e a ausência do instrumento no topo. As diferenças entre a largura da torre na concept e o envelope físico real, a escala arquitetônica e a perspectiva ainda são alvos de revisão artística, não justificação para modificar arbitrariamente a colisão.

[Detalhe da coroa](media/citadel-districts-citadel-crown.webp) · [Distrito suspenso](media/citadel-districts-citadel-district.webp) · [Destruição](media/citadel-districts-destruction.webp) · [Dados completos](citadel-districts-report.json) · [Comparação das seis arenas](media/six-arena-current-comparison.webp).
