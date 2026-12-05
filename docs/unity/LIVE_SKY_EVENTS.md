# Eventos ao vivo — Ruínas Celestes

**Primeira vertical jogável do sistema:** três fenômenos autorais das Ruínas Celestes, independentes de eliminações. Este relatório preserva o primeiro checkpoint: os outros quinze eram backlog nesse momento. Consulte o [estado atual da produção](LIVE_EVENTS_DESIGN.md), incluindo a vertical posterior da Cidadela. Os três rituais atuais conservam seus valores de dano, cargas e contrajogo. Nenhum pacote, asset proprietário ou serviço pago foi adicionado.

## Os acontecimentos

| Evento | Aviso | Clímax | Saída | Regra de partida |
|---|---:|---:|---:|---|
| Maré de Nuvens | 3,5 s | 12 s | 3,5 s | Cenográfica |
| Cortejo dos Leviatãs | 3,8 s | 15 s | 4 s | Cenográfica |
| Virada dos Ventos | 3,5 s | 12 s | 3 s | Gravidade global 0,78 durante clímax, entrada/saída interpoladas |

- **Maré:** a densidade óptica 3D existente ganha uma frente móvel de nuvens de aproximadamente 42–46 m de elevação distante. A nuca do campo varia em ondas e as ruínas periféricas são envolvidas, enquanto a banda acima das plataformas dentro de 45 m continua excluída. Não é neblina plana sobre a câmera; é a mesma integração de radiância volumétrica cortada pela profundidade opaca. A fonte solar perde parte da intensidade sem girar e as cascatas distantes se dissolvem na nova altura de nuvem.
- **Cortejo:** três leviatãs originais cruzam o céu em órbitas e altitudes diferentes. Cada criatura nasce de uma malha fechada procedural compartilhada: corpo alongado, barbatanas esculpidas, cauda bifurcada, cristas de vapor e pequenos olhos âmbar. O shader usa o campo 3D de nuvem, iluminação coerente com a fonte, cauda animada e dissolução espacial no aviso/saída. No piloto, o passe de atmosfera apagava a criatura opaca porque a profundidade/normais não acompanhava a malha; a correção compartilha deformação e dissolução nos três passes. A captura ampla real confirma a silhueta, ainda parcialmente ocultável pelo arco central dependendo da câmera. As silhuetas estão acima das ruínas distantes; nenhuma criatura tem collider, dano, inteligência inimiga ou hitbox. O sol é atenuado, não reposicionado.
- **Virada:** correntes ascendentes em arcos longos percorrem o horizonte como fitas translúcidas, com núcleo de seda prateada e matizes azul/dourado. O fluxo do campo de nuvem acelera, a própria malha visual das cascatas curva-se pelo vento a partir de sua boca ancorada; cabos intactos do guincho oscilam entre os mesmos pontos físicos. A gravidade de todos os magos diminui moderadamente: a queda demora mais, sem vento lateral incontornável, sem teletransporte, sem mover plataformas, sem mudar trajetória/dano dos feitiços. O aviso explica a modificação antes de começar.

O aviso inclui um selo integrado aos instrumentos do HUD, título, regra em português, contagem regressiva e barra por fase; não ocupa o retículo. Há três sinais sonoros originais sintetizados deterministicamente no runtime (onda de ar/cordas, chamado grave harmônico, vendaval/chimes), com novo acento de clímax e volume moderado. A geração e o tamanho dos clipes são testados; o dispositivo de áudio da nuvem não permite julgar a escuta final.

## Autoridade e propriedade de estado

- `Core/LiveEvents.cs` contém catálogo imutável do que existe, máquina de estados pura e PRNG xorshift32 estável por seed. Ordem sem repetição, primeiro anúncio entre 30–40 s, intervalo entre ocorrências de 27–33 s. Partida tem até 180 s; rejeita início sem tempo suficiente, sem exigir que os três apareçam em uma partida curta. O ID, seed e instante inicial são dados da autoridade. `TrainingSession.Begin` aceita seed explícita, a sessão normal escolhe uma nova. Não se adicionou protocolo de rede.
- `LiveEventDirector` liga a máquina de estados à apresentação por arena. Apenas o catálogo ativo participa da seleção. A sessão avalia no relógio fixo de simulação; os modificadores de gravidade/atrito de evento e ritual compõem-se em um único lugar, com o mesmo snapshot por tick para mago local e bots. Os presets apenas alteram renderização.
- `RitualController.Accepted` dispara depois da aceitação real de carga/tempo, antes da atmosfera e das marcas; uma tentativa recusada não interrompe evento. A aceitação encerra o evento primeiro, inclusive durante anúncio. A seleção interrompida é consumida para evitar repetição; a fila fica bloqueada durante aviso/clímax ritual e tem ao menos 8 s de respiro após o fim, além do intervalo próprio.
- `MapAtmosphere` concede um lease exclusivo de apresentação. Liberação antiga não restaura sobre nova ult. A aplicação usa os valores-base da arena; fim normal, preempção, fim de partida, lobby e troca de mapa removem a raiz do evento, malhas dinâmicas, clipe e vetores globais e restauram material de céu, fog, luz e densidade. Nenhum HP, setor ou colisor destruído em partida é reconstituído pela saída do evento.
- Revisão técnica aciona o mesmo diretor via `ReviewControlled` e relógio escolhido, não expõe um botão/comando ao jogador normal. A autoridade existente continua offline na Unity; integração host futura transporta IDs, seeds e timestamps, nunca partículas ou uma rede paralela.

## Orçamento e reprodução

A Maré usa zero mesh de evento e o limite existente de 22 passos de integração no Alto (menos em Médio/Batata). Os três Leviatãs compartilham a mesma malha de 6.656 triângulos; aparecem nos três presets para que a assinatura não desapareça. Cada fita de vento tem 128 triângulos e duas faces de geometria cruzadas, com 12/9/6 instâncias respectivamente; não há sombras adicionais de mesh nem novos render targets. Malhas, shaders e áudio são originais, versionados como fonte C#/HLSL — sem aumentar os 624 arquivos da biblioteca licenciada.

```sh
python tools/unity_pipeline/pipeline.py coretest
python tools/unity_pipeline/dev.py build --reuse-prepared --fast-build
python tools/unity_pipeline/review_live_events.py capture --player unity/Builds/Iteration/BrawlArcano.x86_64 --work art-review/art-next/live-sky/pilot --quality high --width 1024 --height 576 --frames 12 --glcore
# final release (Xvfb automático quando necessário):
python tools/unity_pipeline/dev.py build --reuse-prepared
python tools/unity_pipeline/review_live_events.py capture --glcore --frames 30
python tools/unity_pipeline/review_live_events.py report
```

O review captura seis fases por evento e preset: antes, aviso, ativo, amplo, recuperação, restaurado. Antes/ativo medem frames reais do player em uma câmera fixa com HUD, por amostra nativa, enquanto a timeline de revisão controla as fases. Os contadores de draw calls, memória e device são reais; llvmpipe não equivale à GPU física. A comparação de geometria usa a inspeção dos seis prefabs do checkpoint anterior. A ferramenta falha se uma fase, restauração, perfil ou arquivo de captura estiver ausente.

## Validação final no executável

Linux release LZ4HC, Unity 6000.3.30f1, OpenGL Core/llvmpipe, 1280×720. Cada linha tem 30 amostras antes e 30 durante o clímax, câmera e resolução iguais. Foram capturadas seis fases em cada combinação (54 imagens reais). Todos os nove relatórios confirmaram a restauração e a mesma quantidade de colliders. A inspeção dos seis prefabs é inteiramente idêntica ao checkpoint anterior.

| Evento | Perfil | Draw calls antes → ativo | Frame mediano de software (ms) antes → ativo | RT ativo (MiB) | Memória utilizada ativa (MiB) |
|---|---|---:|---:|---:|---:|
| Maré | Alto | 2.409 → 2.409 | 309.2 → 305.6 | 51.78 | 315.49 |
| Maré | Médio | 2.296 → 2.296 | 225.1 → 236.6 | 31.15 | 315.77 |
| Maré | Batata | 1.087 → 1.087 | 121.4 → 133.6 | 11.97 | 315.28 |
| Leviatãs | Alto | 2.409 → 2.411 | 296.8 → 296.7 | 51.78 | 316.12 |
| Leviatãs | Médio | 2.296 → 2.298 | 223.2 → 227.4 | 31.15 | 316.72 |
| Leviatãs | Batata | 1.087 → 1.088 | 123.8 → 118.9 | 11.97 | 315.73 |
| Virada | Alto | 2.409 → 2.415 | 296.5 → 299.2 | 51.78 | 315.30 |
| Virada | Médio | 2.296 → 2.299 | 219.8 → 228.1 | 31.15 | 315.90 |
| Virada | Batata | 1.087 → 1.090 | 123.0 → 129.8 | 11.97 | 315.12 |

O tamanho release passou de **355.758.226 para 355.833.846 bytes** (+75.620 bytes). Não foi necessário novo banco de texturas, modelos externos ou render targets. O custo de draws do clímax no Alto varia de zero a seis chamadas adicionais nesta câmera. Os contadores não são FPS garantidos em hardware real.

**57 testes Unity aprovados** (19 EditMode + 38 PlayMode), 290 asserções Core, 94 scripts validados e 624 assets verificados. A alteração de gravidade foi provada no deslocamento do mago, e a interrupção por ritual aceito não vazou o estado. Os três perfis mantêm a silhueta dos Leviatãs e a leitura da travessia. Há margem para evoluir escala e sutileza do vapor da criatura: a câmera frontal pode ocultá-la parcialmente pelo arco, então a revisão inclui uma vista ampla.

![Antes, clímax e horizonte no player real](media/live-sky-comparison.webp)

![Aviso, clímax, recuperação e restauração](media/live-sky-phases.webp)

![Alto, Médio e Batata nos três acontecimentos](media/live-sky-profiles.webp)

[Maré ampla](media/live-sky_tide-wide.webp) · [Leviatã amplo](media/live-sky_leviathans-wide.webp) · [Vento amplo](media/live-sky_windturn-wide.webp) · [Relatório nativo completo](live-sky-report.json).

