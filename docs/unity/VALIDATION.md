# Validação da migração — evidência real e limites

Data: 04/12/2026. Referência Godot: `403b3dc`. A branch de migração não modifica `client/` nem `server/`.

## Resultados executados (não simulados)

| Gate | Estado | Evidência |
|---|---|---|
| Godot e servidor originais | ✅ PASS | Godot 4.7.2: ART, EXTENDED ART, MENU KIT, LIVING ARENA, COMBAT RITUAL regressions — zero falhas; validação 87 assets originais e 24 pinturas. TypeScript typecheck, combat-balance, smoke FFA/2v2/hazards e ritual-network passaram. |
| Ponte de assets Blender | ✅ PASS | 43 GLB importados, exportados FBX e reimportados, geometria/tris e materiais correspondentes. Normais/UV finitas, sem triângulos degenerados detectados. Familiar: 6.984 tri, 17 ossos, 7.770 vértices de skin examinados, nenhum sem peso. Objeto extra de exibição de ossos do Blender foi detectado e removido da exportação. |
| Catálogo Unity | ✅ PASS | 143 entradas derivadas verificadas por SHA-256: 44 modelos (43 reaproveitados + selo procedural), 33 texturas, 19 áudios, 24 pinturas, 4 adornos de HUD, 2 pinturas de grimório, 4 arquivos de fonte/avisos, 6 de marca, 7 JSON. Sem pacote restrito. |
| Novo recurso procedural | ✅ PASS | Selo de spawn 784 tri, 2,2 m de diâmetro, 1,9 cm de altura, UV, bronze e runas; .blend editável e FBX realmente gerados. Reimportado/renderizado no Blender. Não é collider. |
| C# Core | ✅ PASS | .NET 10.0.404 compilou/reexecutou **241 asserções**: todas as arenas, floor/box/cyl, plataforma móvel, slots/presets, mana/recarga global, queimadura, molhado/raio, congelamento, vapor, cura, escudo, imunidade, ring-out/ritual state. Corrigida premissa incorreta de quatro spawns para a Geleira (seis) e tick de dano de 0,5 s. |
| C# API real da Unity | ✅ PASS | Roslyn compilou 6 assemblies (Core, Runtime, Editor, Networking, EditMode e PlayMode) contra **DLLs oficiais da versão 6000.3.30f1 instalada**, referências da template URP oficial, .NET Standard 2.1 e Colyseus 0.18.11. Valida C# e resolução de tipos/APIs; não é import de assets, execução da engine nem compilação de shader. |
| Schema do servidor | ✅ PASS | Codegen 5.0.52 / TypeScript 6.0.3 isolado: 7 classes C# iguais ao contrato do TS (whitespace normalizado). TS7 do servidor não oferece API do compilador JSON/codegen; servidor não alterado. |
| Conexão multiplayer real | ✅ PASS | Dois clientes .NET com as mesmas classes de transporte do Unity, sala Node real, parede replicada, projétil bloqueado, fogo derreteu, fase de partida, água molhou, 3 ring-outs creditados, marcas do ritual e multiplicador da gravidade em ambos, 4 jogadores com bots em outra sala. Último ensaio: 429 patches / 6 impactos (variável por timing). Não equivale a cliente Unity online completo. |
| Instalação Unity | ✅ PASS | Editor 6000.3.30f1 baixado do CDN oficial (4,56 GB; MD5 conferido com API de release), extraído (~8,3 GiB); `Unity -version` devolveu 6000.3.30f1. Hub 4.0.2 instalado de DEB oficial (SHA256 conferido), CLI 1.0.1 executa. |
| Infraestrutura AI-first | ✅ PASS parcial | CLI oficial adicionou `com.unity.pipeline` 1.0.1 ao manifesto. MCP stdio respondeu `initialize`, `tools/list` retornou `unity-cli-status` (sem Editor aberto). Analytics opt-out. Configuração opcional por projeto. |
| Unity Editor batch | 🚧 BLOQUEADO | Execução real do Editor retornou código 198: `No valid Unity Editor license found. Please activate your license.` CLI confirmou nenhuma licença ativa/conta autenticada. Nenhuma tentativa de burlá-la; **cena/prefabs baked, import, compilação de shaders e testes dentro do Editor não foram executados**. |
| Unity runtime e revisão visual | 🚧 PENDENTE | Aguardando licença legítima e display. Não há screenshot Unity nem FPS medido. As capturas abaixo são exclusivamente renders do modelo exportado no Blender. |

### Evidência visual de assets — Blender Cycles CPU, export FBX reimportado

| Familiar original (rig preservado) | Torre original | Selo novo (procedural) |
|---|---|---|
| ![Familiar](media/familiar-blender.webp) | ![Torre](media/tower-blender.webp) | ![Selo](media/spawn_marker-blender.webp) |

Os três modelos foram renderizados e inspecionados visualmente. Não são renders da Unity ou screenshots de jogo. Materiais nomeados e mapas originais reconectados no estúdio para conferência; direção de luz e aparência em URP ainda exigem julgamento na cena real.

## Reproduzir

Na raiz:
```sh
python3 tools/art_pipeline/pipeline.py validate
python3 tools/art_pipeline/pipeline.py check-game
npm --prefix server test
python3 tools/unity_pipeline/pipeline.py prepare
python3 tools/unity_pipeline/pipeline.py verify
python3 tools/unity_pipeline/pipeline.py coretest
python3 tools/unity_pipeline/pipeline.py schema
python3 tools/unity_pipeline/pipeline.py networktest
python3 tools/unity_pipeline/pipeline.py syntax
python3 tools/unity_pipeline/pipeline.py reference_compile
```
Os logs completos da sessão ficaram em `art-review/unity-migration/`. Arquivos derivados gerados ficam em `unity/Assets/BrawlArcano/Generated/` e não são duplicados no Git. O inventário versionado guarda origem, SHA da fonte, licença, métricas e caminho de saída.

## Desbloquear a Unity na nuvem
Editor instalado: `~/Unity/Hub/Editor/6000.3.30f1/Editor/Unity`
Unity Hub: `~/.local/bin/unityhub` · CLI: `~/.local/bin/unity`

Faça login na interface oficial da Unity, e ative Unity Personal se elegível (ou licença já possuída). A máquina precisa de autorização legítima, não de senha enviada ao chat. O CLI oferece `unity auth login` (abre o navegador) e `unity license activate --personal` após a autenticação apropriada; leia os termos e confirme pessoalmente. Após licença ativa, executar:

```sh
python3 tools/unity_pipeline/pipeline.py build
python3 tools/unity_pipeline/pipeline.py inspect
python3 tools/unity_pipeline/pipeline.py editmode
python3 tools/unity_pipeline/pipeline.py playmode
python3 tools/unity_pipeline/pipeline.py player
```

Abra o Editor, reinicie se o Input System exigir, e capture o lobby e combate via executável com `--review=lobby --capture=/path/lobby.png` / `--review=combat --capture=/path/combat.png`, sem `-nographics`. Revise controles, física, rig/FBX orientation/hand socket, HUD e clima de cada mapa. Se o teste falhar, corrija e reexecute; não promova a branch por causa de uma compilação isolada. Compare com `client/tests/visual_review.tscn` e partida Godot real; teste desempenho no hardware alvo e faça playtest. Migração integral e release Steam somente após essas etapas e ligação da apresentação multiplayer/6 arenas.

## Critérios de aceite de próxima etapa
- Editor gera/inspeciona os seis prefabs, 190 estruturas e o familiar; PlayMode efetivamente reproduz física e callbacks.
- Treino offline da Cidadela: grimoire/presets corretos, pelo menos um cast de cada tipo, dano e destruição verdadeira, gelo bloqueia e fogo derrete, respawn, vitória e rituais visíveis; comparar efeitos com originais.
- Multiplayer: apresentação sincronizada, movimentação local, interpolação remota, reconexão/saída, erro do servidor, FFA/2v2; dois clientes Unity e combinação Godot+Unity para o mesmo servidor.
- Mapas especiais: lava, obeliscos, plataformas, fricção, spawns, céu e perfis; catálogo de regras único.
- Medidas de frame time mediano/p90/p99, draws, triângulos, memória em Unity Profiler; perfil normal/econômico, hardware real. No Cloud sem GPU, não há comparação de FPS válida.
