# Movimento, acabamento e reação física
O acabamento do cenário é parte permanente da identidade visual: pigmento, microgranulação e pontilhado estável da tela, preservando as cores e iluminação de cada mapa. O SMAA continua uma opção independente. Preferências antigas de textura são ignoradas e removidas na próxima gravação.

## Câmera de jogo
- A mira continua respondendo diretamente ao mouse, sem suavização de yaw/pitch que cause atraso. O balanço de caminhada é proporcional à velocidade real no chão (no máximo 3,8 cm vertical e 1,8 cm lateral); inclinação lateral de até 1,03°, leve retorno após o pouso e até +4° de FOV no dash.
- O braço/cajado acompanha aceleração e mouse com inércia limitada; o impulso da conjuração continua legível. O modo de movimento reduzido retira a oscilação, inclinação e expansão dinâmica de FOV, mas **não remove a textura**.
- Sons próprios de dois passos alternados e aterrissagem são disparados por distância percorrida e contato com o chão, não por teclas nem a cada frame. Uma voz local separada não rouba canais de magia. Ao sair da sala os sons transitórios param.

## Ragdoll
A eliminação confirmada pelo servidor substitui apenas a apresentação do familiar: uma cópia da última pose de 17 ossos, com 11 corpos rígidos e 10 juntas cone-twist, incluindo cabeça, tronco, braços e pernas. O impulso herda o deslocamento real e acrescenta uma cambalhota; a expressão e os membros soltos têm intenção cômica, sem gore. O cajado se desprende e gira como outro corpo rígido. O personagem vivo permanece sendo o mesmo CharacterBody3D, com colisão/timing de respawn originais.

Os corpos têm camada 0 e máscara 1 (cenário), nunca interagem com raycasts de magia, outros jogadores ou estado de rede. Máximo de quatro ragdolls ativos por partida, descarte após 3,6 s, ao cair abaixo da arena ou trocar/sair da sala.

## Verificação
```sh
python3 tools/art_pipeline/pipeline.py validate
python3 tools/art_pipeline/pipeline.py check-game
npm --prefix server test
godot --headless --path client res://tests/physical_motion_regression.tscn
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 960x540 --fixed-fps 24 res://tests/ragdoll_review.tscn -- --output=/absolute/review-directory
```
A cena de regressão testa passos, pouso, dash, modo de conforto, mira, articulações e distância entre juntas reais, descarte, respawn, camada de colisão e acabamento permanente. A cena de revisão captura 48 frames sequenciais da simulação na Cidadela (não é animação pré-renderizada).
