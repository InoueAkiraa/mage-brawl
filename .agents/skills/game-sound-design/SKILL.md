---
name: game-sound-design
description: Produzir sons de ambiente, magia, interação e UI sem serviços pagos.
---

# game-sound-design

## Quando usar
Sons de ambiente, magia, interação, destruição e interface.

## Ferramentas e processo
NumPy em `tools/art_pipeline/audio.py`; reprodução na Unity. Sementes fixas; pool limitado; loop por mapa.

## Padrões técnicos e artísticos / critérios de qualidade
PCM mono 44,1 kHz/16 bit; sem samples de terceiros sem licença. Não dispare som por frame nem altere estado de rede.

## Exemplo prático verificável
```sh
python3 tools/art_pipeline/pipeline.py generate audio
ffmpeg -i assets/art/citadel/audio/cast.wav -af volumedetect -f null -
```

## Saída e formatos
WAV original, hashes e mapeamento de eventos.

## Integração
game-magic-vfx, game-asset-licensing, game-performance. Sem serviços pagos.
