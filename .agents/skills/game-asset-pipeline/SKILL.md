---
name: game-asset-pipeline
description: Gerar, validar e importar modelos/texturas/áudio para a Unity.
---

# game-asset-pipeline

## Quando usar
Novo prop, textura, áudio ou pintura no catálogo.

## Ferramentas e processo
Blender CLI + `tools/art_pipeline/pipeline.py` + `tools/unity_pipeline/pipeline.py`. Defina tipo, medidas, material e origem; gere em `assets/`; valide UV/triângulos/hash; importe FBX/URP; capture no player.

## Padrões técnicos e artísticos / critérios de qualidade
Pivô na base, metros; texturas comuns 512², piso 1024²; nomes estáveis; SHA-256 no manifesto.

## Exemplo prático verificável
```sh
python3 tools/art_pipeline/pipeline.py generate models
python3 tools/art_pipeline/pipeline.py validate
python tools/unity_pipeline/pipeline.py bootstrap
```

## Saída e formatos
GLB/FBX, PNG/WAV, manifesto.

## Integração
game-asset-licensing, procedural-3d-modeling. Sem serviços pagos.
