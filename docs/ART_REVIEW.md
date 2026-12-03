# Revisão visual e técnica — Ilha Flutuante

## Comparativo real em Godot
Capturas em Godot 4.7.2, renderer Mobile, resolução 1280×720, câmera fixa `tests/visual_review.tscn`. A revisão usou uma revisão original em worktree separado e esta contribuição, com o mesmo script de câmera. O ambiente cloud sem GPU dedicada usou Mesa Lavapipe Vulkan 1.4.305, extraído do pacote oficial Debian para uma pasta de usuário; nenhum driver ou sistema global foi alterado. Os artefatos de revisão ficam em `art-review/` (ignorado pelo Git): `01-antes.png`, `02-depois.png`, `03-torre.png`, `04-arena.png`, `05-borda.png`, `06-aquecimento.png` (lobby real conectado), `07-partida.png` (partida real com o servidor, render Mobile).

| Cena | FPS amostrado (6 frames após aquecimento) | Objetos | Primitivas reportadas pela Godot | Draw calls |
|---|---:|---:|---:|---:|
| Original, ground | 12,50 | 241 | 29.404 | 241 |
| Cidadela, ground | 6,89 | 42 | 217.499 | 42 |
| Cidadela, detalhe | 7,28 | 35 | 166.661 | 35 |
| Cidadela, ampla | 11,22 | 80 | 223.405 | 80 |
| Cidadela, borda | 9,34 | 52 | 225.525 | 52 |

Esses valores são **diagnóstico em CPU, não desempenho em GPU**. A geometria/material ficou mais rica, e as chamadas de desenho caíram pela importação e compartilhamento, mas existe custo de renderização no software comparado ao protótipo. As primitivas reportadas pelo motor podem incluir passes de sombra e não são iguais à estimativa offline do kit (123.895 triângulos). Necessário repetir no hardware-alvo (ex.: MX350) com partidas e VFX completos antes de estabelecer meta de FPS comercial. Não foi alterado o renderer padrão.

## Iterações de arte
1. Baseline: primitivas sólidas, iluminação rosa/violeta uniforme e piso com linhas simples. A nova biblioteca introduziu cantaria chanfrada, metal/pátina, detalhes celestes, cajado e textura de pedra.
2. Primeira revisão: materiais claros demais e contraste baixo. Reduzidos energia de luz ambiente/direcional e exposição, escurecida a paleta mineral, aprimorado o céu e a composição de fundo.
3. Refinamento: céu com disco solar e tintas direcionais, gema facetada, inlays maiores, musgo instanciado, menos triângulos de colunas, mipmaps, filtro trilinear e shader de chão simplificado. Mantidas a borda legível e todas as colisões/spawns.

## Testes
- `python3 tools/art_pipeline/pipeline.py validate`: PASS — 37 assets, UVs, dimensões, GLB auto-contidos, WAV PCM, hashes, orçamento.
- `godot --headless --path client res://tests/art_regression.tscn`: PASS — todas as 6 arenas, 29 + 12 + 18 + 17 + 88 + 18 estruturas, tipos/dimensões/HP/posição, GLBs de Ilha, destruição/restauração de coluna e cristal, moving floors, fallback de VFX opcional.
- `npm --prefix server run typecheck`: PASS.
- `npm --prefix server test`: PASS — experiência de servidor Colyseus, 2v2, dano, knock, estruturas, grimório, bots, lava, armadilhas, sky.
- `godot --headless --path client --script res://tests/net_probe.gd`: conectou, iniciou partida e recebeu eventos reais de impacto, knock, hit e destruição. O SDK tem avisos de objetos/recursos ao encerrar, identificados também no código/base original.
- `godot --headless --path client res://tests/gameplay_probe.tscn`: PASS — Game + Net reais com mago local e 3 bots, estado playing, impactos, destruição, abates. Detectada e corrigida corrida de callback de sala antiga em Net.leave(), sem mudança de protocolo ou servidor. Avisos de referência da classe Room do SDK no encerramento permanecem; não foram reescritas dependências vendorizadas. A mesma cena de teste com renderer Mobile e `-- --capture=...` também passou: local + 3 bots, fase playing, 45 impactos, 22 hits e 2 destruições na captura final.
- Sem alterações nos JSONs de arenas/magias nem em `server/`. Verificação de áudio por formato/ganho e execução dos eventos; o ambiente usa driver de áudio Dummy, portanto a escuta subjetiva é uma etapa de revisão em máquina com áudio.

## Próximos passos
Avaliar visual e desempenho em um PC com GPU. Após aprovação do dono/usuário, aplicar o kit aos demais mapas com perfil de atmosfera próprio, refinar personagens, animações, VFX, HUD e biblioteca sonora. Variações dia/noite para uma arena são futuras. A imagem de conceito é inspiração, enquanto as capturas mostram a implementação real. Não publicar fork/PR enquanto o mantenedor não resolver a restrição histórica do pacote Obssidian.
