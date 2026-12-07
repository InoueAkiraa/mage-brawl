# Pipeline de produção — Brawl Arcano

O cliente jogável é Unity (`unity/`). Arte-fonte em `assets/`. Balanceamento em `data/`.

## Estado e ferramentas

Unity 6.3 LTS (URP), Blender 4.3+ (Python API e export GLTF/FBX), Python 3.12 (NumPy, SciPy, Pillow), Node 24 / Colyseus 0.18, FFmpeg. Sem GPU dedicada o review usa raster por CPU e não representa o hardware do jogador.

### Como reproduzir

```sh
python3 tools/art_pipeline/pipeline.py preflight
python3 -m venv tools/art_pipeline/.venv
# ative a venv e instale tools/art_pipeline/requirements.txt
python3 tools/art_pipeline/pipeline.py generate all
python3 tools/art_pipeline/pipeline.py validate
python3 tools/art_pipeline/pipeline.py check-game
npm --prefix server test
```

Capturas do jogo: `python tools/unity_pipeline/pipeline.py player` e scripts `review_*` em `tools/unity_pipeline/`. Não versionar caches, `Library/`, `node_modules`, `art-review/` ou binários de ferramentas.

## Fluxo

1. Consultar a Art Bible; escolher material, escala e envelope de colisão existente. Adicionar construtor em `tools/art_pipeline/models.py` (malha Blender, pivô na base, UVs em metros). O familiar vem de `familiar.py` / `source/familiar.blend`.
2. `textures.py` gera albedo/normal/roughness determinísticos; pinturas-fonte em `source/painted`. `audio.py` gera WAV PCM 44,1 kHz mono.
3. Exportar GLB; validar triângulos/UV com `pipeline.py validate`. A Unity importa via `tools/unity_pipeline` (FBX nativo, materiais URP).
4. Arte visual sobe em nós de apresentação; preservar física e IDs do JSON em `data/arenas/`.
5. `pipeline.py validate --write-manifest` atualiza `docs/asset_manifest.json`. Licenças em `docs/ASSET_LICENSES.md`.
6. Capturar o player Unity real, corrigir contraste/leitura, repetir. Smoke do servidor: `npm --prefix server test`.

Adornos da Ilha (`hanging_vine`, `orbit_chip`, `rim_post`, etc.) são gerados no mesmo `models.py` e instanciados sem colisão além do envelope canônico.

## Ilustrações de feitiços

Quatro folhas-mestre em `tools/art_pipeline/source/spell_art/` → 24 WebP 512² em `assets/art/spells/`. Ver [SPELL_ART.md](SPELL_ART.md).

## HUD e grimório

`pipeline.py generate hud` / `menu` produzem ornamentos e pinturas em `assets/art/hud/` e `assets/art/grimoire/`. No cliente, o grimório e o HUD vivem em `unity/Assets/BrawlArcano/UI/`. Ver [ARCANE_HUD.md](ARCANE_HUD.md) e [docs/unity/GRIMOIRE_HUD.md](unity/GRIMOIRE_HUD.md).

## Branding

Logo e áudio do MenuKit do usuário ficam em `assets/brand/` (PNG/WAV/SVG apenas). Sem cenas ou scripts de engine legados.

## Ferramentas avaliadas

Preferir CLI local (`art_pipeline`, `unity_pipeline`, Blender). Não instalar MCP redundante nem serviços pagos. TripoSR permanece opcional em `tools/triposr/` para props experimentais.
