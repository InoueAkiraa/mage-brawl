# Cidadela viva — arquitetura, interação e destruição

## Direção aprovada
A [referência de Cidadela Arcana](reference/citadel-concept.png) permanece o norte: observatório de magos, pedra antiga quente, metais gravados, cristais, ruínas sobre nuvens. Após o pedido de uma arena que não parecesse apenas um bloco flutuante cheio de pilares, a Ilha foi remodelada como um **santuário construído**, com setores e história legíveis. O círculo de 34 m e o ring-out foram mantidos para preservar a identidade do combate; a silhueta da rocha e suas mísulas arquitetônicas recebem detalhes abaixo da superfície. Os demais cinco mapas conservam seus moods e layouts.

## Planta e elementos jogáveis
| Tipo | Quantidade | Papel |
|---|---:|---|
| Observatório | 1 | Torre central maior (raio 3,25 m / altura 9 m), portais ornamentais selados e instrumento celeste animado. |
| Colunas antigas | 3 | Cobertura vertical, em vez de 14 pilares repetidos na versão anterior. |
| Relicários | 3 | Focos rituais com núcleo âmbar suspenso, giro e flutuação. |
| Estátuas | 4 | Guardiões maiores no anel interior, orientados para a aproximação. |
| Arcadas de claustro | 4 | Cobertura de três vãos ornamentais selados, com cantaria e bronze. |
| Santuários periféricos | 4 | Capelas/portais selados em quatro pequenos recintos; altar, luzes votivas, cornija quebrada e estandartes púrpura com a marca fornecida. |
| Muralhas baixas | 4 | Parapeitos destruíveis, uma lateral de cada recinto. |
| Ruínas baixas | 4 | A outra lateral de cada recinto, irregular, com selos quebrados. |
| Cristais de mana | 10 | Quatro novos focos no anel interior; os cristais reais usam o mecanismo existente de choque e reação em cadeia. |

**37 construções com HP e colisão autoritativos**, definidos em `client/data/arenas/island.json` e lidos pelo cliente e servidor. As alterações de tipo, posição e tamanho foram solicitadas para esta versão; spawns, raio do piso, killY, regras de mana, magias, servidor e protocolo continuam os mesmos. O teste de planta verifica a área jogável, a separação de todas as envoltórias de colisão e espaço das quatro entradas. Não existem portas que parecem transitáveis mas bloqueiam o mago: nichos e arcos mostram relevos selados. Os espaços entre as construções e o acesso a cada recinto são abertos.

O chão tem passeios radiais e anéis de cantaria, fundações demarcadas para os quatro recintos e selos que conectam visualmente o observatório e os setores. A pintura original do lajeado permanece a cor. Cada pedra ganha um degrau de altura, a junta guarda areia, a quina lasca e a cavidade escurece o rebaixo; o caminho entre os spawns e a torre fica mais polido, e o musgo fica só nas frestas da rima e na sombra das estruturas. Fragmentos nas bases são lajes quebradas. Cipós pendem sob a borda, postes e cristais de mana marcam a queda do lado de fora do disco, e um fio de névoa dissolve abaixo do plano. Correntes só ligam ilhas distantes quando o segmento fica fora do raio jogável. Pólen, pétalas e panos param quando a opção de reduzir movimento está ligada. Nada disso tem colisão. Rochas e ilhas distantes continuam cenário, não plataformas.

## Reações a feitiços por evento real
`Game._on_message` lê as mensagens existentes `impact`, `struct_hit`, `struct_break` do Colyseus. O chão recebe marcas de curta duração distintas: fogo carboniza com veios incandescentes; água molha e cria ondas; trovão deixa ramificações elétricas; pedra gera fissuras escuras; gelo desenha geada cristalina; gravidade espirala para dentro; vento deixa rastros de poeira e dobra plantas; luz irradia um selo suave. O estouro de cristal produz ressonância turquesa. As inscrições da arena emitem uma onda localizada e a vegetação e os estandartes próximos respondem à passagem da magia. Relicários/cristais próximos ressoam sem alegar dano inexistente.

Quando uma construção **realmente é atingida**, a superfície recebe um overlay elemental por 0,65 s, sem contaminar materiais compartilhados. Quando o servidor zera o HP, o collider é desativado, o modelo inteiro desaparece, surge um remanescente e fragmentos chanfrados físicos: fogo lança pedras e brasas, água derruba peças pesadas, gelo produz fragmentos frios, trovão explode, gravidade absorve, vento arremessa, pedra/luz desmoronam com feedback próprio. A restauração continua governada pelo server (30 s quando desocupado, ou ao iniciar a partida). Não existe destruição falsificada por animação apenas.

## Orçamento e origem
- O catálogo Cidadela soma os GLBs do kit, 25 PNGs e 5 WAVs. Os adornos novos da Ilha são `hanging_vine`, `orbit_chip`, `rim_post`, `fallen_block`, `rim_crystal`, `sky_chain` e `mist_fall`, gerados em `models.py`. Fontes editáveis no Blender e regeneração local sem API paga.
- 177.836 triângulos estimados no kit estático, abaixo do orçamento conservador de 180.000. A conta do céu segue o que a cena desenha: 5 ruínas e 14 rochas, não 17 ruínas. A malha de mago permanece 7.966 triângulos. Reuso PBR, instância de vegetação, entulho e adorno de borda, sombras desligadas no cenário distante. A poeira de mana é um MultiMesh de 136 pontos; pólen e pétalas são outro, de 32. Faíscas de primeira pessoa desligam quando o cajado está oculto.
- Pool fixo de 12 marcas elementais e limite de 96 destroços ativos por cena; fontes de fragmento compartilham uma malha de 60 triângulos. Efeitos temporários liberam overlays e escondem marcas ao expirar. As decalques de produção anteriores continuam funcionando; duplicações de grandes explosões de fogo foram reduzidas. Sem novos colliders decorativos nem downloads de assets com licenças incertas. Fontes gratuitas ou open source podem ser avaliadas futuramente, mas os novos modelos próprios são coerentes com a identidade já aprovada.

## Verificação
- `pipeline.py validate` valida o catálogo e o manifesto.
- `pipeline.py check-game` inclui `arena_live_regression.tscn`, todas as seis arenas, rig, 24 feitiços e UI.
- `npm --prefix server test` exercita servidor real.
- `arena_live_probe.tscn` conecta ao Colyseus, lança fogo real nas novas estruturas, confirma HP zero, collider desativado, marca/overlay por evento e restauração no começo do combate. O cristal também prova a reação em cadeia sobre as estruturas próximas (o HP da arcada s7 cai antes de ser alvo direto). O probe final destruiu ruína, cristal, arcada, santuário, parapeito e relicário e confirmou a restauração autoritativa. Não há mock de rede. A partida gráfica final com três bots registrou 77 impactos, 70 eventos de dano em estruturas, oito destruições e um abate durante o probe (valores variáveis a cada partida).
- `arena_live_review.tscn` usa os mesmos modelos, câmera e rotinas de reação/destruição no Godot real para revisar cada tipo; `--state=gallery` captura as vistas principais, incluindo aproximações em primeira pessoa. A revisão usa renderer Mobile em Mesa/CPU (sem GPU dedicada); não promete FPS em hardware real. As capturas/logs ficam em `art-review/citadel-release/`, ignorado pelo Git. A galeria Mobile em 1280×720 registrou 6,39 FPS/273.371 primitivas/102 chamadas na vista ground e 5,43 FPS na vista referência, por software. O custo aumentou com arquitetura e efeitos em relação à etapa de sombras anterior; o kit estático continua dentro do orçamento e o perfil real de GPU deve ser medido antes de lançar.

Reproduzir:
```sh
python3 tools/art_pipeline/pipeline.py validate
python3 tools/art_pipeline/pipeline.py check-game
npm --prefix server test
# Em outro terminal, com servidor presente:
godot --headless --path client res://tests/arena_live_probe.tscn
# Requer desktop gráfico:
mkdir -p art-review/citadel-release
godot --path client --rendering-method mobile --resolution 1280x720 res://tests/arena_live_review.tscn -- --state=gallery --dir=art-review/citadel-release
```
