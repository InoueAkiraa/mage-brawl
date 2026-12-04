# Brawl Arcano — guia de desenvolvimento

[← Voltar ao README](../README.md)

Este guia complementa o README com detalhes da arquitetura, comandos de revisão, extensão do catálogo de magias e arenas. Use [COMBAT_DESIGN.md](COMBAT_DESIGN.md) para os valores e as regras atuais, e [ART_PIPELINE.md](ART_PIPELINE.md) para a produção artística.

## Executar e revisar

Os comandos abaixo são executados da raiz. Inicie o servidor com `npm --prefix server ci` seguido de `npm --prefix server start`; inicie o cliente com `godot --path client`. O SDK está incluído em `client/addons/colyseus`.

O cliente aceita argumentos depois de `--` (ou como argumentos de `play.bat`):

| Argumento | Efeito |
|---|---|
| `--join --name=Akira --mode=2v2 --server=ws://localhost:2567` | Entrar diretamente na sala. |
| `--arena=glacier` | Escolher o mapa, quando o jogador for anfitrião. IDs: island, glacier, volcano, sky, forest, traps. |
| `--nomenu` | Mostrar a arena sem a interface inicial. |
| `--fps` | Imprimir FPS. |
| `--nopacks` | Apenas VFX nativos; útil para verificar ausência de recursos opcionais. |
| `--loadout=fire_meteor,water_wave,...` | Equipar variantes por ID, com fallback para opções padrão nos elementos não especificados. |
| `--bots --start` | Preencher vagas com bots e iniciar a partida como anfitrião. |
| `--autoplay` | Demo de combate local: mira e alternância de feitiços. |
| `--screenshot=arquivo.png --after=8` | Salvar frame e fechar após o intervalo. |
| `--showcase=fire` | Revisar uma magia e sua reação sobre o cenário, offline. |

Exemplo:

```bash
godot --path client -- --join --name=Revisor --bots --start --nopacks
```

### Testes

```bash
npm --prefix server run typecheck
npm --prefix server test
python3 tools/art_pipeline/pipeline.py validate
python3 tools/art_pipeline/pipeline.py check-game
```

Com servidor rodando em localhost:2567, teste um cliente real:

```bash
godot --headless --path client res://tests/gameplay_probe.tscn
```

A cena `tests/cataclysm_review.tscn` captura o renderer real em estados controlados de três rituais; é uma cena de inspeção visual, não um comando de trapaça no servidor. Consulte [COMBAT_DESIGN.md](COMBAT_DESIGN.md) e [ART_PIPELINE.md](ART_PIPELINE.md) sobre testes e capturas.

## Organização do código

| Arquivo/diretório | Responsabilidade |
|---|---|
| `client/data/spells.json` | Atributos, 24 magias, rituais, presets, parâmetros de combate; fonte compartilhada. |
| `client/data/arenas/*.json` | Piso, spawns, construções, perigos, armadilhas e tema. |
| `client/scripts/net.gd` | Colyseus autoload; conexão e sincronização. |
| `client/scripts/game.gd` | Estado/eventos da sala, mira, lançamento, efeitos e transições. |
| `client/scripts/wizard.gd` | Personagem, animações, movimento e status. |
| `client/scripts/camera_rig.gd` | Primeira pessoa, câmera de menu e resposta visual ao movimento. |
| `client/scripts/familiar_ragdoll.gd` | Ragdoll cosmético independente dos dados do jogador. |
| `client/scripts/vfx.gd`, `spell_signatures.gd` | Projéteis, impactos, zonas, partículas e assinaturas por variante. |
| `client/scripts/arena.gd`, `structure.gd`, `ice_wall.gd` | Montagem física/visual, estruturas destruíveis e cobertura temporária. |
| `client/scripts/cataclysm_effects.gd` | Céu, piso, marcas e transição dos rituais. |
| `client/scripts/menu.gd`, `hud.gd` | Grimório, preferências, HUD, lobby e placar. |
| `server/src/BrawlRoom.ts` | Física de projéteis, regras de combate, estado, rituais, bots e rodadas. |
| `server/src/schema.ts`, `data.ts` | Tipos sincronizados e carregamento do mesmo JSON do cliente. |
| `server/src/floors.ts`, `structures.ts` | Geometria dos pisos e colisões/obstáculos. |
| `server/test/` | Regras determinísticas e testes de rede em salas reais. |

### Como a rede funciona

- O cliente controla seu mago e envia a posição a 20 Hz (`move`). O modelo atual não valida integralmente a velocidade no servidor, portanto não é um antitrapaça competitivo.
- Ao receber `cast`, o servidor confere grimório, mana, recarga individual, recuperação global e status. Projéteis são simulados a 30 Hz e a colisão respeita o primeiro alvo/obstáculo ao longo da trajetória.
- Eventos `impact`, `hit`, `kill`, `heal`, `reaction`, `knock` e os eventos de estrutura e ritual informam a apresentação. O cliente atingido aplica o movimento de knockback recebido.
- Rituais e paredes têm estado real sincronizado. Bots são simulados no servidor. O clima visual acompanha o estado da sala; não decide dano no cliente.

## Acrescentar uma magia

1. Edite `client/data/spells.json`, definindo `id`, `element`, `name`, `role`, `desc`, `counter`, `cost`, `cooldown` e os campos pertinentes ao tipo.
2. Os tipos atuais são `projectile`, `lob`, `nova`, `self`, `leap` e `wall`. Os dados aceitam propriedades de `burn`, `slow`, `stun`, `aoe`, `zone`, `pierce`, `knock`, `lift`, `multi`, `shield`, `leap`, `wall` e `vfxScale`. Leia os tipos do servidor antes de criar novos campos.
3. O fallback visual é elemental; `SpellSignatures` define as particularidades das variantes. Atualize ilustração/manifesto e textos do grimório mantendo a identidade. O layout atual foi desenhado para três escolhas em cada um dos oito elementos; ampliar essa quantidade exige rever a interface.
4. Teste no cliente e no servidor, incluindo mana, colisão de cobertura, contrajogo, bots, desativação do VFX opcional e desempenho. Use `tools/combat_study.py` como análise de sensibilidade, não como métrica de vitória real.

## Acrescentar uma arena

Cada JSON em `client/data/arenas` descreve a mesma planta para cliente e servidor.

| Campo | Significado |
|---|---|
| `name`, `desc`, `order` | Nome, descrição e ordem no lobby. |
| `radius`, `killY` | Dimensão visual e altura de eliminação por queda. |
| `floors` | `cyl` (x, z, r) ou `box` (x, z, w, d, ry), com altura opcional. `move: {x, z, period, phase}` desloca a plataforma. |
| `friction` | Aderência do solo (1 = normal). |
| `spawns`, `structures` | Nascimentos e construções. `fixed: true` deixa uma estrutura indestrutível. |
| `hazards` | Lava: x, z, r, dps, burn. |
| `traps` | Obelisco, spell, mode (aim/nova), every, range, power. |
| `theme` | Céu, neblina, luz, pedra, `below` (sea/lava/clouds) e `fx` (snow/embers/fireflies/motes). |

Pisos móveis seguem `state.clock`. Não crie um visual que sugira uma passagem onde existe uma colisão sólida, nem aplique o mesmo mood de iluminação em todos os mapas.

### Construções e reações

A Cidadela possui 37 estruturas destrutíveis. Fogo, gravidade, gelo e vento possuem reações visuais diferentes; o dano estrutural vem do campo `structure` ou `zone.structureDps`. Cristais de mana quebrados emitem uma onda de choque sem dano direto, capaz de provocar quedas e detonar elementos vizinhos. Estruturas destruídas voltam após 30 segundos quando o local estiver livre e no início de cada partida.

## Extensões de arte opcionais

A produção principal é original e reproduzível pelo pipeline Blender/NumPy. O pacote Binbun CC0 permanece disponível. `PackFx` verifica a presença dos efeitos opcionais, com fallback quando ausentes; `--nopacks` desliga seu uso. Não inclua o pacote Obssidian restrito no Git. Uma cena específica também pode ser localizada em `client/assets/vfx/<id>/projectile.tscn`, `impact.tscn` ou `zone.tscn`, respeitando as prioridades e assinaturas do código atual. Projéteis usam +Z como frente e impactos têm vida limitada.

TripoSR continua sendo uma opção local de prototipação, não uma dependência do jogo. Para sua configuração Windows e criação de modelos a partir de imagens:

```powershell
cd tools\triposr
.\setup.ps1
.\make_prop.ps1 -Image C:\arte\coluna.png -Name column
.\make_prop.ps1 -Image C:\arte\cristal.png -Name cristal -Deco
```

Use uma imagem isolada, centralizada e com fundo liso, e importe o GLB no Godot. O kit artístico original tem prioridade na Cidadela. O modelo visual nunca muda sozinho o envelope físico da construção. Veja [ASSET_LICENSES.md](ASSET_LICENSES.md) para as condições de cada recurso.

## Limitações conhecidas

- Movimento local sem validação autoritativa completa: o multiplayer é indicado para testes e partidas entre amigos.
- A busca de partida junta jogadores por modo; ainda não há lista pública de salas.
- O SDK Colyseus pode mostrar avisos de liberação de objetos quando o processo é encerrado.
- As métricas da nuvem em renderização por CPU não representam uma GPU de jogo. Faça perfil no hardware-alvo.
