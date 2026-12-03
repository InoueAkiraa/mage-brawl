---
name: game-sound-design
description: Produzir sons de ambiente, magia, interação, destruição e interface sem serviços pagos.
---

# game-sound-design

## Quando usar
Produzir sons de ambiente, magia, interação, destruição e interface sem serviços pagos.

## Ferramentas e processo
NumPy/FFT e wave em tools/art_pipeline/audio.py, FFmpeg para inspeção/processamento, ArcaneAudio para reprodução. Sementes fixas: vento periódico, chirps com envelope de cast, impactos por ruído filtrado, fragmentação e ressonância de cristal. Use evento existente Game._on_message para world(), cast local com pitch sutil. Pool limitado a 12 vozes e loop por mapa.

## Padrões técnicos e artísticos / critérios de qualidade
PCM mono 44,1 kHz/16 bit para fonte; sem clip, volume ambiente baixo, feedback claro, variação leve. Sem samples de terceiros sem licença. Não dispare som por frame ou altere o estado da rede.

## Exemplo prático verificável
`python3 tools/art_pipeline/pipeline.py generate audio`; `ffmpeg -i client/assets/art/citadel/audio/cast.wav -af volumedetect -f null -`.

## Saída e formatos
WAV original, import .wav.import, hashes e mapeamento de eventos.

## Integração
game-magic-vfx, game-asset-licensing, game-performance. Leia `docs/ART_BIBLE.md`, `docs/ART_PIPELINE.md` e `docs/ASSET_LICENSES.md` conforme a tarefa; execute a partir da raiz do projeto. Não instale serviços pagos.
