# Cliente Unity — orientação

O cliente jogável é Unity 6.3 LTS em `unity/`. Dados canônicos em `data/`. Arte-fonte em `assets/`. Servidor Colyseus em `server/`.

## Leitura obrigatória

- [`unity/README.md`](../../unity/README.md) — bootstrap, controles, testes
- [`unity/AGENTS.md`](../../unity/AGENTS.md) — contrato para agentes
- [`VALIDATION.md`](VALIDATION.md) — checklist de validação
- [`AI_PIPELINE.md`](AI_PIPELINE.md) — pipeline de assets Unity
- [`../ART_BIBLE.md`](../ART_BIBLE.md) · [`../ASSET_LICENSES.md`](../ASSET_LICENSES.md)

## Estrutura

| Caminho | Papel |
|---|---|
| `unity/Assets/BrawlArcano/` | Código, VFX, cenas e builders do cliente |
| `data/` | `spells.json` e `arenas/*.json` compartilhados com o servidor |
| `assets/` | GLB/texturas/áudio/fontes para `tools/art_pipeline` e import Unity |
| `tools/unity_pipeline/` | Bootstrap, bake, testes, capturas do player |
| `server/` | Autoridade online de referência (Colyseus 0.18) |

Não altere IDs, danos, raios ou envelopes de colisão sem pedido explícito e testes do servidor.
