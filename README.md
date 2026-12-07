<div align="center">

<img src="docs/unity/media/citadel-hero-combat.webp" alt="Brawl Arcano — combate na Cidadela Arcana (captura Unity)" width="100%">

# Brawl Arcano

**Domine os elementos. Devaste a arena. Conquiste a vitória.**

Um jogo de combate mágico em primeira pessoa, para até quatro jogadores, ambientado em santuários flutuantes que reagem às suas magias.

![Unity 6.3 LTS](https://img.shields.io/badge/Unity-6.3%20LTS-222222?style=flat-square&logo=unity&logoColor=white)
![TypeScript](https://img.shields.io/badge/TypeScript-servidor-3178c6?style=flat-square&logo=typescript&logoColor=white)
![Colyseus 0.18](https://img.shields.io/badge/Colyseus-0.18-7055b7?style=flat-square)
![Multiplayer](https://img.shields.io/badge/Multiplayer-1%20a%204%20jogadores-c6a469?style=flat-square)
![Em desenvolvimento](https://img.shields.io/badge/Status-em_desenvolvimento-836b9e?style=flat-square)

[**Começar a jogar**](#começar-a-jogar) · [**Grimório**](#grimório-arcano) · [**Rituais**](#rituais-de-ruptura) · [**Arenas**](#arenas-vivas) · [**Desenvolvimento**](#desenvolvimento)

</div>

---

> **Cliente jogável:** Unity 6.3 LTS em `unity/`. Balanceamento e arenas em `data/`. Arte-fonte em `assets/`. Servidor Colyseus em `server/`.


### Fundação Unity — prévia no executável

Modo de treino offline jogável, quatro familiares e seis arenas. A integração multiplayer do cliente Unity ainda está em desenvolvimento. As imagens seguintes são capturas da Unity, não concepts.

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

> Na Feira dos Relicários, até o cajado visita outra realidade: [veja as oito relíquias e os gestos de inspeção](docs/unity/FESTIVAL_V2.md). 

## A batalha

Em Brawl Arcano, não basta acumular dano. Controle o espaço, combine elementos, destrua a cobertura inimiga e use o cenário a seu favor. Um bom empurrão pode valer tanto quanto uma explosão devastadora.

| | |
|:---:|:---:|
| **4 jogadores**<br>Todos contra todos ou duplas 2×2 | **24 feitiços**<br>Oito elementos e um grimório personalizável |
| **6 arenas**<br>Geometria, clima e perigos próprios | **3 Rituais de Ruptura**<br>Catástrofes que transformam a partida |

<img src="docs/unity/media/citadel-runtime-combat.webp" alt="Captura Unity do combate em primeira pessoa com cajado, HUD e arena destrutível" width="100%">

*Captura do executável Unity. Treino offline com bots, ragdoll físico, cajado em primeira pessoa e efeitos elementais próprios.*

## Grimório Arcano

<img src="docs/unity/media/grimoire-loadout-native.webp" alt="Grimório Unity com loadout de magias e painel de detalhes" width="100%">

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

<img src="docs/unity/media/spellbook-vfx.webp" alt="As 24 magias confirmadas no executável Unity" width="100%">

</details>

**Os elementos têm consequências reais.** Água apaga fogo; um alvo molhado conduz raio ou pode ser congelado; fogo descongela e derrete a muralha de gelo. Vento e gravidade favorecem posicionamento, enquanto luz permite sustentar o combate.

O objetivo do balanceamento é que cada escolha tenha uma função e uma resposta possível, sem igualar artificialmente o dano de todos os feitiços. [Leia o estudo completo de combate](docs/COMBAT_DESIGN.md) e a [matriz de custos e simulações](docs/combat-study.csv).

## Rituais de Ruptura

Três abates contra inimigos na mesma partida liberam o ritual escolhido. Pressione **R** para invocá-lo uma vez por jogador naquela partida. Os efeitos são anunciados antes de atingir o mapa: eles mudam o combate, mas não garantem uma vitória automática.

<img src="docs/unity/media/ritual-island-comparison.webp" alt="Comparação Unity da Cidadela sob chuva de meteoros, eclipse astral e nevasca" width="100%">

| Ritual | O que acontece |
|---|---|
| **Chuva do Fim** | Meteoros rasgam o céu, incendeiam áreas sinalizadas e destroem construções. |
| **Ruptura Astral** | Um eclipse violeta toma o céu; detritos flutuam, a gravidade de todos é reduzida e pulsos astrais lançam rivais. |
| **Era do Silêncio** | Uma nevasca cobre o piso de gelo, reduz a aderência e cria regiões glaciais temporárias. |

*Imagens capturadas no executável Unity. O clima retorna ao perfil original quando o ritual termina.*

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
<td width="50%"><img src="docs/unity/media/elemental-production-ice.webp" alt="Muralha e superfícies de gelo na Cidadela (Unity)" width="100%"></td>
<td width="50%"><img src="docs/unity/media/familiar-ragdoll-sequence.webp" alt="Sequência da física de ragdoll e queda independente do cajado (Unity)" width="100%"></td>
</tr>
<tr>
<td align="center"><sub>Gelo com colisão e vida reais no executável Unity.</sub></td>
<td align="center"><sub>Ragdoll articulado: reações físicas e cajado independente.</sub></td>
</tr>
</table>

### Destruição elemental

As bandas de alvenaria não são arremessadas inteiras: viram estilhaços cosméticos com física própria por elemento (sem colisão de gameplay):

| Elemento | Comportamento dos estilhaços |
|---|---|
| **Fogo / Trovão** | Detonam para fora a partir do ponto de impacto |
| **Vento** | Escorregam para o lado na direção da magia, sem ganhar altura |
| **Gravidade** | São puxados para o núcleo, esmagam e encolhem em pedra miúda |
| **Gelo / Água / Rocha** | Estilhaçam, lavagem lateral ou impacto seco, conforme o elemento |

<table>
<tr>
<td width="50%"><img src="docs/unity/media/citadel-runtime-impact-fire.webp" alt="Impacto de fogo destruindo alvenaria na Cidadela" width="100%"></td>
<td width="50%"><img src="docs/unity/media/citadel-runtime-impact-gravity.webp" alt="Impacto de gravidade esmagando alvenaria na Cidadela" width="100%"></td>
</tr>
<tr>
<td align="center"><sub>Fogo: detonação radial da cobertura.</sub></td>
<td align="center"><sub>Gravidade: esmagamento e fragmentos menores.</sub></td>
</tr>
</table>

---

## Começar a jogar

O cliente jogável é **Unity 6.3 LTS**. Veja o passo a passo completo em [`unity/README.md`](unity/README.md).

### Requisitos

| Ferramenta | Uso |
|---|---|
| [Unity Hub](https://unity.com/download) + **6000.3.30f1** | Cliente de treino |
| [Node.js](https://nodejs.org/) 24 + npm | Servidor Colyseus (online / referência) |
| Python 3.11+ · Blender 4.3+ | Pipelines de arte (opcional para só jogar) |

### Treino offline (Unity)

```bash
git clone https://github.com/InoueAkiraa/mage-brawl.git
cd mage-brawl
python3 -m venv tools/unity_pipeline/.venv
source tools/unity_pipeline/.venv/bin/activate   # Windows: tools\unity_pipeline\.venv\Scripts\Activate.ps1
python -m pip install -r tools/unity_pipeline/requirements.txt
python tools/unity_pipeline/pipeline.py bootstrap
```

Abra `unity/` no Hub, a cena `Assets/BrawlArcano/Baked/Scenes/Training.unity`, e pressione Play. Controles: WASD, mouse, LMB conjurar, 1–8 / Q/E / roda selecionar, Espaço pular, Shift dash, **R** ritual (após 3 abates), Tab placar, G grimório, Esc soltar o mouse.

### Servidor de referência

```bash
npm --prefix server ci
npm --prefix server start   # ws://localhost:2567
```

O multiplayer Unity ainda está em integração; o room Colyseus permanece a autoridade de protocolo.

---

## Desenvolvimento

```text
mage-brawl/
├── unity/               # Cliente Unity 6.3 (treino jogável)
├── data/                # Magias, rituais e arenas (canônico, compartilhado)
├── assets/              # Modelos, texturas, pinturas, fontes e áudio-fonte
├── server/              # Colyseus 0.18 — regras online de referência
├── tools/               # unity_pipeline, art_pipeline, estudos
└── docs/                # Design, arte, Unity e licenças
```

### Testes

```bash
npm --prefix server run typecheck
npm --prefix server test
python3 tools/art_pipeline/pipeline.py validate
python3 tools/combat_study.py
# Unity: ver unity/README.md (coretest, playmode, player, reviews)
```

### Documentação

| Tema | Documento |
|---|---|
| Cliente Unity | [unity/README.md](unity/README.md) · [docs/unity/](docs/unity/) |
| Balanceamento | [Combat Design](docs/COMBAT_DESIGN.md) |
| Direção de arte | [Art Bible](docs/ART_BIBLE.md) |
| Pipeline de assets | [ART_PIPELINE.md](docs/ART_PIPELINE.md) |
| Licenças | [ASSET_LICENSES.md](docs/ASSET_LICENSES.md) |

## Créditos e licenças

Projeto original de [InoueAkiraa](https://github.com/InoueAkiraa). A direção visual usa modelos, pinturas, shaders e sons específicos de Brawl Arcano.

- Ícones de elementos: [Game-icons.net](https://game-icons.net/) (CC BY 3.0; autores como Lorc e Delapouite).
- Tipografia: Marcellus e Alegreya Sans, SIL OFL 1.1, em `assets/fonts/`.
- Rede: [Colyseus](https://colyseus.io/).

Consulte [ASSET_LICENSES.md](docs/ASSET_LICENSES.md) antes de redistribuir.

<div align="center">

**Que o seu grimório faça história.**

</div>

### Anomalias experimentais (opcionais)

O seletor **Anomalias de Caos** no grimório habilita surpresas aleatórias dentro do próprio duelo. O [catálogo global](docs/unity/CHAOS_EXPANSION.md) sorteia Curto-circuito da Realidade (equipamento fictício, seleção e ações), Grimório Embaralhado ou Troca de Destinos em posições seguras. A [primeira vertical documentada](docs/unity/CHAOS_ANOMALY.md) registra a origem do sistema. A [revisão contextual da Geleira e do Santuário](docs/unity/CONTEXT_REFINEMENT.md) preserva os seis fingerprints físicos.
