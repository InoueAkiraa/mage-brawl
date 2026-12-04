# Menu — integração do BrawlArcano MenuKit

## Origem e contrato
O arquivo `BrawlArcano_MenuKit.zip` foi recebido diretamente do usuário. SHA-256: `17759871262e6d3dd9ea0bcd113337dea81c5326bff1e8aefba6418e70cacb9e`. A extração foi validada (paths, CRC e limites), e foram lidos `README.md`, `docs/PROMPT_PARA_IA.md`, `docs/INTEGRACAO.md` e `docs/ASSETS_E_ORIGEM.md`. Somente a pasta `godot/arcano_menu/` foi incorporada a `client/arcano_menu/`. O `source_art/logo_master.png` e o `project.godot` da demo ficaram fora de `res://`; o projeto original não foi sobrescrito.

As duas artes PNG estão intactas:
- `logo.png`: SHA-256 `7001a285af874ade249145592d524c16dc34da27b4788c81800f6f5cb70f84b6`.
- `logo_lite.png`: SHA-256 `1a52740ca8ad8231bef607e713269d280988d9f8d20e03ba76713d80aac763fd`.

O kit declara a origem original dos assets (logo fornecida/gerada para o jogo, símbolos e aura procedurais, WAVs sintetizados). Não foi reproduzida uma nova marca nem usada tipografia Label como substituta do logotipo. O uso comercial da referência continua sob responsabilidade do titular.

## Integração real
`client/scenes/main.tscn` e `scripts/main.gd` continuam sendo o ponto de entrada. `Menu` instancia `ArcaneTitle.tscn` em um host central acima do formulário e do Grimório. A hierarquia concentra a atenção na marca no primeiro contato; os oito elementos e 24 escolhas continuam acessíveis na mesma tela. Paleta abismo/púrpura/ouro/marfim, estados hover/pressed/focus/disabled, tooltip de feitiço também ao focar, símbolo SVG nos controles de utilidade e indicador de conexão. A arena 3D real permanece visível e com seu perfil de luz por mapa; `atmosphere.gdshader` do kit foi parametrizado como composição semitransparente, sem fundo opaco. `MenuShowcase` permanece apenas para demonstração independente.

O componente do kit conserva abertura cinematográfica, flutuação, parallax, aura, partículas e reflexo seletivo dourado. Acrescentamos suspensão explícita por visibilidade/modal, volume/barramento e troca econômica real de textura. O SVG e os três WAVs originais são utilizados; o áudio de interface usa o barramento `SFX` se existir ou `Master` no projeto atual. Um player reutilizável com limitação de hover evita disparos contínuos. Entrada não repete o som ao retornar de jogo ou modal. Sem plugins, rede, fontes baixadas ou APIs externas.

### Configurações de apresentação
- **Reduzir movimento:** título, atmosfera e câmera do menu imóveis; pulsos e partículas ficam estáticos. Não muda câmera de gameplay nem física.
- **Qualidade econômica:** a logo real `logo_lite.png` é carregada, 14 partículas, sem parallax/reflexo e sem o shader procedural em tela cheia. A arena 3D continua visível.
- **Sons/volume da interface:** mute e nível local de SFX, respeitando Master/SFX. Não altera áudio de gameplay.
- Preferências salvas em `user://menu_preferences.cfg`, separadas do `loadout.cfg`. Modal mantém o foco dentro de suas ações, retorna ao botão de origem e aceita `ui_cancel`. Sair exige confirmação e emite `exit_requested` conectado ao quit real no Main.
- `Main` chama `set_menu_active()` durante conexão e retorno, suspendendo tweens, sons e processamento de apresentação sem trocar `Data`, `Net` ou as regras de partida. Os sinais públicos do menu e as 24 escolhas permanecem funcionais.

## Validação
- Smoke test original do pacote, contra o projeto incorporado: `ARCANO_SMOKE_OK`.
- `res://tests/menu_kit_regression.tscn`: logo, entrada, qualidade/movimento/áudio, persistência, Tab de teclado, D-pad de controle, foco modal, cancelamento/saída, ocultação e retorno, prevenção de conexão duplicada, erro/retry.
- `res://tests/art_extended_regression.tscn`: 24 magias, oito grupos, seleção persistida e contrato dos modos.
- `res://tests/menu_flow_probe.tscn`: conexão real Colyseus em FFA, três bots, iniciar partida, voltar pelo sinal do HUD e reconectar 2v2. PASS. Avisos de objetos nativos do SDK no encerramento permanecem conhecidos.
- Capturas `art-review/menu-kit/` feitas da cena Main real (Godot 4.7.2, Vulkan Mobile, Mesa CPU), incluindo configurações, economia, confirmação de saída e resoluções reais 1024×768, 1280×720, 1600×900, 1920×1080 e 2560×1440. A primeira revisão identificou controles de rodapé cortados; movemos as ações de utilidade ao canto superior e validamos os limites da tela. A qualidade econômica foi verificada pela redução de recursos/efeitos; variação de FPS por software não representa benefício garantido em GPU real.

Reproduzir:
```sh
python3 tools/art_pipeline/pipeline.py check-game
# servidor em terminal separado:
npm --prefix server start
godot --headless --path client res://tests/menu_flow_probe.tscn
# na sessão gráfica:
mkdir -p art-review/menu-kit
godot --path client --rendering-method mobile --resolution 1280x720 res://tests/menu_review.tscn -- --state=normal --output=art-review/menu-kit/normal.png
```

Publicação/fork continua sujeita à autorização histórica do pacote restrito anterior, registrada em [ASSET_LICENSES.md](ASSET_LICENSES.md). Todos os commits permanecem locais.
