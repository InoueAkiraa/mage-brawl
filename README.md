<div align="center">

<img src="docs/media/cover.jpg" alt="Brawl Arcano — a Cidadela sob um eclipse astral" width="100%">

# Brawl Arcano

**Domine os elementos. Devaste a arena. Conquiste a vitória.**

Um jogo de combate mágico em primeira pessoa, para até quatro jogadores, ambientado em santuários flutuantes que reagem às suas magias.

![Unity 6.3 LTS](https://img.shields.io/badge/Unity-6.3%20LTS-222222?style=flat-square&logo=unity&logoColor=white)
![Godot 4.7.2](https://img.shields.io/badge/Godot-4.7.2-478cbf?style=flat-square&logo=godotengine&logoColor=white)
![TypeScript](https://img.shields.io/badge/TypeScript-servidor-3178c6?style=flat-square&logo=typescript&logoColor=white)
![Colyseus 0.18](https://img.shields.io/badge/Colyseus-0.18-7055b7?style=flat-square)
![Multiplayer](https://img.shields.io/badge/Multiplayer-1%20a%204%20jogadores-c6a469?style=flat-square)
![Em desenvolvimento](https://img.shields.io/badge/Status-em_desenvolvimento-836b9e?style=flat-square)

[**Começar a jogar**](#começar-a-jogar) · [**Grimório**](#grimório-arcano) · [**Rituais**](#rituais-de-ruptura) · [**Arenas**](#arenas-vivas) · [**Desenvolvimento**](#desenvolvimento)

</div>

---

> **Fundação Unity 6.3 LTS (em desenvolvimento):** integrada à `main` por solicitação explícita do colaborador, no diretório independente `unity/`. O jogo Godot e servidor originais permanecem preservados. Veja a [nova fundação em Unity](unity/README.md), a [comparação real das seis arenas](docs/unity/media/six-arena-current-comparison.webp), a [iluminação integrada — antes/depois](docs/unity/INTEGRATED_LIGHTING.md), a [Cidadela monumental e o cajado autoral](docs/unity/CITADEL_MONUMENTS.md), a [nova produção de relevo e minerais](docs/unity/CITADEL_RELIEF.md), a [produção de crostas, escarpas e magma do Vulcão](docs/unity/VOLCANIC_CRUST.md), a [Geleira Partida com relevo alpino real, neve e gelo](docs/unity/GLACIER_ALPINE.md), o [Templo Vulcânico monumental](docs/unity/VOLCANO_PRODUCTION.md), a [Floresta Arcana e seu caminho orgânico](docs/unity/FOREST_ORGANIC.md), as [Ruínas no Céu com mar de nuvens tridimensional](docs/unity/SKY_VOLUMETRIC.md), o [Santuário das Armadilhas](docs/unity/SANCTUARY_PRODUCTION.md) e a [nova cantaria e proteção visual da câmera](docs/unity/SANCTUARY_DEPTH.md), a [biblioteca CC0 adaptada](docs/unity/ENVIRONMENT_LIBRARY.md), o [familiar CC0 adaptado](docs/unity/FAMILIAR_PRODUCTION.md), o [Relicário do Guardião, movimento e HUD](docs/unity/FIRST_PERSON_PRODUCTION.md), os [24 feitiços e três rituais em execução](docs/unity/SPELL_VFX.md), a [produção de trajetórias e impactos nas superfícies reais](docs/unity/ELEMENTAL_SURFACES.md) e o [relatório de validação real](docs/unity/VALIDATION.md). As capturas e instruções abaixo referem-se ao jogo Godot.

### Fundação Unity — prévia no executável

Modo de treino offline jogável, quatro familiares e seis arenas. A integração multiplayer do cliente Unity ainda está em desenvolvimento; o servidor Godot/Colyseus original continua disponível. As imagens seguintes são capturas da Unity, não concepts.

<table><tr><td width="50%"><img src="docs/unity/media/keeper-keeper-idle.webp" alt="Cidadela, cajado e HUD reais da Unity"></td><td width="50%"><img src="docs/unity/media/six-arena-current-comparison.webp" alt="Seis arenas reais da Unity"></td></tr></table>

**Grimório físico e HUD da Unity** — [checkpoint funcional, capturas e testes](docs/unity/GRIMOIRE_HUD.md) · [virada de página](docs/unity/media/grimoire-leaf-native.webp) · [magias](docs/unity/media/grimoire-loadout-native.webp) · [ajustes](docs/unity/media/grimoire-settings-native.webp).

<table><tr><td width="50%"><img src="docs/unity/media/grimoire-lobby-native.webp" alt="Grimório físico em 3D na Unity"></td><td width="50%"><img src="docs/unity/media/grimoire-hud-native.webp" alt="HUD de combate com estado real"></td></tr></table>

[**Executar a versão Unity →**](unity/README.md) · [Validação e pendências](docs/unity/VALIDATION.md) · [Perfis Batata, Médio e Alto / medições](docs/unity/PERFORMANCE.md) · [Cidadela: coroa e cidade suspensa](docs/unity/CITADEL_DISTRICTS.md)
> **Revisão de produção:** [Ruínas Celestes](docs/unity/SKY_DISTRICTS.md) · [Auditoria de iluminação das seis arenas](docs/unity/CELESTIAL_LIGHTING.md) · [Eventos das Ruínas Celestes](docs/unity/LIVE_SKY_EVENTS.md) · [Eventos da Cidadela](docs/unity/LIVE_CITADEL_EVENTS.md) · [Fenômenos das quatro outras arenas](docs/unity/WORLD_PHENOMENA.md) — **18/18** · [Ults ampliadas](docs/unity/ULTIMATES_V2.md) · [Feira de relíquias v2](docs/unity/FESTIVAL_V2.md) · [Validação nativa e performance](docs/unity/PHENOMENA_VALIDATION.md).

<table>
<tr>
<td width="50%"><img src="docs/unity/media/live-volcano-comparison.webp" alt="Eventos do Vulcão em capturas reais: erupção, cinzas e nascentes invertidas"><br><b>18 acontecimentos vivos</b> — três fenômenos únicos por arena, com avisos, transformações e restauração.</td>
<td width="50%"><img src="docs/unity/media/ritual-island-comparison.webp" alt="Três ults no executável Unity"><br><b>Três catástrofes arcanas</b> — antecipação, impacto real, mudança de céu e retorno.</td>
</tr>
</table>

> Na Feira dos Relicários, até o cajado visita outra realidade: [veja as oito relíquias e os gestos de inspeção](docs/unity/FESTIVAL_V2.md). As capturas mostram o player Unity local; os modos online Godot permanecem no cliente original.

## A batalha

Em Brawl Arcano, não basta acumular dano. Controle o espaço, combine elementos, destrua a cobertura inimiga e use o cenário a seu favor. Um bom empurrão pode valer tanto quanto uma explosão devastadora.

| | |
|:---:|:---:|
| **4 jogadores**<br>Todos contra todos ou duplas 2×2 | **24 feitiços**<br>Oito elementos e um grimório personalizável |
| **6 arenas**<br>Geometria, clima e perigos próprios | **3 Rituais de Ruptura**<br>Catástrofes que transformam a partida |

<img src="docs/media/gameplay.jpg" alt="Captura do combate em primeira pessoa com cajado, HUD e arena destrutível" width="100%">

*Captura do jogo em execução. Partidas multiplayer, bots para completar a sala, ragdoll físico, cajado em primeira pessoa e efeitos elementais próprios.*

## Grimório Arcano

<img src="docs/media/grimoire.jpg" alt="Menu do grimório, mostrando as 24 magias, receitas prontas e o painel de detalhes" width="100%">

Escolha **um feitiço por elemento**, totalizando oito na sua barra de combate. O grimório explica o papel, o custo de mana, a recarga, o dano ou efeito e o contrajogo de cada opção. Se preferir entrar direto na batalha, escolha uma receita pronta:

| Grimório | Estilo de jogo |
|---|---|
| **Duelista** | Versátil: dano, mobilidade e recuperação. |
| **Guardião** | Proteção, controle de território e cobertura. |
| **Tempestade** | Pressão agressiva, combinações e ring-outs. |

<details>
<summary><b>Conheça os oito elementos e seus 24 feitiços</b></summary>

<br>

| Elemento | Identidade | Feitiços |
|---|---|---|
| 🔥 **Fogo** | Explosão, queimadura e cerco | Bola de Fogo · Meteoro · Leque de Chamas |
| 💧 **Água** | Deslocamento, extinguir fogo e molhar | Jato d'Água · Onda · Maré |
| ⚡ **Raio** | Precisão, condução e interrupção | Raio · Tempestade · Faíscas |
| 🪨 **Terra** | Demolição, impacto e defesa próxima | Rocha · Terremoto · Estilhaços |
| ❄️ **Gelo** | Lentidão, congelamento e cobertura | Estalactite · Nova Gélida · Muralha de Gelo |
| 🟣 **Gravidade** | Agrupamento, peso e repulsão | Poço Gravitacional · Repulsão · Esfera Densa |
| 🌪️ **Vento** | Arremesso, esquiva e resgate | Tornado · Rajada · Salto do Vento |
| ☀️ **Luz** | Cura, proteção e alcance | Cura · Lança de Luz · Barreira |

<img src="docs/media/spells.jpg" alt="Catálogo com as 24 pinturas originais dos feitiços" width="100%">

</details>

**Os elementos têm consequências reais.** Água apaga fogo; um alvo molhado conduz raio ou pode ser congelado; fogo descongela e derrete a muralha de gelo. Vento e gravidade favorecem posicionamento, enquanto luz permite sustentar o combate.

O objetivo do balanceamento é que cada escolha tenha uma função e uma resposta possível, sem igualar artificialmente o dano de todos os feitiços. [Leia o estudo completo de combate](docs/COMBAT_DESIGN.md) e a [matriz de custos e simulações](docs/combat-study.csv).

## Rituais de Ruptura

Três abates contra inimigos na mesma partida liberam o ritual escolhido. Pressione **R** para invocá-lo uma vez por jogador naquela partida. Os efeitos são anunciados antes de atingir o mapa: eles mudam o combate, mas não garantem uma vitória automática.

<img src="docs/media/cataclysm.jpg" alt="Comparação da Cidadela normal, sob chuva de meteoros, eclipse astral e nevasca" width="100%">

| Ritual | O que acontece |
|---|---|
| **Chuva do Fim** | Meteoros rasgam o céu, incendeiam áreas sinalizadas e destroem construções. |
| **Ruptura Astral** | Um eclipse violeta toma o céu; detritos flutuam, a gravidade de todos é reduzida e pulsos astrais lançam rivais. |
| **Era do Silêncio** | Uma nevasca cobre o piso de gelo, reduz a aderência e cria regiões glaciais temporárias. |

*Imagens capturadas na cena de revisão do renderer real. O clima retorna ao perfil original quando o ritual termina.*

## Arenas vivas

O anfitrião pode selecionar qualquer arena no lobby. A arquitetura é parte do combate: construções podem quebrar, cristais liberam ondas de choque, o gelo escorrega e obstáculos alteram rotas de ataque.

| Arena | Particularidade |
|---|---|
| **Ilha Flutuante** | Cidadela Arcana, observatório, arcadas, relicários e 37 estruturas destrutíveis. |
| **Geleira Partida** | Blocos de gelo separados por vãos e pouca aderência. |
| **Templo Vulcânico** | Lava, caminhos apertados e colunas de basalto. |
| **Ruínas no Céu** | Plataformas móveis entre ilhas separadas. |
| **Floresta Arcana** | Árvores gigantes, muita cobertura e clareiras à beira do abismo. |
| **Santuário das Armadilhas** | Obeliscos elementais que anunciam e conjuram seus próprios ataques. |

<table>
<tr>
<td width="50%"><img src="docs/media/ice-wall.jpg" alt="Muralha de gelo facetada sobre o piso da Cidadela" width="100%"></td>
<td width="50%"><img src="docs/media/ragdoll.jpg" alt="Sequência da física de ragdoll e queda independente do cajado" width="100%"></td>
</tr>
<tr>
<td align="center"><sub>Muralha de gelo com colisão e vida reais.</sub></td>
<td align="center"><sub>Ragdoll articulado: reações físicas e cajado independente.</sub></td>
</tr>
</table>

---

## Começar a jogar

### Requisitos

| Ferramenta | Versão utilizada |
|---|---|
| [Godot](https://godotengine.org/download/) | **4.7.2** (renderer Mobile; GDScript) |
| [Node.js](https://nodejs.org/) e npm | **24** |
| Git | Para obter o repositório |

O projeto inclui as bibliotecas do SDK Colyseus para Windows e Linux (x86-64). Não é necessário instalar Blender ou as ferramentas de geração artística para jogar.

### 1. Preparar e iniciar o servidor

```bash
git clone https://github.com/InoueAkiraa/mage-brawl.git
cd mage-brawl
npm --prefix server ci
npm --prefix server start
```

O servidor ficará disponível em **`ws://localhost:2567`**. Deixe esse terminal aberto.

### 2. Iniciar o cliente

Em outro terminal, na raiz do repositório:

```bash
godot --headless --path client --editor --import --quit
godot --path client
```

Alternativamente, importe `client/project.godot` no editor do Godot e pressione **F5**. No menu, preencha o nome, escolha o modo e seu grimório e entre na arena.

### 3. Começar uma partida

- O primeiro jogador da sala é o anfitrião.
- Selecione uma arena e use **Completar com bots** para jogar sozinho ou preencher vagas.
- Inicie a partida. Para testar vários jogadores na mesma máquina, abra mais instâncias do cliente.
- Na rede local, os amigos usam `ws://IP_DO_ANFITRIÃO:2567` no campo Servidor. O anfitrião deve permitir a porta 2567 no firewall. Todos precisam usar versões compatíveis.

<details>
<summary><b>Atalhos Windows e exportação do jogo</b></summary>

<br>

Os scripts `start-server.bat`, `play.bat` e `export-exe.bat` também podem ser usados. No **Prompt de Comando**, defina `GODOT` para o executável instalado, pois os scripts têm um caminho local padrão:

```bat
set "GODOT=C:\Godot\Godot_v4.7.2-stable_win64.exe"
start-server.bat
```

Em outro prompt com a mesma variável, execute `play.bat`. Para exportar, instale os templates Windows correspondentes ao Godot 4.7.2, aponte `GODOT` para o executável apropriado (preferencialmente console) e execute `export-exe.bat`.

A exportação gera `build/BrawlArcano.zip`, com o jogo e a biblioteca Colyseus. Extraia a pasta inteira. Só quem hospeda a partida precisa executar o servidor.

</details>

### Controles

| Controle | Ação |
|---|---|
| **WASD** | Mover |
| **Mouse** | Olhar e mirar |
| **Clique esquerdo / segurar** | Conjurar feitiço |
| **1–8 · Q/E · roda do mouse** | Selecionar feitiço |
| **Espaço** | Pular |
| **Shift** | Dash |
| **R** | Invocar Ritual de Ruptura quando carregado |
| **Tab** | Placar |
| **Esc** | Soltar o mouse; pressione novamente para sair da sala |

---

## Desenvolvimento

### Arquitetura

```text
mage-brawl/
├── client/              # Godot, GDScript, shaders, arte e interface
│   ├── data/            # Magias, rituais e arenas compartilhados com o servidor
│   ├── scripts/         # Combate, rede, câmera, personagens e VFX
│   ├── assets/          # Modelos, materiais, pinturas, fontes e áudio
│   ├── arcano_menu/     # Identidade visual do menu
│   └── tests/           # Regressões, multiplayer e cenas de revisão visual
├── server/              # Colyseus 0.18, Node.js e TypeScript
│   ├── src/             # Sala, schema, regras, colisões e simulação de bots
│   └── test/            # Balanceamento, smoke test e rituais multiplayer
├── tools/               # Pipeline artístico e estudo de balanceamento
└── docs/                # Game design, direção de arte e guias
```

O servidor é autoritativo para magias, mana, dano, status, estruturas, rituais, placar e bots. O cliente controla o seu movimento e renderiza o estado sincronizado. Os dois leem os mesmos arquivos JSON de combate e arenas.

### Testes e validação

```bash
npm --prefix server run typecheck
npm --prefix server test

# Regressões do cliente e validação dos assets; requer Godot no PATH.
python3 -m pip install -r tools/art_pipeline/requirements.txt
python3 tools/art_pipeline/pipeline.py validate
python3 tools/art_pipeline/pipeline.py check-game

# Estudo reproduzível de dano, mana e recargas.
python3 tools/combat_study.py
```

Os testes cobrem FFA, 2×2, destruição, seis arenas, interação elemental, muralha, câmera, ragdoll e rituais sincronizados. O balanceamento está em evolução e a validação com jogadores reais é uma próxima etapa importante.

### Documentação

| Tema | Documento |
|---|---|
| Instruções avançadas, arquitetura e campos JSON | [Guia de desenvolvimento](docs/DEVELOPMENT_GUIDE.md) |
| Balanceamento e contrajogo | [Combat Design](docs/COMBAT_DESIGN.md) |
| Direção de arte e linguagem visual | [Art Bible](docs/ART_BIBLE.md) |
| Arquitetura e magia reativa da Cidadela | [Arena viva](docs/ARENA_LIVE.md) |
| Grimório e HUD | [Tela inicial](docs/GRIMOIRE_FRONTEND.md) · [HUD](docs/ARCANE_HUD.md) |
| Personagem, câmera e reação física | [Familiar arcano](docs/FAMILIAR_CHARACTER.md) · [Movimento físico](docs/PHYSICAL_MOTION.md) |
| Pinturas das magias | [Spell Art](docs/SPELL_ART.md) |
| Geração de modelos, materiais, áudio e revisão | [Pipeline artístico](docs/ART_PIPELINE.md) |
| Perfil da renderização | [Desempenho](docs/ART_PERFORMANCE.md) |
| Origem e direitos dos recursos | [Créditos e licenças](docs/ASSET_LICENSES.md) |

> **Estado do projeto:** protótipo multiplayer em evolução. O movimento ainda é controlado pelo cliente, não há lista pública de salas nem proteção antitrapaça de produção. O perfil de desempenho deve ser validado no hardware-alvo antes de uma distribuição pública.

## Créditos e licenças

Projeto original de [InoueAkiraa](https://github.com/InoueAkiraa). A direção visual usa modelos, pinturas, shaders e sons específicos de Brawl Arcano, assim como a identidade fornecida pelo projeto.

- Ícones de elementos: [Game-icons.net](https://game-icons.net/) (CC BY 3.0; autores como Lorc e Delapouite).
- Efeitos adicionais: [Binbun3D](https://binbun3d.itch.io/elemental-magic-fx) (CC0). O pacote Obssidian é opcional e não está incluído na árvore atual; os efeitos nativos funcionam sem ele.
- Tipografia: Marcellus e Alegreya Sans, SIL OFL 1.1, textos integrais em `client/assets/fonts/`.
- Rede: [Colyseus](https://colyseus.io/) e SDK para Godot.

Consulte [ASSET_LICENSES.md](docs/ASSET_LICENSES.md) antes de redistribuir o projeto. O repositório não possui uma licença geral declarada; o código e os diferentes assets conservam suas condições de uso.

<div align="center">

**Que o seu grimório faça história.**

</div>

### Anomalias experimentais (opcionais)

O seletor **Anomalias de Caos** no grimório habilita surpresas aleatórias dentro do próprio duelo. O [catálogo global](docs/unity/CHAOS_EXPANSION.md) sorteia Curto-circuito da Realidade (equipamento fictício, seleção e ações), Grimório Embaralhado ou Troca de Destinos em posições seguras. A [primeira vertical documentada](docs/unity/CHAOS_ANOMALY.md) registra a origem do sistema. A [revisão contextual da Geleira e do Santuário](docs/unity/CONTEXT_REFINEMENT.md) preserva os seis fingerprints físicos.
