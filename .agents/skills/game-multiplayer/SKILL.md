---
name: game-multiplayer
description: Alterar ou verificar fluxo cooperativo/competitivo, conexão, bots, eventos e sincronização.
---

# game-multiplayer

## Quando usar
Alterar ou verificar fluxo cooperativo/competitivo, conexão, bots, eventos e sincronização.

## Ferramentas e processo
Node/TypeScript Colyseus 0.18, GDExtension oficial, server/src/BrawlRoom.ts e schema.ts, game.gd/net.gd. Leia os JSON compartilhados. Para arte, preserve schema, mensagens, colisões, eventos, tempo, ids e regra autoritativa. Para funcionalidade futura, faça alterações coordenadas e testes ponta a ponta, nunca adicione novos efeitos de dano no cliente.

## Padrões técnicos e artísticos / critérios de qualidade
`npm test` deve passar; jogos FFA e 2v2, bots, dano/destruição/respawn e mapas especiais. Não expor credenciais/serviço sem autorização. Não reescrever servidor para uma mudança visual.

## Exemplo prático verificável
`npm --prefix server ci` / `npm --prefix server test`; com `npm --prefix server start`, `godot --headless --path client --script res://tests/net_probe.gd` e `godot --headless --path client res://tests/gameplay_probe.tscn`.

## Saída e formatos
Código TS/GDScript e testes de regressão; logs no review, não commit de node_modules.

## Integração
godot-game-development, game-performance, game-visual-review. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
