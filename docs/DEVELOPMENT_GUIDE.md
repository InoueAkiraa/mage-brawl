# Guia de desenvolvimento — Brawl Arcano

O cliente jogável é Unity (`unity/`). Os JSON canônicos de combate e arenas ficam em `data/`. O servidor Colyseus em `server/` é a autoridade online de referência.

## Começar

```bash
# Servidor
npm --prefix server ci
npm --prefix server start

# Cliente Unity — bootstrap e cena de treino
python tools/unity_pipeline/pipeline.py bootstrap
# Abra unity/ no Unity Hub → Training.unity → Play
```

Detalhes do cliente: [`unity/README.md`](../unity/README.md).

## Dados compartilhados

| Caminho | Conteúdo |
|---|---|
| `data/spells.json` | Feitiços, rituais, combate, jogador |
| `data/arenas/*.json` | Seis arenas: geometria, spawns, estruturas, clima |
| `assets/` | Fontes artísticas para pipelines (GLB, texturas, áudio, fontes) |

O servidor e a Unity leem os mesmos IDs, danos, raios e layouts. Não altere números de balanceamento sem atualizar testes.

## Testes

```bash
npm --prefix server run typecheck
npm --prefix server test
python3 tools/art_pipeline/pipeline.py validate
python3 tools/art_pipeline/pipeline.py check-game
python3 tools/combat_study.py
```

No cliente Unity: `coretest`, `syntax`, `playmode`, `player` e scripts `review_*` descritos em `unity/README.md`.

## Pipelines

- `tools/art_pipeline` — gera modelos/texturas/áudio/pinturas determinísticos (Blender + NumPy).
- `tools/unity_pipeline` — prepara FBX, bake de cenas, testes e capturas do player Unity.

## Contrato para agentes

Leia `AGENTS.md` e `unity/AGENTS.md`. Preserve protocolo e dados canônicos salvo pedido explícito de mudança mecânica.
