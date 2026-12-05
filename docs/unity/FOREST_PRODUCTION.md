# Floresta Arcana — carvalhos ancestrais, ruína aberta e solo vivo

[Concept aprovado](../reference/six-arena-mood-sheet.png) · [Matriz de fidelidade](FIDELITY_TARGETS.md)

## Intenção artística

A referência pede uma floresta antiga e densa, com raízes no primeiro plano, arcos enraizados, cristais suspensos, musgo e pedras envelhecidas, cogumelos âmbar e luz dourada filtrada. A primeira composição tinha muitas árvores semelhantes de biblioteca, pavimento com juntas muito abertas, pouca escala no ponto focal e fundo esverdeado pouco profundo. A segunda produção diferencia as árvores monumentais da vegetação de fundo, recupera uma linguagem de ruína sagrada e mantém as passagens físicas.

## Modelos de produção

O kit gera dez FBX nativos reimportáveis (96.144 triângulos combinados), todos com UV, normais finitas e zero triângulos degenerados após reimportação. Os dois derivados da árvore CC0 01 perderam um único triângulo de cap durante a reimportação FBX; ambas as contagens são registradas e a validação recusa perda maior que dois, qualquer face degenerada ou orçamento excedido.

| Modelo | Função |
|---|---|
| `hero_forest_oak` | 46.352 triângulos; carvalho autoral com tronco contínuo retorcido, raízes e contrafortes de madeira, galhos sinuosos e folhas dobradas de sete vértices. Quatro estágios reais de ruína. |
| `hero_forest_pier` | 3.432 triângulos; cantaria, nervuras, entalhes, cristal e musgo nas cornijas; quatro estágios. |
| `forest_split_vault` | 212 triângulos; metade de arco aberto, fragmentos reais de aduelas, guarnição e musgo. |
| `forest_reliquary` | 1.020 triângulos; relíquia levitante com cristal ciano, anel e suporte de bronze quebrado. |
| `forest_tree_medium_1/2` | 5.119/5.441 triângulos; geometria de tronco e galhos, UV e hierarquia de dano preservadas a partir dos derivados CC0 de `island_tree_01/02` (Poly Haven). Redução para uso como árvores jogáveis. |
| `forest_tree_low_1/2` | 2.000/2.321 triângulos; derivados leves para árvores distantes: amostragem de grupos inteiros de folhas e redução dos galhos. |
| `forest_grove_1/2` | 14.000/16.247 triângulos; sete árvores de baixa resolução unificadas em uma malha com seus materiais originais. Cenografia, não cobertura. |

As árvores médias mantêm as formas e o atlas de folhas originais; remover objetos-folha inteiros em vez de simplificar arbitrariamente os triângulos evita pontas rasgadas. A folha é ampliada dentro de cada nível de detalhe para conservar a densidade visual. Os agrupamentos são uma transformação da biblioteca **CC0** já auditada, não uma cópia de conteúdo de outro jogo. Não há serviços pagos nesta produção. O inventário registra os derivados, os hashes dos FBX que lhes deram origem e as licenças. Os oito mapas PBR provenientes de rochas e musgo, os dois mapas de nervuras autorais e o novo panorama de copa também são reprodutíveis.

## Arquitetura e terreno

- Dois carvalhos monumentais físicos, um deles com braços arqueados por cima da praça ritual. Os volumes e as bases podem ser atingidos por feitiços; copa, tronco e raízes desaparecem nos estágios apropriados e o toco corresponde ao estado de ruína.
- Seis pilares locais físicos de cantaria, dois arcos laterais abertos e duas metades independentes do arco central. Cada metade pertence ao seu próprio suporte; a relíquia central só fica suspensa enquanto os dois suportes estão intactos. O conjunto não bloqueia visualmente uma passagem livre.
- Solo de terra/rocha com folhas, juntas menores, musgo nas bordas, trilhas descontínuas, uma elevação gradual no acesso ao templo realmente incorporada ao colisor. O selo ritual de bronze e ciano é recortado às lajes de cada estágio, não um decalque flutuante.
- Raízes baixas, samambaias, rochas com musgo e cogumelos âmbar nos caminhos. Os adornos pertencem aos proprietários físicos e colapsam junto deles. A floresta distante está fora do limite jogável, sem colisões falsas.
- Os 88 objetos e os quatro spawns canônicos continuam intactos. O treino Unity tem oito volumes locais: dois carvalhos e seis pilares. Setores com árvores fixas continuam protegidos.

## Luz e animação

Material de folha com transmissão estilizada e suave animação pelo vento no vertex shader. Três pigmentos de folha do carvalho, efeitos de luz filtrada no espaço, escalas de copa distintas e panorama frio derivado dos céus CC0 previamente usados. A posição solar e o preenchimento de luz foram corrigidos após a revisão visual para iluminar relevos e pedra sem lavar a floresta inteira de verde.

## Orçamento geométrico

Na inspeção estática, a Floresta passa de **1.958.923 para 1.208.395 triângulos instanciados (−38,3%)** e de **1.263 para 1.014 renderers (−19,7%)**, mesmo acrescentando um segundo carvalho monumental. Os dezoito agrupamentos são 126 árvores distantes em dezoito malhas e a lógica de dano das árvores jogáveis permanece em grupos separados. Não é uma contagem de draw calls, visibilidade real por frame ou desempenho em GPU.

## Qualidade e reprodução

```sh
python tools/unity_pipeline/pipeline.py prepare
python tools/unity_pipeline/pipeline.py verify
python tools/unity_pipeline/pipeline.py build
python tools/unity_pipeline/pipeline.py editmode
python tools/unity_pipeline/pipeline.py playmode
python tools/unity_pipeline/pipeline.py player
python tools/unity_pipeline/review_arenas.py --arena forest --mode reference --mode forest-court --mode forest-oak --mode overview --mode forest-break --glcore --frames 20 --out art-review/forest-production/final
python tools/unity_pipeline/review_forest.py
```

Os testes verificam o orçamento geométrico, os grupos da copa, o número de árvores e arcos locais, os agrupamentos distantes sem colisor, o caminho físico, o dano por magia à árvore e os vínculos independentes dos arcos, a remoção da árvore ao destruir o setor e sua restauração.

[Comparação concept e captura nativa](media/forest-production-comparison.webp) · [Modelos Blender](media/forest-production-assets.webp) · [Dano físico](media/forest-production-physics.webp) · [Resultados da revisão](media/forest-production-report.json) · [Inspeção estática](media/forest-production-inspection.json).

A composição ainda está em evolução: qualidade de folha e casca de perto, variação natural dos troncos secundários, densidade das copas distantes, iluminação filtrada e ornamentação devem continuar sendo comparadas à prancha. O perfil llvmpipe é software, não benchmark de GPU-alvo. As decisões de jogabilidade e o playtest preservado impedem copiar literalmente a pintura como um mapa estático.
