# Origem e licenças de assets

## Assets desta contribuição
Os 80 arquivos GLB, PNG e WAV de `client/assets/art/citadel/` são contribuições originais: geometria/áudio procedurais e materiais gerados por scripts locais `tools/art_pipeline/`. A segunda revisão também usa três pinturas originais geradas especificamente para o projeto com a referência aprovada como direção, sem copiar assets externos: panorama, flagstone e sandstone, preservados em `tools/art_pipeline/source/painted/`. Os mapas finais são derivados localmente de forma reproduzível (periodização, ajuste de horizonte, normal/roughness e resolução). Não foram incorporados pesos, samples ou packs de terceiros novos. O `.blend`, geradores e fontes pintadas permanecem editáveis, incluindo as novas construções originais e os fragmentos da Cidadela viva. A imagem de referência em `docs/reference/citadel-concept.png` é conceito (não screenshot nem textura runtime). A licença indicada no manifesto (`LicenseRef-Original-Project`) é um identificador local para contribuição original; o responsável decide a licença pública do código e assets, e deve verificar as condições de publicação dos outputs e dependências. Não impor uma licença nova ao repositório, que não contém LICENSE raiz. O manifesto registra hash de cada recurso e, quando aplicável, hash da pintura-fonte.

## Familiar arcano jogável

`arcane_familiar.glb` e `familiar_staff_fp.glb` foram modelados de forma original com Blender Python local (`tools/art_pipeline/familiar.py`). Incluem anatomia, roupas, fisionomia, rig, materiais e mão de três dedos própria; não incluem nenhuma malha, textura, esqueleto, animação ou outro asset de YAPYAP ou dos candidatos pesquisados. Os dois novos modelos usam o mesmo identificador local de contribuição original; o arquivo Blender editável, os números de geometria e o manifesto SHA-256 estão versionados.

## Ilustrações originais de feitiços

Os 24 WebP de `client/assets/art/spells/` são pinturas originais AI-assisted produzidas para Brawl Arcano conforme direção de arte própria, sem reutilização de imagens, personagens, emblemas ou designs de outros jogos. Quatro PNGs-mestre intactos em `tools/art_pipeline/source/spell_art/` e o script de recorte preservam a fonte. O `docs/spell_art_manifest.json` registra por feitiço caminho, hash, região na folha e a licença local de contribuição original. Os SVGs legados continuam vinculados aos seus créditos originais e servem só de símbolos de categoria/fallback.

## Identidade do HUD e tipografia

- Os quatro PNGs em `client/assets/art/hud/` são pinturas originais AI-assisted dirigidas para a identidade Brawl Arcano. A folha-mestre transparente está em `tools/art_pipeline/source/hud_art/ornaments.png`; `hud_art.py` recorta e redimensiona sem alterar o desenho. Não são imagens extraídas de YAPYAP, R.E.P.O. ou de outros jogos. O manifesto `docs/hud_art_manifest.json` preserva origem e hashes.
- **Marcellus Regular**, Brian J. Bonislawsky / Astigmatic: [distribuição oficial Google Fonts](https://github.com/google/fonts/tree/main/ofl/marcellus), SIL Open Font License 1.1. TTF original e texto integral em `client/assets/fonts/Marcellus-OFL.txt`.
- **Alegreya Sans Medium**, Alegreya Sans Project Authors / Huerta Tipográfica: [distribuição oficial Google Fonts](https://github.com/google/fonts/tree/main/ofl/alegreyasans), SIL OFL 1.1. TTF original e texto integral em `client/assets/fonts/AlegreyaSans-OFL.txt`. As duas fontes permanecem sem modificações e podem ser redistribuídas com os seus avisos OFL.

## Grimório físico da tela inicial

`client/assets/art/grimoire/open_grimoire.webp` e `gold_plate.webp` são pinturas originais AI-assisted criadas para a identidade do projeto seguindo a direção de arte do usuário. As duas imagens não contêm texto, logo ou interface de terceiros e são apenas objetos decorativos sobre os quais a Godot desenha os controles funcionais. Fontes originais em `tools/art_pipeline/source/menu_art/`, recortes gerados por `menu_art.py`, manifesto `docs/menu_art_manifest.json`.

## Passos e aterrissagens

Os três WAVs adicionais (duas variações de passo e um impacto ao pousar), oito impactos elementais e três assinaturas sonoras dos rituais são sínteses originais determinísticas geradas por NumPy em `tools/art_pipeline/audio.py`, sem samples de terceiros. Os shaders, malhas procedurais e animações de clima, projéteis e muralha são originais no código.

## MenuKit fornecido pelo usuário
O ZIP foi recebido diretamente e apenas `godot/arcano_menu/` foi incorporado como `client/arcano_menu/`. A logo e a versão leve são os PNGs originais sem redesenho; o kit declara origem original para símbolo, aura, áudio sintetizado e código. Veja hashes e contrato em [MENU_INTEGRATION.md](MENU_INTEGRATION.md). A referência de marca e direitos comerciais são de responsabilidade do titular do projeto.

## Existentes (auditados no commit base)
| Recurso | Origem/licença | Ação |
|---|---|---|
| Elemental Magic FX Free (Binbun3D) | https://binbun3d.itch.io/elemental-magic-fx — CC0, licença em `client/assets/BinbunVFX_Vol2/ElementalMagicFX/license.txt` | Mantido. Crédito voluntário Binbun3D. |
| Ícones de magias | https://game-icons.net — CC BY 3.0 conforme README original; Lorc, Delapouite e outros | Mantidos; preservar crédito. Antes de lançamento comercial identificar o autor/URL individual dos oito SVGs e registrar eventuais modificações. |
| Obssidian Free Combat VFX | https://obssidian-art.itch.io/ — licença de uso comercial no produto integrado, proíbe republicação do código-fonte inclusive modificado | Removido do working tree da contribuição e incluído em `.gitignore`; `PackFx` consulta existência e usa VFX procedural original quando ausente. Usuários licenciados podem instalar a própria cópia local. |
| Colyseus Godot SDK GDExtension 0.18.10 e dependências do servidor | https://github.com/colyseus — distribuição do SDK, dependências via `package-lock.json` | Preservados. Confirmar licença/avisos da distribuição exata do SDK e dependências antes de exportar jogo comercial. |

**Histórico e publicação:** o commit base público contém o pacote Obssidian original. Remover os arquivos da árvore atual não remove seu conteúdo do histórico anterior. Não criar/push de fork público nem redistribuir uma cópia do histórico que contenha o pacote enquanto o dono não confirmar autorização de distribuição ou disponibilizar uma base limpa. Não reescrever o histórico do dono. Uma atualização fast-forward no próprio repositório original, quando autorizada e permitida pelo GitHub, pode incluir os commits de remoção e as novas contribuições: verificar antes que nenhum objeto novo corresponda ao pacote restrito. A revisão do histórico original continua sendo responsabilidade do mantenedor.

## Imagens da documentação

As imagens em `docs/media/` são capturas do próprio Brawl Arcano ou catálogos das pinturas originais da contribuição, comprimidos apenas para leitura no GitHub. A capa editorial reúne a captura do ritual Ruptura Astral e o logotipo fornecido pelo projeto. As capturas de menu, muralha, rituais e ragdoll vêm das cenas de revisão internas; a captura de combate foi obtida durante uma partida com quatro magos (um cliente e três bots). Não foram incorporadas capturas ou artes de outros jogos.

## Geleira Partida — biblioteca alpina Unity

As superfícies oficiais Poly Haven Snow 01, Snow 02 e Rock Face 03, e ambientCG Ice003 e Ice004, são CC0 1.0; os arquivos de origem, hashes, autores e URLs estão no [lock de superfícies](../tools/unity_pipeline/third_party/glacier-alpine/surface-lock.json). Os maciços de cenário derivam de doze tiles de elevação Terrarium, com dados SRTM globais em domínio público do USGS, distribuídos via Mapzen Terrain Tiles (regiões Khumbu, Kangchenjunga e Karakoram). A geometria é redimensionada para um cenário fictício; não há reprodução de mapas fotográficos. Confira [atribuições e fontes](../tools/unity_pipeline/third_party/glacier-alpine/NOTICE.md) e [lock de elevação](../tools/unity_pipeline/third_party/glacier-alpine/dem-lock.json). Os shaders, escarpas, pingentes, altar e adaptação artística são contribuições originais, não assets de outro jogo.

## Cajado Relicário do Guardião — materiais Unity

[Dark Wood](https://polyhaven.com/a/dark_wood) e [Metal Plate 02](https://polyhaven.com/a/metal_plate_02), texturas oficiais Poly Haven CC0 1.0, constituem as fontes de madeira, bronze graduado, dourado e pátina. Autoria, URLs, MD5 e SHA-256 de oito arquivos constam no [source-lock](../tools/unity_pipeline/third_party/staff-surfaces/source-lock.json). O modelo e a adaptação de materiais, shader óptico, efeito de concentração e UI vetorial são autoria do projeto; a concept é apenas referência. Lã, couro e mineral reutilizam os recursos previamente auditados.

## Unity — produção de relevo da Cidadela

Quatro novas fontes oficiais Poly Haven **CC0-1.0**: [Sandstone Cracks](https://polyhaven.com/a/sandstone_cracks), [Rock Boulder Cracked](https://polyhaven.com/a/rock_boulder_cracked), [Rock Pitted Mossy](https://polyhaven.com/a/rock_pitted_mossy) e [Rocky Trail 02](https://polyhaven.com/a/rocky_trail_02). Arquivos originais 1K, autores, URL de cada mapa, tamanho, MD5 do provedor e SHA-256 em [source-lock.json](../tools/unity_pipeline/third_party/citadel-surfaces/source-lock.json) e [NOTICE](../tools/unity_pipeline/third_party/citadel-surfaces/NOTICE.md). Dezesseis derivados de cor, normal, AO e roughness são graduados deterministicamente pelo projeto, não usam a concept como textura. A nova coluna e arcos são geometria original; os tufos/rochas/raízes reutilizam somente a biblioteca CC0 previamente auditada. Não há novo asset com licença territorial ou não comercial.

### Unity — escarpas do Templo Vulcânico
O scan [Coastal Cliff 01](https://polyhaven.com/a/coastal_cliff_01), por Rob Tuytel e Rico Cilliers, é CC0 1.0. Originais de geometria glTF/BIN e mapas 1K têm URLs e hashes em [source-lock](../tools/unity_pipeline/third_party/volcanic-cliff/source-lock.json); [NOTICE](../tools/unity_pipeline/third_party/volcanic-cliff/NOTICE.md). Três recortes Blender preservam UVs e quatro derivados de superfície preservam os insumos CC0. O campo numérico de fissuras, a bacia e as cascatas são autoria do projeto, sem usar artes de terceiros não auditadas. Sem restrições de uso territorial ou comercial.

### Unity — ardósia/lichen do Santuário
Oito derivados de material usam os scans tileable CC0 `rock_boulder_cracked` e `rock_pitted_mossy` já registrados em [citadel-surfaces](../tools/unity_pipeline/third_party/citadel-surfaces/NOTICE.md) e no [lock](../tools/unity_pipeline/third_party/citadel-surfaces/source-lock.json). A montagem de escarpa reaproveita os três recortes de [Coastal Cliff 01](../tools/unity_pipeline/third_party/volcanic-cliff/NOTICE.md), sem outra cópia da fonte; os plintos e fragmentos usam a biblioteca licenciada KayKit. A geração registra os hashes exatos dos insumos e derivações. Não há novo recurso com restrição de uso comercial ou territorial.

### Eventos ao vivo (Unity)

As malhas procedurais dos Leviatãs e fitas de vento, shaders de apresentação e clipes sintetizados em runtime são autoria do projeto (`unity/Assets/BrawlArcano/VFX/LiveEventMesh.cs`, `LiveEventAudio.cs`, `Art/Shaders/CloudLeviathan.shader` e `SkyWind.shader`). Reutilizam o campo volumétrico e materiais de autoria já inventariados; não houve importação de fonte/asset externo, gravação de animal, modelo proprietário ou API de geração paga. A biblioteca de 624 assets permanece com a mesma proveniência.

Cidadela: anéis, estrelas, rastros orbitais e quatro relíquias procedurais (bule de porcelana, sino de bronze, lamparina e ampulheta) são recursos autorais em `CelestialEventMesh.cs`, `FestivalRelicMesh.cs`, `CelestialEvent.shader` e `LiveEventSky.hlsl`. Os materiais reutilizam as chaves do cajado próprio e três novas cores URP; áudio sintetizado em `LiveEventAudio.cs`. Nenhum download novo ou ativo de arma/jogo proprietário. A biblioteca licenciada continua com 624 entradas.

Fenômenos e ults v2: as novas geometrias e sons são autorais, gerados deterministicamente em runtime (arquivos `GlacierEventMesh.cs`, `GlacierLiveEventVisual.cs`, `VolcanoLiveEventVisual.cs`, `ForestLiveEventMesh.cs`, `ForestLiveEventVisual.cs`, `ForestAdornFollower.cs`, `SanctuarySpectralMesh.cs`, `SanctuaryLiveEventVisual.cs`, `RitualWeatherVisual.cs` e seus shaders/HLSL registrados no ProjectBuilder). A miragem lunar usa a textura própria/licenciada já catalogada, sem nova importação. A segunda família de relíquias estende `FestivalRelicMesh.cs` e usa o shader autoral `FestivalPrecision.shader`. Não contém armas reais, assets de jogos proprietários, biblioteca paga, serviço externo ou novo download. A procedência dos 624 arquivos de biblioteca não foi alterada.

### Curto-circuito da Realidade e passagem contextual

Malhas dos dois equipamentos de luz, poses de inspeção/ação, apresentação óptica e síntese sonora eletrônica: fontes procedurais originais deste projeto, sem assets de armas reais, animações proprietárias ou gravações externas. Reuso de materiais do cajado/Feira já registrados. Geleira e Santuário reutilizam exclusivamente o relevo DEM, PBR CC0 e peças arquitetônicas já inventariados; não houve novo download integrado neste checkpoint. Candidatos pesquisados para uma próxima passagem constam em [Anomalias](unity/CHAOS_ANOMALY.md) e não integram a distribuição deste build.

### Expansão das anomalias globais

Redesenhos dos aparatos de energia e luz, âncora visual da malha, gestos e efeitos de seleção/disparo fictício, glifos de manuscrito, marcas e portais: fontes autorais procedurais, incluindo shader e síntese sonora local; reutilizam materiais já licenciados. Nenhum modelo ou procedimento de arma real, ativo/animação proprietária de outro jogo ou gravação externa foi integrado. A pesquisa de fontes comerciais gratuitas e a decisão de não importar o candidato alienígena para a assinatura contemporânea principal são documentadas no catálogo.

### Unity — Grimório 3D e HUD

Geometria, folha curva, texturas procedurais, ornamentos e clipes de navegação autorais. Reutilização de Brown Leather (Poly Haven CC0), demais materiais, pintura e fontes previamente catalogados. Nenhum novo pacote externo de armamento, assets ou animações proprietárias foi integrado.
