# Brawl Arcano

Brawl 3D de magos para até 4 jogadores, em dois modos: todos contra todos (FFA) ou 2x2 em equipe.
A arena é uma ilha flutuante. Você vence causando dano ou jogando o adversário para fora dela.

- **Cliente:** Godot 4.7, GDScript, renderer Mobile. Arenas, magos, efeitos e HUD são montados em código; a Ilha Flutuante usa um kit artístico GLB/PBR original e as seis arenas compartilham modelos refinados de estruturas.
- **Servidor:** Colyseus 0.18 (Node + TypeScript). É autoritativo para magias, dano, efeitos, placar e bots.
- **Rede no cliente:** SDK oficial Colyseus para Godot (GDExtension 0.18.10), em `client/addons/colyseus`.
- **Props 3D:** TripoSR (imagem para malha 3D) roda na CPU, em `tools/triposr`.

## Estúdio artístico — Cidadela Arcana

A Ilha Flutuante é a primeira arena integralmente reformulada: modelos Blender GLB, materiais PBR com pinturas originais, céu pintado, cajado em primeira pessoa, magos articulados, efeitos elementais e áudio local. Os demais mapas têm modelos de estruturas próprios e mantêm seu mood. A Ilha agora tem uma planta arquitetônica expandida (37 construções destrutíveis), sincronizada pelo servidor; regras e protocolo permanecem os mesmos. Menu com a logo e efeitos originais do MenuKit, preferências de movimento/qualidade/áudio e fluxo multiplayer preservado.

- [Art Bible](docs/ART_BIBLE.md) — linguagem visual, paleta e orçamentos.
- [Auditoria do projeto](docs/PROJECT_AUDIT.md) — base, escopo e revisão.
- [Refinamento v2](docs/ART_REFINEMENT_V2.md) — segunda passagem, modelagem, animações e revisão.
- [Perfil de desempenho](docs/ART_PERFORMANCE.md) — comparação de cascatas, LOD e renderização real.
- [Integração do menu](docs/MENU_INTEGRATION.md) — MenuKit e contrato funcional.
- [Cidadela viva](docs/ARENA_LIVE.md) — arquitetura, reações elementais e destruição real.
- [Pipeline](docs/ART_PIPELINE.md) — geração, importação, revisão e testes, sem serviços pagos.
- [Licenças](docs/ASSET_LICENSES.md) e [manifesto](docs/asset_manifest.json) — origem e rastreabilidade.
- `.agents/skills/` — 18 Skills específicas da arquitetura existente.

```sh
python3 tools/art_pipeline/pipeline.py preflight
python3 tools/art_pipeline/pipeline.py validate
python3 tools/art_pipeline/pipeline.py check-game
```

## Rodar

1. **Servidor:** `start-server.bat`, ou `cd server && npm install && npm start`. Ele sobe em `ws://localhost:2567`.
2. **Cliente:** `play.bat`, ou abra `client/project.godot` no Godot 4.7 e aperte F5.
3. No menu, escolha nome e modo e clique em **Entrar na arena**. O primeiro a entrar vira o anfitrião.
   No lobby, o anfitrião pode completar a sala com bots e iniciar a partida.

Para testar com várias janelas, rode `play.bat` mais de uma vez. Cada janela é um jogador.
Jogadores do mesmo modo caem na mesma sala.

Para partidas em rede local, os outros jogadores usam `ws://SEU_IP:2567` no campo Servidor.
Libere a porta 2567 no firewall.

### Executável para os amigos

`export-exe.bat` gera `build/BrawlArcano/` (o `.exe` com o jogo embutido e a DLL do Colyseus) e `build/BrawlArcano.zip`.
Ele precisa dos export templates Windows do Godot 4.7.2 em `%APPDATA%\Godot\export_templates\4.7.2.stable`.
Quem recebe o zip extrai a pasta inteira (o `.exe` não abre sem a DLL ao lado) e não precisa do Godot.
Só quem hospeda roda o servidor. Reexporte depois de mudar o cliente: versões diferentes do cliente podem não conversar.

### Atalhos de linha de comando (depois de `--`)

| Flag | Efeito |
|------|--------|
| `--join --name=Akira --mode=2v2 --server=ws://host:2567` | entra direto, sem passar pelo menu |
| `--arena=glacier` | abre nessa arena; como anfitrião, já escolhe ela no lobby (`island`, `glacier`, `volcano`, `sky`, `forest`, `traps`) |
| `--nomenu` | esconde o menu: com `--arena`, serve para ver a arena |
| `--fps` / `--nopacks` | mostra o FPS a cada 2 s / usa só os efeitos procedurais, sem os pacotes |
| `--loadout=fire_meteor,water_wave,...` | equipa esses feitiços (ids do `spells.json`); os elementos que faltarem mantêm a escolha salva |
| `--bots --start` | como anfitrião, completa a sala com bots e inicia a partida |
| `--autoplay` | o mago local mira no inimigo mais próximo e alterna as magias (demo e teste) |
| `--screenshot=arquivo.png --after=8` | salva uma screenshot depois de N segundos e fecha |
| `--showcase=fire` | offline: repete uma magia contra uma construção (voo, impacto, quebra), para revisar efeitos |

## Controles

| Tecla | Ação |
|-------|------|
| WASD | mover |
| Mouse | olhar em primeira pessoa; a magia vai para o ponto sob a mira no centro da tela |
| Botão esquerdo (segurar) | lançar a magia selecionada |
| 1–8, Q/E, roda do mouse | trocar de magia |
| Espaço | pular, útil para desviar de projéteis baixos |
| Shift | avanço rápido (dash) |
| Tab | placar |
| Esc | solta o mouse; um segundo Esc sai da sala. Clique na tela para prender o mouse de novo |

## Magias

Os valores ficam em `client/data/spells.json`. O servidor lê o mesmo arquivo.

São 24 feitiços, três por elemento. Antes de entrar, monte o **Grimório** no menu: um feitiço
de cada elemento, que vai para as teclas 1 a 8. A escolha fica salva para a próxima vez, e o
servidor recusa feitiços fora do grimório. Os bots sorteiam o deles.

| # | Elemento | Feitiços |
|---|----------|----------|
| 1 | Fogo | **Bola de Fogo** explode em área e queima · **Meteoro** cai em arco com explosão enorme, recarga de 4 s · **Leque de Chamas** solta 3 chamas curtas em leque |
| 2 | Água | **Jato d'Água** empurra forte · **Onda** é uma parede lenta que atravessa e arrasta todos · **Maré** deixa uma poça que deixa lento |
| 3 | Trovão | **Raio** quase instantâneo, atordoa 0,7 s · **Tempestade** é uma nuvem que castiga a área com raios por 3 s · **Faíscas** são 3 raios rápidos com microatordoamento |
| 4 | Pedra | **Rocha** arremessada em arco · **Terremoto** atinge em volta de você e arremessa · **Estilhaços** são 5 lascas em leque, fortes de perto |
| 5 | Gelo | **Estalactite** deixa lento · **Nova Gélida** deixa lentos todos em volta · **Prisão de Gelo** congela o alvo por 1,4 s |
| 6 | Gravidade | **Poço Gravitacional** puxa e engole construções · **Repulsão** empurra todos em volta · **Esfera Densa** é uma bola pesada em arco que deixa lento |
| 7 | Vento | **Tornado** atravessa e arremessa · **Rajada** é um sopro barato e rápido · **Salto do Vento** lança você para frente e para cima, e salva de cair |
| 8 | Luz | **Cura** você e aliados · **Lança de Luz** é um disparo rápido de longo alcance · **Barreira** reduz em 60% o dano em você e aliados por 3,5 s |

A mana é de 100 e regenera 14 por segundo. Cada magia tem custo e recarga próprios.
Uma queda para fora da ilha conta como abate de quem acertou a vítima nos últimos 6 s.

Vitória: 8 abates no FFA ou 10 pontos do time no 2x2. A partida tem 3 minutos;
se o tempo acabar, vence quem estiver na frente.

## Arenas

O anfitrião escolhe a arena no lobby, com as setas do painel da sala. Trocar a arena põe todo
mundo de volta num ponto de nascimento dela. Cada arena tem uma mecânica própria:

| Arena | Id | Mecânica |
|---|---|---|
| Ilha Flutuante | `island` | a original: ilha redonda de 34 m, torre, colunas, muros, estátuas e cristais |
| Geleira Partida | `glacier` | sete blocos de gelo separados por vãos de 4 a 6 m; três têm ponte. O chão escorrega (`friction` 0,2): o mago demora a acelerar e a frear |
| Templo Vulcânico | `volcano` | arena pequena (24 m) com nove poças de lava. Quem pisa queima enquanto estiver nela e por mais 1,5 s; colunas de basalto servem de cobertura |
| Ruínas no Céu | `sky` | uma ilha central e quatro ilhas externas, longe demais para pular. Quatro plataformas vão e voltam a cada 12 s entre o centro e cada ilha |
| Floresta Arcana | `forest` | arena grande (42 m) cercada de árvores gigantes indestrutíveis; só três clareiras dão para o abismo. Dentro, 34 árvores e 9 rochas destrutíveis |
| Santuário das Armadilhas | `traps` | oito obeliscos, um por elemento. Quando alguém chega a 20 m, o obelisco brilha por 0,9 s e lança a magia dele com 70% do dano (Raio, Onda, Tempestade, Terremoto, Nova de Gelo, Esfera Densa, Rajada, Lança de Luz) |

Os bots seguem as regras de cada arena: ficam longe da lava e da borda do bloco em que estão,
e pulam para outro bloco ou plataforma quando o alvo está lá e o salto alcança.

Cada arena é um arquivo em `client/data/arenas/<id>.json`, lido pelo cliente e pelo servidor:

| Campo | O que é |
|---|---|
| `name`, `desc`, `order` | nome e descrição no lobby, ordem nas setas |
| `radius`, `killY` | tamanho da área de jogo (cenário em volta) e altura abaixo da qual o mago morre |
| `floors` | pedaços de chão: `cyl` (`x`, `z`, `r`) ou `box` (`x`, `z`, `w`, `d`, `ry`). `move: {x, z, period, phase}` faz o pedaço ir e voltar |
| `friction` | aderência do chão (1 = normal) |
| `spawns`, `structures` | pontos de nascimento e construções. `fixed: true` deixa a construção indestrutível |
| `hazards` | poças de lava: `x`, `z`, `r`, `dps`, `burn` (segundos de queimadura depois de sair) |
| `traps` | armadilhas: `id` da construção `obelisk`, `spell`, `mode` (`aim` mira no mais próximo, `nova` explode em volta), `every`, `range`, `power` |
| `theme` | cores do céu, névoa, luz e pedra; `below` (`sea`, `lava`, `clouds`) e `fx` (`snow`, `embers`, `fireflies`, `motes`) |

As plataformas móveis seguem o relógio da sala (`state.clock`), então todos os clientes as
veem no mesmo lugar.

## Construções destrutíveis

A ilha tem 29 construções: torre central, colunas, muros, estátuas e cristais de mana. As
outras arenas acrescentam pilares de gelo, colunas de basalto, árvores e rochas. Todas têm
vida no servidor e bloqueiam magias e magos até quebrarem.

- O jeito de quebrar depende da magia: a gravidade suga os pedaços para dentro do poço,
  o fogo explode a construção em blocos que voam, o vento arremessa os blocos na direção
  do tornado e o resto faz a construção desmoronar.
- Um cristal de mana quebrado solta uma onda de choque: não causa dano, mas arremessa
  para longe quem estiver a até 6 m, inclusive quem quebrou e os aliados. Perto da borda,
  isso joga o mago para fora da ilha, e a queda conta como abate de quem quebrou o cristal.
  A onda também atinge construções vizinhas e pode encadear.
- Abaixo de 50% de vida a construção solta fumaça e entorta um pouco.
- Construções voltam 30 s depois de quebradas, se não houver mago no lugar, e todas
  voltam no início de cada partida.

Dano em construções fica no campo `structure` de cada magia em `spells.json`; a gravidade
usa `zone.structureDps`. A planta de cada arena fica em `arenas/<id>.json` (`structures`).

## Estrutura

```
client/                 projeto Godot
  data/spells.json      magias e atributos do jogador (lido também pelo servidor)
  data/arenas/*.json    uma arena por arquivo: chão, spawns, construções, lava, armadilhas, tema
  scripts/net.gd        conexão Colyseus (autoload Net)
  scripts/game.gd       sincroniza estado e eventos, mira, lançamento
  scripts/wizard.gd     modelo do mago, animação procedural e controle local
  scripts/vfx.gd        projéteis, impactos, zonas, decalques, destroços, números de dano
  scripts/arena.gd      monta a arena: chão (fixo e móvel), lava, céu, clima, construções, props do TripoSR
  scripts/structure.gd  construção destrutível: visual, dano, quebra por tipo de magia
  scripts/hud.gd        HUD, lobby, placar e kill feed
  shaders/              energia (orbes), anéis no chão, piso da arena, lava, barra de vida, lente gravitacional
  assets/icons/         ícones das magias (game-icons.net, CC BY 3.0)
  tests/net_probe.gd    teste headless do SDK contra o servidor
server/
  src/BrawlRoom.ts      a sala: física dos projéteis, dano, status, bots, rodadas
  src/schema.ts         estado sincronizado
  src/floors.ts         chão das arenas: em que pedaço o ponto está, plataformas móveis
  test/smoke.ts         teste ponta a ponta (npm test)
tools/triposr/          TripoSR: setup.ps1 e make_prop.ps1
```

### Como a rede funciona

- Cada cliente move o próprio mago e envia a posição 20 vezes por segundo (`move`).
- Lançar uma magia envia `cast` com o ponto mirado. O servidor confere mana, recarga e
  atordoamento, cria o projétil e simula a 30 Hz, com teste de colisão por segmento,
  então nem o trovão atravessa os alvos.
- O servidor envia de volta eventos para efeitos (`impact`, `hit`, `kill`, `heal`) e o
  empurrão (`knock`), que só o cliente atingido aplica a si mesmo.
- Os bots rodam inteiros no servidor.

### Adicionar uma magia

1. Crie a entrada em `client/data/spells.json` com o `element` dela; o menu monta a escolha
   sozinho. Os tipos são `projectile`, `lob`, `self` (cura e `shield`), `nova` (golpe em volta
   do mago) e `leap` (arremessa o próprio mago). Os campos opcionais são `burn`, `slow`, `stun`,
   `aoe`, `zone` (com `pull`, `dps`, `slow`), `pierce`, `knock`, `lift`, `multi` (leque),
   `shield`, `leap` e `vfxScale`.
2. O visual vem do elemento (`Vfx._element_projectile`, `_element_impact`, `make_zone`), no
   tamanho de `vfxScale`.
3. O ícone é o do elemento; um `client/assets/icons/<id>.svg` próprio tem prioridade.
4. Mexa no servidor só se a magia tiver uma mecânica que os campos acima não cobrem.

### Efeitos de pacotes (VFX)

O pacote CC0 Binbun está integrado em `client/scripts/pack_fx.gd`; Obssidian é um pacote local opcional (não versionado), com fallback procedural automático:

| Pacote | Pasta | Usado em |
|---|---|---|
| Binbun Elemental Magic FX (Free, CC0) | `client/assets/BinbunVFX_Vol2/` | projétil dos 3 feitiços de fogo; fogo no chão da Bola de Fogo e do Meteoro |
| Obssidian Free Combat VFX | `client/addons/obssidian_free_vfx/` | impactos do Meteoro (Inferno Bloom), Raio (Storm Piercer, tingido de amarelo), Onda e Maré (Tidal Crown), Poço Gravitacional e Esfera Densa (Abyssal Tether), Lança de Luz (Helios Recall) |

Os efeitos do Obssidian são ataques completos (lançamento, voo e contato). O jogo usa só a
parte do contato, porque o voo é o nosso projétil. Eles montam a geometria na CPU ao começar,
por isso ficam fora dos feitiços de recarga curta. `--nopacks` desliga os pacotes, para
comparar ou rodar num PC fraco. Numa partida com 4 magos o FPS médio foi o mesmo com e sem eles.

A licença do Obssidian proíbe publicar o código-fonte do pacote. A pasta `client/addons/obssidian_free_vfx/` não é distribuída nesta contribuição e está no `.gitignore`; quem possui licença pode instalá-la localmente. Se faltar, `PackFx` usa os efeitos procedurais nativos. O uso integrado no jogo exportado é permitido. A base histórica original ainda precisa de revisão do mantenedor antes de publicar um fork/PR. As cenas do Binbun tiveram os UIDs removidos das referências, porque os do pacote
não batiam com os arquivos `.uid`.

Uma cena de pacote também substitui o visual procedural de um feitiço quando existe em
`client/assets/vfx/<id do feitiço>/projectile.tscn`, `impact.tscn` ou `zone.tscn`.
O projétil é girado para a direção do voo (frente = +Z). O impacto é apagado depois de 3 s,
ou do valor do metadado `life` da cena.
Pacotes pagos (EffectBlocks, a coleção completa do Obssidian) proíbem redistribuir os arquivos:
o mesmo cuidado vale para eles.

## Props com TripoSR

O TripoSR roda na CPU porque a MX350 tem 2 GB de VRAM, e ele pede cerca de 6 GB. O kit da Ilha usa a pipeline procedural Blender, que tem prioridade sobre os props TripoSR apenas na arena `island`.

```powershell
cd tools\triposr
.\setup.ps1                                                   # uma vez: venv Python 3.11, torch CPU, torchmcubes (MSVC)
.\make_prop.ps1 -Image C:\arte\coluna.png -Name column         # substitui o visual de todas as colunas
.\make_prop.ps1 -Image C:\arte\cristal.png -Name cristal -Deco # decoração em rochas ao redor da ilha
```

Use imagens com um objeto só, centralizado e com fundo liso. Depois de gerar, abra o
projeto no editor do Godot uma vez para importar o `.glb`. Os nomes que trocam o visual
das construções são `tower`, `column`, `wall`, `statue` e `crystal`. A colisão continua
sendo o cilindro ou a caixa do servidor, então o prop só muda o visual.

## Ferramentas de IA

- **godot-mcp** (Coding-Solo): registrado no Claude Code (`claude mcp add godot -s user ...`)
  com `GODOT_PATH` apontando para o Godot 4.7.2. Ele permite abrir o editor, rodar o
  projeto e ler a saída de debug. Fica disponível em sessões novas do Claude Code.
- **mcp-unity** (CoderGamester): não foi usado. Ele só funciona com a Unity, o projeto é
  Godot e a Unity não está instalada nesta máquina.

## Limitações conhecidas

- O movimento é decidido pelo cliente (o servidor só filtra valores absurdos). Isso basta
  para jogar entre amigos; para jogo público, seria preciso validar velocidade no servidor.
- Áudio inicial: vento na Ilha, lançamento, impactos e destruição; a biblioteca completa por superfície/elemento está para etapas futuras.
- Não há lista de salas: a busca de partida junta quem escolheu o mesmo modo.
- O SDK Colyseus para Godot é beta. O fechamento do processo mostra avisos
  `BUG: Unreferenced static string`, que vêm da extensão e não afetam o jogo.

## Créditos

Ícones das magias: [game-icons.net](https://game-icons.net) (Lorc, Delapouite e outros), licença CC BY 3.0.

Efeitos visuais: [Binbun3D](https://binbun3d.itch.io/elemental-magic-fx) (Elemental Magic FX Free, CC0) e
[Obssidian Art](https://obssidian-art.itch.io/) (Free Combat VFX, add-on local opcional).
