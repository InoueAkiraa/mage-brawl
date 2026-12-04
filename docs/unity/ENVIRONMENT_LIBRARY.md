# Biblioteca externa e kitbash da Cidadela — segunda passagem artística

**Alvo:** a [prancha de construção](../reference/citadel-construction-sheet.png) e a [prancha de chão](../reference/citadel-ground-production-sheet.png) são a referência máxima, não screenshots. Comparar materiais, escala, relevo, silhueta, luz e composição com elas em cada iteração. A prioridade deste passe é sair da aparência de uma plataforma vazia: geometria de base detalhada, fachadas nos limites, arcos, raízes, estratos, estandartes e um observatório com escadaria física.

## Pesquisa / aquisição real

| Origem | Licença / decisão | Resultado |
|---|---|---|
| [KayKit Dungeon Remastered 1.0](https://github.com/KayKit-Game-Assets/KayKit-Dungeon-Remastered-1.0), Kay Lousberg | CC0, licença incluída; checkout oficial no commit `b0ca9bd96a8072ab36a3a5464f00ed1e06a16d07` | Download integral de **203 GLBs**. 27 módulos selecionados: arcos, paredes quebradas e ornamentadas, escadas, fundações, ruínas, pilares, estandartes, tochas e pequenos props. |
| [Poly Haven](https://polyhaven.com/license) | CC0 / uso comercial e redistribuição, API oficial; URL, autores e hash dos arquivos registrados | **10 conjuntos 3D** de origem: [Gothic Statue](https://polyhaven.com/a/gothic_statue), [Rock Moss Set 01](https://polyhaven.com/a/rock_moss_set_01), [Rock Moss Set 02](https://polyhaven.com/a/rock_moss_set_02), [Root Cluster 01](https://polyhaven.com/a/root_cluster_01), [Root Cluster 02](https://polyhaven.com/a/root_cluster_02), [Rock Face 02](https://polyhaven.com/a/rock_face_02), [Stone 01](https://polyhaven.com/a/stone_01), [Fern 02](https://polyhaven.com/a/fern_02), [Coastal Cliff 02](https://polyhaven.com/a/coastal_cliff_02), [Planter Pot Clay](https://polyhaven.com/a/planter_pot_clay). 31 variantes após separação e otimização. |
| Poly Haven — materiais | CC0 | [Medieval Wall 02](https://polyhaven.com/a/medieval_wall_02), [Mossy Stone Wall](https://polyhaven.com/a/mossy_stone_wall), [Mossy Rock](https://polyhaven.com/a/mossy_rock), todos 1K. |
| [Quaternius Ultimate Modular Ruins](https://quaternius.com/packs/ultimatemodularruins.html) / [Kenney Castle Kit](https://kenney.nl/assets/castle-kit) | CC0, alternativas pesquisadas | Não importados: provedor de download do primeiro informou quota excedida, segundo retornou 403. Usado o kit KayKit oficial como alternativa livre. |

Não houve pagamento, assinatura, asset de YAPYAP ou extração de jogos proprietários. O cache de downloads fica em `art-review/asset-library/` (não versionado). A biblioteca redistribuível e suas fontes de proveniência estão em `tools/unity_pipeline/third_party/environment-library/`: licenças, commit do upstream, URLs, MD5/SHA256 de origem, hashes dos derivados. Cada autor recebeu crédito voluntário.

## Adaptação executada

- **58 modelos reais** em FBX, todos reimportados e validados em Blender; pivô na base, escala métrica, UV, normais finitas, zero triângulos degenerados. A soma dos triângulos das malhas-fontes selecionadas era 1.759.561 e os derivados ficaram com 54.754 (antes das instâncias). Nenhuma malha individual supera 4.800 triângulos.
- Os scans são reduzidos com Decimate, conservam UVs e ganham mapas com correção de saturação, contraste e rugosidade. A arquitetura KayKit recebe novos chanfros e UV em metros, reutilizando a linguagem de cantaria e pátina autoral. Atlas KayKit usado em tecido/props, ajustado para turquesa e bronze envelhecido.
- **56 mapas** adicionais convertidos a PBR URP (base color, normal, metallic/smoothness e oclusão) em 512/1024 px. Os mapas de alvenaria mesclam texturas autorais com detalhe CC0; o acabamento evita excesso de brilho e contraste fotográfico.
- A integração offline do pipeline não depende de internet: processados versionados + manifestos. A origem e autoria de todos os recursos constam no inventário.

![Doze exemplos de FBX realmente renderizados no Blender](media/citadel-library-gallery.webp)

## Uso na cena

O Builder mantém as 37 estruturas canônicas + 12 da expansão local Unity; 120 setores de chão. As 240 colocações de biblioteca (29 modelos distintos, outros 29 preparados para futuras composições) são encaixadas semanticamente: rocha/raiz/vegetação nos plintos; guardiões e tecido nos portais; pilares decorativos e estandartes no observatório; escarpas, raízes suspensas e arcos de ruínas na periferia, ilhas distantes com silhuetas arquitetônicas.

- As estruturas jogáveis continuam com as mesmas regras de dano e etapas de ruína. Os adornos pertencem aos grupos de dano correspondentes — não sobrevivem suspensos ao colapso do suporte.
- As arcadas paisagísticas usam pilares prontos do KayKit e coroas de pedra curvas originais com 11 aduelas; o painel de arco fechado do kit ficou na reserva, substituído por vãos realmente abertos. As arcadas mais altas ficam fora do disco jogável, sobre escarpas visuais maciças claramente abaixo do piso. As faces escaneadas abertas foram combinadas com volumes rochosos fechados para que as fundações não pareçam placas soltas; os apoios se conectam à saia da ilha. Não introduzem colisores invisíveis, caminhos navegáveis falsos nem interferem na mira. Ficam anexas ao setor da borda que as sustenta. Os detalhes pequenos não são novas hitboxes.
- O núcleo reforçado do observatório ganhou **quatro degraus físicos de 18 cm** e relevo contínuo com o piso. O topo é o chão real para as consultas de altura; a torre continua destrutível, enquanto seu podium é estável por pertencer à região protegida (28 setores reforçados, 92 destrutíveis).
- Atmosfera da Cidadela: sol mais baixo, sombras longas, névoa afastada, preenchimento frio, tecido turquesa, cobre e pedra mineral, lanternas com emissão e apenas duas luzes locais sem sombra no observatório. Quatro elevações suaves nos acessos dos santuários dão relevo físico além do plinto. Os demais mapas mantêm seus perfis.

## Gerar novamente a partir das fontes (opcional)

Na raiz do repositório, com Blender 4.3+, Python/Pillow e acesso aos sites de origem:

```sh
git clone https://github.com/KayKit-Game-Assets/KayKit-Dungeon-Remastered-1.0.git art-review/asset-library/kaykit-dungeon
git -C art-review/asset-library/kaykit-dungeon checkout b0ca9bd96a8072ab36a3a5464f00ed1e06a16d07
python3 tools/unity_pipeline/fetch_environment_library.py
blender -b --factory-startup --python-exit-code 1 --python tools/unity_pipeline/adapt_environment_library.py -- art-review/asset-library tools/unity_pipeline/third_party/environment-library
python3 tools/unity_pipeline/grade_environment_library.py
python3 tools/unity_pipeline/pipeline.py prepare
python3 tools/unity_pipeline/pipeline.py verify
```

Para uso normal, basta o `prepare` da Unity (já inclui derivados versionados); não baixar novamente. Não publicar o cache ou dados de licenciamento/autenticação da engine.

## Critérios para continuar

A fidelidade máxima deve ser comprovada comparando a cena real com as pranchas, nunca colocando a concept art como textura falsa. Os modelos-base simplificam a produção de escarpas e arquitetura, porém ainda há refinamento manual de detalhe, vegetação, silhueta e materiais. Perfil GPU real continua necessário, especialmente para hardware modesto; os dados de CPU software são apenas da máquina Cloud. Os demais mapas ainda não recebem essa composição da Cidadela.

## Revisão real da segunda passagem

| Referência de produção (arte conceitual) | Cena real em primeira pessoa (Unity) |
|---|---|
| ![Prancha original](../reference/citadel-ground-production-sheet.png) | ![Observatório, degraus e arcadas reais](media/citadel-library-reference.webp) |

| Vista geral real | Ruína e buraco físico reais |
|---|---|
| ![Visão de cima](media/citadel-library-overview.webp) | ![Colapso testado](media/citadel-library-destruction.webp) |

O painel de parede arqueado do kit era fechado — as primeiras capturas de longe evidenciaram que não servia de arcada aberta. Foi substituído por dois pilares KayKit com uma coroa original de 11 aduelas de pedra, mantendo leitura do céu através do vão. Os scans de escarpa foram combinados com volumes rochosos fechados para ancorar as construções à ilha. Não se trata de inserir a pintura de referência na cena.

A engine foi compilada e executada: **3 EditMode + 4 PlayMode passaram, 241 asserções C# Core passaram**, inclusive quatro alturas reais do podium, terreno contínuo, destruição, restauração, desaparecimento de decoração junto ao setor e conjuração/impactos das oito famílias. 112 modelos e 270 entradas no catálogo da Unity. 240 colocações adaptadas; 704 renderers e 540.051 triângulos contabilizados no prefab completo (não são draw calls ou triângulos visíveis em cada frame). Build Linux real. Na mesma resolução/backend de software, o modo combate passou de 179,5 ms (primeira versão do terreno) para 190,2 ms neste passe, uma diferença de cerca de 6%; não equivale a uma medição no hardware-alvo. [Relatório JSON](media/citadel-library-report.json).

**Ainda não é 100% da concept art.** A composição ganhou escadaria, camadas de escarpas, bases, arcadas e luzes, mas a pintura apresenta massa arquitetônica mais densa, entalhes maiores, vegetação mais rica e uma silhueta de ilha mais irregular. Esses são os próximos pontos de fidelidade que devem dirigir o trabalho; performance em GPU real é um gate obrigatório. Os demais cinco mapas ainda não receberam esta segunda passagem.
