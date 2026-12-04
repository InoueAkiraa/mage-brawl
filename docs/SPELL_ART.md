# Grimório Arcano — direção de arte das 24 magias

## Conceito
Ilustrações de habilidade em fantasia arcana de alto acabamento, com pintura estilizada, luz volumétrica contida, pedra esculpida, bronze e santuários suspensos. A arte não é screenshot nem representa uma alteração de hitbox; é uma leitura visual do que o feitiço realmente faz. A série utiliza a paleta elemental já presente em `Data`, enquanto cenários e contrastes se mantêm coerentes com a Cidadela. Nenhuma arte contém texto, logotipo, moldura ou interface gravada — essas funções pertencem à camada UI.

**Composição:** cada célula quadrada é uma obra independente. O elemento principal domina o centro; sólidos têm peso e textura, fluidos têm fluxo, energia tem direção. Fundos arquitetônicos ficam subordinados à leitura; as 3 variantes de cada família devem ser reconhecíveis mesmo em miniatura.

| Elemento | Paleta | Variante 1 | Variante 2 | Variante 3 |
|---|---|---|---|---|
| Fogo | brasa, cobre, vermelho | Bola de Fogo: esfera incandescente oblíqua | Meteoro: rocha vulcânica descendente, impacto | Leque de Chamas: três línguas divergentes |
| Água | lápis-lazúli, azul, turquesa | Jato d'Água: fluxo estreito e direcional | Onda: parede curva atravessando o piso | Maré: poça rúnica circular persistente |
| Raio | amarelo elétrico, violeta, âmbar | Raio: descarga angulosa precisa | Tempestade: nuvem e raios sobre área | Faíscas: três dardos elétricos |
| Terra | arenito, ocre, bronze | Rocha: bloco arremessado com trilha de poeira | Terremoto: placas rompendo radialmente | Estilhaços: cinco lascas direcionais |
| Gelo | azul glacial, ciano, cristal | Estalactite: cristal pontiagudo | Nova Gélida: anel de espinhos radiais | Prisão de Gelo: invólucro imobilizante |
| Gravidade | violeta, obsidiana | Poço: redemoinho que atrai fragmentos | Repulsão: círculo que lança fragmentos para fora | Esfera Densa: núcleo compacto e pesado |
| Vento | prata, menta, cinza | Tornado: funil vertical | Rajada: onda comprimida horizontal | Salto do Vento: familiar lançado para cima |
| Luz | marfim, ouro, âmbar | Cura: luz suave restauradora | Lança de Luz: ataque preciso e alongado | Barreira: cúpula de proteção de dois familiares |

## Fonte e produção
Quatro folhas-mestre PNG 1536×1024 (3 colunas × 2 linhas) em `tools/art_pipeline/source/spell_art/`: `fire_water`, `thunder_rock`, `ice_gravity`, `wind_light`. Cada linha contém uma família de três magias na ordem do grimório. Cada arte foi concebida de raiz para este projeto com geração de imagem dirigida, sem copiar assets de jogo. O fundo se repete como linguagem visual, não como uma cena contínua entre células. Os PNGs originais continuam intactos.

`tools/art_pipeline/spell_art.py` faz apenas extração de célula e codificação de imagem RGB WebP qualidade 94 (512×512). As 24 imagens de runtime ocupam cerca de 1,82 MiB em disco. Godot importa mipmaps; as texturas são compartilhadas por ID pelo catálogo `SpellArt` e usadas tanto em grande como em pequeno, sem duplicar imagens de UI e sem tingir as pinturas.

```sh
python3 tools/art_pipeline/pipeline.py generate spells
python3 tools/art_pipeline/pipeline.py validate
python3 tools/art_pipeline/pipeline.py check-game
```

## Integração visual
- **Grimório:** as oito famílias e 24 opções permanecem numa única tela. Cada variante tem miniatura original. Hover e foco de teclado/controle mudam a pintura maior, título, classificação, mana, recarga, dano quando aplicável e descrição vinda de Data. A seleção de equipe/loadout e o botão de entrada não mudaram de contrato.
- **HUD:** arte da variante equipada por ID exato nos oito selos de bronze. As teclas ficam sob os selos, o feitiço ativo é elevado/iluminado e seu nome e custo aparecem no centro. A recarga radial com segundos, opacidade reduzida por falta de mana e destaque de seleção preservam a leitura. Ver [ARCANE_HUD.md](ARCANE_HUD.md).
- As ilustrações não alteram magias, VFX de execução, dados compartilhados, colisão, rede nem comportamento do servidor. O logo do MenuKit e o tema ouro/púrpura foram preservados.
- O teste estendido verifica 24 recursos distintos de 512×512, exibição exata por botão, inspeção e restauração no hover, dados de texto corretos, mapeamento do loadout no HUD, recarga, mana e seleção.

## Revisão
Use a cena de revisão real para inspecionar variantes sem alterar o perfil do jogador:

```sh
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 1600x900 res://tests/menu_review.tscn -- --state=normal --spell=gravity --output=art-review/spell-art/grimoire-gravity.png
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 1280x720 res://tests/menu_review.tscn -- --state=normal --spell=light_barrier --output=art-review/spell-art/grimoire-barrier.png
```

O catálogo de origem e a matriz de recortes podem ser conferidos em `docs/spell_art_manifest.json`. O aviso de limpeza de ObjectDB ao fechar a cena de revisão gráfica já existia antes desta entrega; o ambiente de nuvem faz renderização por CPU, não é referência de FPS do hardware final.

### Resultado dos testes
- Manifesto: 24 ilustrações únicas, 512×512, 1,82 MiB em WebP. O teste estendido percorre todas as 24 opções e garante que a altura do grimório não varia na inspeção.
- `check-game`: seis arenas, 24 VFX, menu/controle, destruição e TypeScript — passou; teste estendido e menu executados novamente após fixar a altura do painel de arte.
- Capturas da UI real em 1280×720 e 1600×900. Partida Mobile/Vulkan com três bots (`gameplay_probe`): 4 jogadores, 72 impactos, 11 acertos e 3 estruturas destruídas. PASS. Captura com cajado em primeira pessoa e os oito slots ilustrados.
