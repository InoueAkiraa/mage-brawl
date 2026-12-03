---
name: game-performance
description: Medir/otimizar custo visual, memória, número de instâncias e desempenho de jogo.
---

# game-performance

## Quando usar
Medir/otimizar custo visual, memória, número de instâncias e desempenho de jogo.

## Ferramentas e processo
Godot profiler, --fps, visual_review com câmera/resolução/renderer fixos, model_stats e pipeline validate. Examine custos de geometria, superfícies, texturas, partículas, luzes e sombras. Compartilhe material/mesh, MultiMesh para ornamento, desabilite sombra no backdrop. Compare baseline e alteração sem mudar renderer ou resolution.

## Padrões técnicos e artísticos / critérios de qualidade
Kit estimado ≤180k tri sem magos/VFX, coluna ≤4500, textura usual 512². Pool de áudio 12. FPS software na nuvem é diagnóstico, não meta de GPU; confirmar MX350 ou hardware alvo antes de release. Não alterar regras para ganhar FPS.

## Exemplo prático verificável
`python3 tools/art_pipeline/pipeline.py validate`; `python3 tools/art_pipeline/pipeline.py review --renderer mobile --view wide`; `-- --fps --join --bots --start --autoplay` para teste real.

## Saída e formatos
Métricas e comparativo reproduzível, otimizações com critérios concretos.

## Integração
game-asset-pipeline, game-shader-development, game-visual-review. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
