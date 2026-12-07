---
name: game-multiplayer
description: Alterar ou verificar fluxo cooperativo/competitivo, conexão, bots, eventos e sincronização.
---

# game-multiplayer

## Quando usar
Alterar ou verificar fluxo cooperativo/competitivo, conexão, bots, eventos e sincronização.

## Ferramentas e processo
Node/TypeScript Colyseus 0.18 em `server/` (`BrawlRoom.ts`, `schema.ts`). Dados canônicos em `data/`. Cliente Unity: `unity/Assets/BrawlArcano/Networking/` e sessão de treino offline. Para arte, preserve schema, mensagens, colisões, eventos, tempo, ids e regra autoritativa. Nunca adicione dano novo só no cliente.

## Padrões técnicos e artísticos / critérios de qualidade
`npm --prefix server test` deve passar (FFA, 2v2, bots, rituais, hazards). Não expor credenciais. Não reescrever o servidor por mudança visual.

## Exemplo prático verificável
```sh
npm --prefix server ci
npm --prefix server test
npm --prefix server start
# Unity: Training.unity / network tests em tools/unity_pipeline
```

## Saída e formatos
Código TS/C# e testes; sem commit de `node_modules`.

## Integração
game-performance, game-visual-review. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md`. Sem serviços pagos.
