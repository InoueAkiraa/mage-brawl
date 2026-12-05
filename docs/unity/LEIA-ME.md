# Brawl Arcano — nova fundação Unity 6 LTS
**O Godot permanece preservado.** A migração foi construída em branch própria e publicada na `main` com autorização explícita, no diretório separado `unity/`. O cliente e servidor Godot seguem independentes.

## O que foi implementado
- Unity 6.3 LTS, URP, Input System, C#, ScriptableObjects, prefab/cena nativos via Editor Builder.
- Núcleo de combate que reutiliza o JSON canônico, 24 feitiços, 8 elementos, 3 grimórios e 3 rituais; treino offline FFA de quatro familiares, dano/efeitos elementais, destructibility, física e HUD artístico.
- Seis arenas acessíveis no treino e capturáveis; Todos os seis mapas receberam passagens de produção visual, terreno físico e destruição; lava e obeliscos são simulados pela autoridade local. Arquitetura, rig e macros do jogo preservados.
- Geleira Partida: novos maciços alpinos em duas resoluções, gelo estratificado e neve por laje, portal circular e dois contrafortes físicos locais; as dez superfícies e três pontes canônicas preservadas.
- 24 feitiços com formas elementais tridimensionais, assinatura de impacto, estados visíveis e três climas de ritual que se restauram ao final; parede de gelo FBX autoral, aviso projetado no terreno e limites de VFX.
- Reuso do servidor Colyseus e SDK C# reais, com schema gerado e teste ponta a ponta de transporte. O próximo trabalho é conectar a apresentação Unity à sala online.
- Templo Vulcânico: templo monumental, dois arcos com sustentação física, basalto estratificado, lava fluida com crosta e borda recortada, cratera e correntes eruptivas; nove perigos e quatro spawns canônicos intactos.
- Floresta Arcana: dois carvalhos ancestrais com estágios, ruína aberta e relíquia, solo/folhas/musgo, luz filtrada e árvores CC0 reduzidas/agrupadas.
- Ruínas no Céu: calcário estratificado e portais, degraus físicos do núcleo, cascatas e nuvens em camadas; as quatro plataformas móveis continuam reais.
- Santuário das Armadilhas: fachada gótica, degraus ligados ao piso, braseiros físicos, oito obeliscos próprios e sinais de carga/raio/mira específicos.
- Asset pipeline automatizado: 43 GLBs convertidos para FBX com Blender, 8 derivados de alvenaria e 2 módulos arquitetônicos inéditos em quatro estágios, 1 selo procedural, 609 entradas validadas (225 modelos e 318 texturas; bibliotecas CC0 documentadas), PBR, arte e áudio próprios.
- Unity Editor, Hub, CLI e Pipeline/MCP oficiais instalados/configurados na nuvem, sem serviços pagos. Unity Personal ativada com autorização do usuário; Builder, testes nativos, player Linux e capturas gráficas executados de verdade.
- Cidadela monumental: 53 coberturas (37 canônicas + 16 da expansão local Unity), guardiões com duas poses originais, quatro contrafortes, 20 blocos geológicos com raízes e runas, 10 ilhas distantes não jogáveis, cajado esculpido e material de cristal. 120 setores de terreno variável procedurais, quatro degraus reais e 228 colocações de biblioteca adaptada, colapso físico, muralhas/portais, danos graduais, VFX elementais, material CC0 adaptado e pranchas de direção artística. Observatório autoral em quatro grupos de dano, coroa cristalina emissiva, cantaria PBR e quatro compassos integrados ao terreno.

## Documentos
- [Diagnóstico técnico, matriz de port e etapas](MIGRATION.md)
- [Pesquisa de ferramentas IA, multiplayer/arte, licenças e pipeline](AI_PIPELINE.md)
- [Biblioteca CC0 baixada, adaptada e integrada](ENVIRONMENT_LIBRARY.md)
- [Direção artística, pesquisa de recursos gratuitos e nova Cidadela](CITADEL_ART_DIRECTION.md)
- [Terceira passagem: observatório e revisão real dos oito elementos](HERO_OBSERVATORY.md)
- [Produção da Floresta, Ruínas no Céu e biblioteca de biomas](BIOME_ART.md)
- [Geleira, Vulcão e Santuário: arte e regras dos perigos](EXTREME_BIOMES.md)
- [Magias: volumes elementais, parede de gelo, rituais e capturas nativas](SPELL_VFX.md)
- [Produção de trajetória, impacto e resíduos ligados à geometria real](ELEMENTAL_SURFACES.md)
- [Cidadela: relevo mineral, juntas com musgo e gemas de mundo](CITADEL_RELIEF.md)
- [Cidadela monumental: novos guardiões, contrafortes, cajado, escarpa e materiais](CITADEL_MONUMENTS.md)
- [Geleira Partida: relevo alpino real, neve, gelo e altar físico](GLACIER_ALPINE.md) · [passagem anterior](GLACIER_PRODUCTION.md)
- [Templo Vulcânico: segunda produção de cantaria, magma, colunatas e caldeira](VOLCANO_PRODUCTION.md)
- [Templo Vulcânico: crosta de basalto, rios e escarpas CC0](VOLCANIC_CRUST.md)
- [Floresta Arcana: carvalhos, ruínas e vegetação otimizada](FOREST_PRODUCTION.md)
- [Floresta Arcana orgânica: caminho de pedras, raízes físicas e dossel](FOREST_ORGANIC.md)
- [Ruínas no Céu: mar de nuvens volumétrico, arenito, hera e guinchos físicos](SKY_VOLUMETRIC.md)
- [Passagem anterior do Céu: calcário, degraus e cascatas](SKY_PRODUCTION.md)
- [Santuário das Armadilhas: arquitetura e avisos dos oito elementos](SANCTUARY_PRODUCTION.md)
- [Iluminação integrada: seis perfis, sombras, reflexos e atmosfera](INTEGRATED_LIGHTING.md)
- [Personagem: Wizard CC0 adaptado, olhos expressivos, cajado e ragdoll](FAMILIAR_PRODUCTION.md)
- [Relicário do Guardião — primeira pessoa, mão, seis gestos, resposta do mouse e HUD](FIRST_PERSON_PRODUCTION.md)
- [Auditoria do céu, fontes de luz e sombras nas seis arenas](CELESTIAL_LIGHTING.md)
- [Eventos ao vivo: catálogo e regras dos 18 fenômenos](LIVE_EVENTS_DESIGN.md)
- [Geleira, Vulcão, Floresta e Santuário: doze fenômenos e capturas](WORLD_PHENOMENA.md)
- [Feira dos Relicários: carcaças industriais originais e inspeção](FESTIVAL_V2.md)
- [Ults: antecipação, catástrofe e retorno](ULTIMATES_V2.md)
- [Validação nativa dos fenômenos e métricas dos três presets](PHENOMENA_VALIDATION.md)
- [Catálogo global de três anomalias, seleção e efeitos ópticos](CHAOS_EXPANSION.md)
- [Anomalias opcionais: primeira vertical do Curto-circuito](CHAOS_ANOMALY.md)
- [Profundidade ambiental: Geleira e Santuário](CONTEXT_REFINEMENT.md)
- [Critérios de fidelidade para os seis mapas](FIDELITY_TARGETS.md)
- [Relatório de testes, capturas Blender, Unity e limitações](VALIDATION.md)
- [Inventário de assets e proveniência](asset_inventory.json)
- [Como executar o projeto Unity](../../unity/README.md)
- [Art Bible original](../ART_BIBLE.md)

## A partir de agora
O fluxo padrão dos agentes é diagnosticar → editar fonte → gerar assets/cenas/prefabs → compilar/testar → capturar Unity → corrigir. Evitar edições manuais em Baked sem uma fonte reproduzível; usar Blender e CLI/MCP local. Não baixar modelos generativos ou recursos com licenças inadequadas; não ligar serviços pagos; não mexer na main Godot até a aprovação da equivalência.

- [Nova cantaria do Santuário, escala da Cidadela e legibilidade dos impactos](SANCTUARY_DEPTH.md)

### Grimório físico e instrumentos

[Checkpoint da nova interface, capturas e testes](GRIMOIRE_HUD.md).
