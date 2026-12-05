# Santuário das Armadilhas — arquitetura gótica, luz ritual e sinais de combate

[Concept dos seis mapas](../reference/six-arena-mood-sheet.png) · [Critérios de fidelidade](FIDELITY_TARGETS.md)

## Intenção artística

A referência é uma ruína ritual em penumbra, com portais de pedra, um grande selo circular violeta, obeliscos elementais escuros com filigrana dourada, pátio de cantaria, tochas âmbar e uma lua acima da silhueta de um claustro. Nesta passagem, a fachada deixa de ser uma parede baixa isolada; torres e arcos góticos formam uma composição em camadas, com iluminação quente e fria localizada. O selo central é um relevo fechado dentro da cobertura física, não uma abertura visual bloqueada por colisão invisível.

## Modelos e material de produção

São 16 FBX autorais, com 42.802 triângulos combinados, produzidos em Blender 4.3.2 e reimportados com UVs e normais finitas e zero triângulos degenerados.

| Modelo | Função |
|---|---|
| `hero_sanctuary_gateway` | Fachada monumental com círculo em bronze, cristal violeta, cantaria, pináculos e estandartes. Quatro estágios. |
| `hero_sanctuary_pier` | Coluna gótica com nervuras, capitéis, ouro envelhecido e runas. Quatro estágios. |
| `hero_sanctuary_brazier` | Pedestal e bacia de brasas, com quatro estágios reais. |
| `sanctuary_gothic_vault` | Arco ogival aberto, aduelas, bordas metálicas e bandeira geométrica. |
| `hero_sanctuary_obelisk_0–7` | Oito obeliscos escuros facetados: fogo, água, raio, terra, gelo, gravidade, vento e luz, com formas de selo distintas e canais iluminados. |
| `sanctuary_cloister_1/2` | Torres partidas e nichos góticos de profundidade cenográfica. |
| `sanctuary_escarpment_1/2` | Fundações rochosas de ardósia fechadas e estratificadas. |

Quatro mapas PBR de ardósia/cantaria aproveitam os conjuntos CC0 registrados de rocha e alvenaria. A lua usa uma textura equiretangular autoral de crateras combinada com detalhe mineral CC0; o céu noturno mistura as nuvens originais do projeto com a atmosfera fotográfica CC0. Não usamos pinturas de concept como textura de geometria, serviços pagos ou conteúdo de outro jogo.

## Física e legibilidade

- Os 18 volumes canônicos continuam, inclusive oito obeliscos fixos. A expansão local Unity tem nove volumes: relicário, quatro pilares e quatro braseiros físicos, total de 27. Os dois arcos laterais dependem de ambos os suportes íntegros.
- Três níveis de degrau (0,26 / 0,43 / 0,60 m) compartilham a superfície visual e o MeshCollider. Os fragmentos são recortados pelo polígono de cada setor físico, não sobrepostos por um plano inteiro. Os degraus alargam-se nos níveis inferiores: os setores centrais de spawn continuam reforçados, enquanto as alas dos degraus atravessam setores laterais destrutíveis. A perda de um setor destrutível remove seu fragmento e não deixa passagem invisível. A posição XZ dos spawns originais não muda.
- Inscrições/circuitos de bronze inscritos na cantaria, ligados aos três estágios das lajes. A fundação estratificada e as ruínas periféricas seguem a destruição. Os braseiros reais funcionam como cobertura e suas chamas/luzes desaparecem quando o topo perde o estágio.
- As canaletas estáticas e os desenhos de bronze **não** são áreas de dano. As cavidades reais surgem da destruição dos setores; não foram adicionados espinhos decorativos que parecessem perigosos sem aplicar dano, nem uma nova mecânica fora dos oito obeliscos canônicos.
- A autoridade local permanece a mesma: 0,9 s de preparação, alcance/cadência/multiplicador canônicos e magia neutra resolvida pelo sistema existente. O selo de nova marca o raio exato fornecido pelos dados e o arco luminoso avança conforme `Charge`. A mira aponta ao alvo corrente; seu pequeno marcador é apenas identificação do alvo, não raio de explosão. Partículas, luz e gravações acendem ao carregar e se apagam ao disparar.

## Atmosfera

Nuvens detalhadas, lua com crateras, penumbra azul-violeta, iluminação de contrabalanço âmbar, braseiros vivos e leve vapor no perímetro. A névoa é decorativa, não uma zona de efeito. As torres distantes ficam fora do piso físico.

## Reprodução

```sh
python tools/unity_pipeline/pipeline.py prepare
python tools/unity_pipeline/pipeline.py verify
python tools/unity_pipeline/pipeline.py build
python tools/unity_pipeline/pipeline.py editmode
python tools/unity_pipeline/pipeline.py playmode
python tools/unity_pipeline/pipeline.py player
python tools/unity_pipeline/review_arenas.py --arena traps --mode reference --mode traps-approach --mode traps-obelisk --mode overview --mode traps-break --glcore --frames 20 --out art-review/sanctuary-production/final
python tools/unity_pipeline/review_sanctuary.py
python tools/unity_pipeline/review_traps.py --glcore
```

[Concept e captura real](media/sanctuary-production-comparison.webp) · [Modelos no Blender](media/sanctuary-production-assets.webp) · [Física e destruição](media/sanctuary-production-physics.webp) · [Avisos dos obeliscos](media/sanctuary-obelisk-warnings.webp) · [Impactos neutros](media/sanctuary-obelisk-impacts.webp) · [Relatório](media/sanctuary-obelisk-report.json).

Não se trata de um aceite de fidelidade 100%. A preparação, combate e ambiente estão jogáveis no treino offline, com diferença visual e teste em GPU real ainda abertos. O Godot e servidor permanecem preservados.
