# Templo Vulcânico — produção monumental e magma em movimento

[Concept dos seis mapas](../reference/six-arena-mood-sheet.png) · [Critérios visuais](FIDELITY_TARGETS.md)

## Direção visual

A primeira passagem tinha uma fachada relativamente baixa, pilares marrons escuros, a lava com um padrão uniforme de células e escarpas que liam como fragmentos isolados. Esta produção se concentra na linguagem específica da prancha: cantaria de basalto cinza-violeta, bronzes quentes, bandeiras ferrugem, um templo com um eixo ritual e duas colunatas reais, caldeira de relevo erodido, fumaça, brasas, falhas luminosas e uma base geológica contínua.

O volume principal é um relicário fechado (uma estrutura de cobertura), não um portal atravessável com colisão invisível. As duas colunatas têm aberturas reais e ficam acima da cápsula do jogador; cada arco depende de dois pilares físicos. A escala local da fachada foi ajustada para a leitura monumental, sem modificar a arena canônica compartilhada com o servidor.

## Kit autoral Blender

| FBX | Triângulos | Função |
|---|---:|---|
| `hero_volcano_gateway` | 11.504 | Relevos, ogiva, cantaria, cornijas, bandeiras tridimensionais e selo ígneo, quatro estágios |
| `hero_volcano_column` | 2.790 | Coluna de basalto, quatro estágios |
| `hero_volcano_ward` | 3.680 | Pilares da colunata com estandartes e molduras, quatro estágios |
| `volcano_basalt_cliff_1` e `_2` | 1.042 cada | Estratos fechados, prismas de basalto e canais de magma |
| `volcano_massif_1` e `_2` | 4.232 cada | Maciços em múltiplos picos, cristas e ravinas |
| `volcano_active_caldera` | 12.800 | Cratera côncava verdadeira, borda irregular e três correntes eruptivas |

Oito modelos, **41.322 triângulos combinados**, exportados e reimportados no Blender 4.3.2, com UVs, normais finitas e zero triângulos degenerados. Os modelos stage-aware usam `RuinBase`, `DamageLower`, `DamageMiddle` e `DamageTop`. A geração não usa a concept como textura: todos os volumes e adornos possuem geometria de verdade.

A biblioteca de artistas continua aproveitada: rochas escaneadas CC0, alvenaria, módulos quebrados e cantaria adaptada. A autoria se concentra nas formas que faltavam para a identidade visual. Os quatro mapas PBR de basalto derivam das fontes CC0 já auditadas (`volcanic_rock_tiles`, `rock_face_01`, `moon_rock_01`); a textura de fluxo periódica é procedural original; o panorama de cinzas combina a fotografia CC0 previamente usada com as nuvens do panorama original da Cidadela (licença do projeto, nova gradação cromática e rotação), sem copiar céu de outro jogo. Todas as fontes e hashes constam do [inventário](asset_inventory.json) e [registro de origens](extreme-biomes-source-lock.json).

## Terreno e lava

- A base usa 60 setores originais da implementação Unity, com quatro níveis estratificados de rocha conectados por coordenadas globais. As escarpas externas, rochas, ruínas, coberturas e luzes pertencem a um setor físico; seu desaparecimento acompanha a destruição do setor.
- Nove poças mantêm exatamente os centros/raios e regras de `client/data/arenas/volcano.json`. Uma diferença poligonal recorta as lajes de cantaria ao redor da forma inscrita de 48 lados. A lava e sua borda incandescente são submalhas visuais dos três estágios do setor físico; não há decalques de perigo flutuando depois da perda de colisão.
- `BrawlArcano/MoltenLava` substitui a grade celular uniforme por campos periódicos de fluxo, correntes alongadas, crostas de basalto e variação de temperatura. São quatro amostras de textura, sem a antiga busca de nove células por pixel. A borda interna e a bacia abaixo do mapa têm parâmetros distintos de resfriamento e escala.
- O anel de aviso está **dentro** do limite de cada poça; os caminhos luminosos fora dos anéis são inscrições rituais, e os rios/canais externos estão abaixo do piso. Não foi introduzida lava decorativa perigosa em piso seguro.
- A autoridade de treino mantém 12 DPS e queimadura de 1,5 s com teste da altura dos pés; água extingue, salto evita o contato e a perda do setor remove sua superfície. Os 18 objetos canônicos, o único piso, os quatro spawns e nove perigos permanecem intactos. A expansão Unity possui cinco volumes locais (relicário e quatro pilares), total de 23.

## Nova atmosfera

Céu de cinzas quentes e violeta, luz solar quente, preenchimento frio, brasas ambientais, chamas em braseiros, uma pluma de erupção animada, caldeira com crateras e canais esculpidos. Os dez maciços distantes e a caldeira são cenografia sem colisão, explicitamente fora da arena. Não são confundidos com a superfície jogável. As alterações de iluminação são específicas deste mapa; o mesmo sistema de rituais temporários continua funcionando.

## Reprodução e revisão

```sh
python tools/unity_pipeline/pipeline.py prepare
python tools/unity_pipeline/pipeline.py build
python tools/unity_pipeline/pipeline.py verify
python tools/unity_pipeline/pipeline.py editmode
python tools/unity_pipeline/pipeline.py playmode
python tools/unity_pipeline/pipeline.py player
python tools/unity_pipeline/review_arenas.py --arena volcano --mode reference --mode volcano-approach --mode volcano-edge --mode overview --mode volcano-break --glcore --frames 20 --out art-review/volcano-production/final
python tools/unity_pipeline/review_volcano.py
```

Os testes nativos verificam a área dos triângulos do magma contra as nove áreas canônicas, ausência de lajes dentro do perigo e ausência de magma exterior indevido; os spawns e poças têm chão físico. Dano aos pilares remove o arco sustentado por dois volumes e a restauração o recompõe. A lava e a borda desaparecem com a ruína do setor, incluindo suas escarpas.

## Evidência

- [Concept, antes e depois, aproximação, borda e panorama real](media/volcano-production-comparison.webp).
- [Modelos renderizados no Blender (separados da captura de jogo)](media/volcano-production-assets.webp).
- [Basalto/lava e destruição no player](media/volcano-production-physics.webp).
- [Relatório dos frames](media/volcano-production-report.json) · [Inspeção geométrica estática dos seis prefabs](media/volcano-production-inspection.json).

As diferenças remanescentes frente à concept incluem densidade de arquitetura, nuvens de cinzas, riqueza de pequenos adornos e luz de emissão localizada. A composição 3D preserva o desenho de combate existente, inclusive as nove piscinas circulares que não aparecem assim na pintura. Esta é uma produção iterativa, não um aceite de fidelidade 100%. GPU-alvo, multiplayer online e revisão de game feel humano continuam pendentes.
