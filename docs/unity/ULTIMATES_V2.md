# Ults — antecipação, catástrofe e retorno

As três ults permanecem desbloqueadas pelas eliminações e pelas regras existentes. O **aviso verdadeiro** de 1,8 s precede todos os impactos e modificadores; a mudança visual começa na aceitação real da invocação, não numa falsa simulação de dano. Envelope amostrado pelo relógio da simulação, com clímax rapidamente após a fase de aviso e retorno visual nos últimos 1,65 s. Os multiplicadores de combate ainda terminam no instante canônico da ult: nenhuma mudança oculta do balanceamento.

- **Chuva do Fim:** corpos de fogo agora aparecem 1,52 s antes de cada marca, inclusive antes do primeiro impacto, em trajetória acelerada real de 67 m. Núcleo mineral, cauda atmosférica de aproximadamente 35 m e camada externa em Médio/Alto. Contagem, dano, raio, knockback, queimadura e geometria de marcas preservados. Coroa luminosa ao redor da abertura calibrada da iluminação, horizonte vermelho/âmbar, chuva de cinzas e cometas distantes puramente cenográficos.
- **Ruptura Astral:** eclipse violeta centrado na fonte luminosa real, nebulosas, halos e linhas gravitacionais gigantes. Fragmentos suspensos ancorados em **setores vivos** acompanham o piso e desaparecem quando sua origem cai; não são hitboxes ou plataformas falsas. Gravidade global canônica de 0,46 durante a fase ativa, pulsos/dano/impulso real nas marcas.
- **Era do Silêncio:** aurora, cortinas glaciares e cristais externos; a superfície do piso recebe camada de geada de malha real, que acompanha estágio, visibilidade e movimento do setor. A camada possui renderizadores e MPBs próprios; nunca restaura por cima dos parâmetros de um material alterado por combate. Lava, runas e bronze excluídos da geada; marcas de frio geram zona real e a fricção global canônica de 0,36 continua ativa pelo tempo original.

## Transformação atmosférica

A mesma função de céu atende o skybox e a reconstrução por profundidade. Preserva textura e rotação do panorama, tint original, exposição e direção real da luz. Estilos e envelope são uniformes globais zerados ao limpar a propriedade da ult; nenhum material compartilhado do mapa é substituído permanentemente. O método `BeginWeather` inicia a apresentação durante o aviso, portanto `ActiveWeather` já se encontra preenchido, mas `RitualController.running` ainda é falso e os modificadores são neutros.

A autoridade aceita a ult **antes** de encerrar um evento ao vivo; tentativa rejeitada não interrompe o fenômeno. Lease de evento antigo não restaura em cima da ult. Câmera, projéteis, danos, rig e Godot/servidor preservados. A restauração visual não reconstitui estruturas, piso ou HP já danificados pela ult.

## Revisão técnica

`RitualReviewCapture` passa pela invocação carregada real, amostra avisos/antecipação/primeiro impacto/clímax/horizonte/recuperação/retorno, contabiliza impactos confirmados, HP perdido e perfis antes/durante, e verifica restauração natural (não uma troca forçada de cena). `review_rituals.py` valida as imagens, contadores, fonte de luz, regras e a preservação do dano real.

```sh
python tools/unity_pipeline/review_rituals.py capture --arena island --frames 8 --width 960 --height 540 --glcore
python tools/unity_pipeline/review_rituals.py report --arena island --frames 8 --width 960 --height 540
```

## Evidência no executável — Cidadela

![Antes, clímax e horizonte das três ults](media/ritual-island-comparison.webp)

![Aproximação, impacto, recuperação e retorno](media/ritual-island-phases.webp)

![Três ults nos três presets](media/ritual-island-profiles.webp)

Na seed de revisão, as marcas autoritativas e a perda de HP final foram idênticas entre os três presets (soma das estruturas, do terreno e dos atores atingidos, não dano fixo por alvo). A restauração do clima **não** restaurou o dano.

| Ult | Marcas confirmadas | HP estruturas | HP terreno | HP atores |
|---|---:|---:|---:|---:|
| Chuva do Fim | 8/8 | 572.83 | 88.75 | 79.87 |
| Ruptura Astral | 6/6 | 168.00 | 63.65 | 38.55 |
| Era do Silêncio | 7/7 | 112.00 | 0.00 | 44.43 |

A camada de geada preserva os 1.080 slots visíveis elegíveis da Cidadela nos três perfis, mas acrescenta submissões de render nos setores; medir o custo em GPU física antes de decidir incorporar a máscara de geada aos shaders originais. Os sinais de invocação WAV originais e cues elementais por marca estão conectados ao cast/impacto. O dispositivo de saída de áudio física não estava disponível no host; não foi feita avaliação auditiva. A captura acelera a timeline entre as fases; a imagem de recuperação pode acumular impactos das marcas anteriores, portanto não representa a sua duração/spacing em tempo real. [Relatório da Cidadela](ritual-island-report.json) · [Métricas](PHENOMENA_VALIDATION.md).

### Revisão das outras cinco arenas

Além dos nove casos da Cidadela, as três ults foram recapturadas em Alto nas Ruínas Celestes, Geleira, Vulcão, Floresta e Santuário. Os **24 casos** de ult no mesmo executável passaram: contagens confirmadas 8/8, 6/6 e 7/7, respectivamente, geometria/colisores preservados, fonte celeste e propriedade atmosférica restauradas, dano real preservado. Foram examinadas 192 capturas de fases. No Vulcão, a camada de geada preserva o magma. A câmera cinematográfica de aproximação pode intersectar a copa da Floresta ou arcos do Santuário; as vistas de jogo, clímax e horizonte demonstram os efeitos. Como a timeline do ensaio é avançada entre etapas, algumas imagens de retorno ainda exibem partículas/zonas de combate (por exemplo, a zona fria no Vulcão); não representam um teste de expiração natural de todo o VFX de combate. A atmosfera e os multiplicadores foram restaurados e verificaram-se as perdas de HP.

![Clímax dos três rituais nas seis arenas](media/ritual-world-active.webp)

[Horizontes](media/ritual-world-wide.webp) · [Impactos reais](media/ritual-world-impact.webp) · [Relatório nativo](ritual-world-report.json).
