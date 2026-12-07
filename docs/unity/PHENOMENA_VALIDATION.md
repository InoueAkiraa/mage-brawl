# Validação nativa — fenômenos, artefatos e ults

Índice gerado dos relatórios JSON nativos, não de imagens de conceito. O catálogo Unity contém **18 eventos ao vivo, três por arena**. A matriz principal contém **49 revisões**: 36 das quatro novas arenas, três da família moderna da Feira, uma da clássica e nove das ults na Cidadela. Os cinco eventos de checkpoints anteriores foram recapturados nos três perfis, no mesmo build, acrescentando 15 casos. São **54 pares evento/perfil distintos**, sem contar a família clássica adicional, e nove revisões de ritual.

- Executável Linux release LZ4HC: **356,038,316 bytes** (+137,189 desde a Cidadela).
- Testes Unity: **63 aprovados** (19 EditMode + 44 PlayMode); 510 asserções Core; 106 scripts verificados.
- Matriz principal: 330 PNGs únicos de fases/inspeções, capturados do player; 49/49 casos, SHA-256 do executável/dados/assemblies: `d38a8b7d3ed59242274c99ea4990ea6bd4013a1c44b439af1221e1d6eadf4ca1`.
- Seis fingerprints de terreno iguais aos checkpoints anteriores. Estado físico e dano real não são restaurados indevidamente; variações temporárias são descartadas.
- Dispositivo: llvmpipe (LLVM 19.1.7, 256 bits). **llvmpipe é renderização por software, não o desempenho de uma placa de vídeo física.**
- 960×540, oito frames antes/oito durante o clímax na matriz atual. Todos os pares abaixo foram medidos no mesmo build; os relatórios históricos de 1280×720/30 frames permanecem separados. Comparações são pareadas dentro do mesmo caso; amostras curtas não são benchmark de FPS sustentado.

Cada célula indica **mediana do tempo de frame** (antes → ativo), **mediana de draw calls** e **memória Unity usada** (MiB; não VRAM física). Os relatórios guardam também contadores de triângulos, SetPass, memória reservada e render textures.

## Eventos — orçamento e medições reais

| Arena / evento | Alto | Médio | Batata |
|---|---:|---:|---:|
| [Ruínas Celestes · Maré de Nuvens](previous-events-current-report.json) | 208.3 → 206.1 ms<br>2409 → 2409 draws<br>316.0 → 316.4 MiB | 168.3 → 173.9 ms<br>2298 → 2298 draws<br>316.0 → 316.9 MiB | 92.5 → 96.9 ms<br>1087 → 1087 draws<br>315.5 → 316.4 MiB |
| [Ruínas Celestes · Cortejo dos Leviatãs](previous-events-current-report.json) | 212.5 → 200.5 ms<br>2409 → 2411 draws<br>316.0 → 317.0 MiB | 174.8 → 162.1 ms<br>2298 → 2300 draws<br>315.6 → 316.8 MiB | 93.9 → 95.6 ms<br>1087 → 1088 draws<br>315.9 → 317.0 MiB |
| [Ruínas Celestes · Virada dos Ventos](previous-events-current-report.json) | 198.3 → 194.4 ms<br>2409 → 2415 draws<br>315.7 → 316.4 MiB | 176.8 → 176.2 ms<br>2298 → 2301 draws<br>315.9 → 316.8 MiB | 94.0 → 97.8 ms<br>1087 → 1090 draws<br>315.0 → 316.2 MiB |
| [Cidadela · Arquivo Celeste](previous-events-current-report.json) | 335.9 → 335.5 ms<br>6166 → 6170 draws<br>324.3 → 326.7 MiB | 275.0 → 280.4 ms<br>5828 → 5831 draws<br>324.5 → 326.4 MiB | 160.8 → 165.2 ms<br>2943 → 2946 draws<br>323.0 → 324.9 MiB |
| [Cidadela · Desfile dos Distritos Perdidos](previous-events-current-report.json) | 325.6 → 332.7 ms<br>6166 → 6165 draws<br>324.1 → 325.6 MiB | 271.3 → 296.1 ms<br>5828 → 5827 draws<br>324.4 → 325.7 MiB | 164.6 → 174.5 ms<br>2944 → 2943 draws<br>323.4 → 324.4 MiB |
| [Cidadela · Feira dos Relicários Impossíveis](festival-v2-report.json) | 342.6 → 334.9 ms<br>6166 → 6157 draws<br>324.7 → 326.9 MiB | 264.4 → 260.7 ms<br>5828 → 5816 draws<br>325.1 → 326.6 MiB | 172.4 → 163.0 ms<br>2943 → 2941 draws<br>323.0 → 327.0 MiB |
| [Geleira · Aurora nas Fendas](live-glacier-report.json) | 222.1 → 229.9 ms<br>3363 → 3366 draws<br>315.5 → 316.5 MiB | 175.9 → 181.2 ms<br>3307 → 3309 draws<br>315.5 → 316.4 MiB | 101.9 → 101.9 ms<br>1665 → 1666 draws<br>314.5 → 315.4 MiB |
| [Geleira · A Rachadura Antiga](live-glacier-report.json) | 221.4 → 200.6 ms<br>3363 → 3384 draws<br>315.0 → 316.2 MiB | 183.6 → 171.2 ms<br>3307 → 3323 draws<br>316.0 → 317.1 MiB | 98.3 → 99.7 ms<br>1665 → 1678 draws<br>314.9 → 315.8 MiB |
| [Geleira · Sopro do Gigante Adormecido](live-glacier-report.json) | 194.2 → 211.9 ms<br>3047 → 3059 draws<br>315.1 → 316.4 MiB | 172.0 → 184.2 ms<br>2905 → 2915 draws<br>316.0 → 318.0 MiB | 96.2 → 105.4 ms<br>1530 → 1536 draws<br>315.0 → 316.5 MiB |
| [Vulcão · Respiração do Caldeirão](live-volcano-report.json) | 207.1 → 206.9 ms<br>2024 → 2045 draws<br>312.7 → 313.4 MiB | 221.0 → 177.7 ms<br>1898 → 1912 draws<br>313.3 → 314.2 MiB | 101.1 → 97.6 ms<br>1145 → 1153 draws<br>312.3 → 313.4 MiB |
| [Vulcão · Cinzas de Obsidiana](live-volcano-report.json) | 198.4 → 203.4 ms<br>2024 → 2033 draws<br>313.0 → 314.0 MiB | 166.5 → 167.6 ms<br>1898 → 1906 draws<br>313.4 → 314.4 MiB | 116.7 → 114.5 ms<br>1144 → 1149 draws<br>312.7 → 313.7 MiB |
| [Vulcão · Nascente Invertida](live-volcano-report.json) | 215.6 → 223.3 ms<br>2132 → 2140 draws<br>312.9 → 314.1 MiB | 214.9 → 192.4 ms<br>1997 → 2001 draws<br>313.5 → 314.1 MiB | 102.0 → 110.2 ms<br>1207 → 1210 draws<br>312.3 → 313.1 MiB |
| [Floresta · Floração Miraculosa](live-forest-report.json) | 339.6 → 337.9 ms<br>3186 → 3202 draws<br>311.6 → 313.2 MiB | 285.6 → 265.2 ms<br>3097 → 3108 draws<br>311.3 → 312.3 MiB | 149.0 → 141.1 ms<br>1509 → 1512 draws<br>310.1 → 311.9 MiB |
| [Floresta · Caminhada da Mata](live-forest-report.json) | 372.3 → 382.0 ms<br>3817 → 3831 draws<br>311.9 → 312.9 MiB | 306.8 → 297.5 ms<br>3811 → 3823 draws<br>311.6 → 313.6 MiB | 164.5 → 179.1 ms<br>2050 → 2053 draws<br>310.0 → 311.0 MiB |
| [Floresta · Carnaval dos Familiares](live-forest-report.json) | 382.1 → 386.2 ms<br>5631 → 5655 draws<br>312.1 → 314.3 MiB | 322.4 → 301.3 ms<br>4740 → 4758 draws<br>312.2 → 314.1 MiB | 169.0 → 154.5 ms<br>2200 → 2210 draws<br>309.9 → 311.7 MiB |
| [Santuário · Marcha dos Sinos Fantasmas](live-traps-report.json) | 197.6 → 207.4 ms<br>1728 → 1734 draws<br>294.2 → 295.6 MiB | 180.9 → 174.6 ms<br>1650 → 1656 draws<br>295.0 → 296.5 MiB | 102.9 → 101.5 ms<br>998 → 1004 draws<br>293.8 → 295.9 MiB |
| [Santuário · Ressonância dos Oito Altares](live-traps-report.json) | 198.7 → 201.4 ms<br>1728 → 1733 draws<br>293.7 → 295.0 MiB | 181.4 → 181.1 ms<br>1650 → 1653 draws<br>295.1 → 296.0 MiB | 95.7 → 100.9 ms<br>998 → 1001 draws<br>294.3 → 295.2 MiB |
| [Santuário · Lua Espelhada](live-traps-report.json) | 196.2 → 199.5 ms<br>1733 → 1741 draws<br>293.6 → 295.0 MiB | 170.1 → 167.4 ms<br>1648 → 1654 draws<br>294.3 → 295.7 MiB | 106.8 → 111.3 ms<br>997 → 1002 draws<br>294.1 → 295.4 MiB |

[Recapturas das Ruínas Celestes e Cidadela](media/previous-events-current-profiles.webp), no mesmo player desta matriz.

## Ults — Cidadela

| Ritual | Alto | Médio | Batata |
|---|---:|---:|---:|
| [Chuva do Fim](ritual-island-report.json) | 314.3 → 355.1 ms<br>6153 → 6295 draws<br>324.7 → 325.5 MiB | 298.7 → 269.0 ms<br>5831 → 5962 draws<br>324.7 → 325.7 MiB | 158.9 → 208.9 ms<br>2942 → 3067 draws<br>322.7 → 324.6 MiB |
| [Ruptura Astral](ritual-island-report.json) | 327.7 → 368.2 ms<br>6153 → 6265 draws<br>324.1 → 324.9 MiB | 260.1 → 304.6 ms<br>5831 → 5936 draws<br>324.6 → 325.4 MiB | 159.9 → 170.0 ms<br>2942 → 3040 draws<br>323.0 → 324.4 MiB |
| [Era do Silêncio](ritual-island-report.json) | 325.2 → 371.5 ms<br>6153 → 7515 draws<br>324.1 → 326.9 MiB | 275.1 → 323.4 ms<br>5831 → 7175 draws<br>324.3 → 327.5 MiB | 167.1 → 192.6 ms<br>2942 → 4258 draws<br>323.4 → 326.1 MiB |

**Extensão nativa:** as três ults também foram revisadas em Alto nas outras cinco arenas, 15 casos adicionais, no mesmo build. [Clímax por arena](media/ritual-world-active.webp) · [Céu e horizonte](media/ritual-world-wide.webp) · [Impactos autoritativos](media/ritual-world-impact.webp) · [Relatório completo](ritual-world-report.json). A Cidadela mantém os três perfis.


**Total de revisões no mesmo build:** 79 casos, incluindo as famílias da Feira e ults.

A família clássica também foi recapturada em Alto na seed 400: 342.0 → 339.2 ms; 6166 → 6157 draws; 324.2 → 326.2 MiB.

## Evidência visual e relatórios

- [Ruínas Celestes](LIVE_SKY_EVENTS.md) · [Cidadela](LIVE_CITADEL_EVENTS.md) · [Quatro arenas](WORLD_PHENOMENA.md)
- [Ults](ULTIMATES_V2.md) · [Feira e inspeção](FESTIVAL_V2.md) · [Auditoria de luz](CELESTIAL_LIGHTING.md)
- [Geleira](media/live-glacier-comparison.webp) · [Vulcão](media/live-volcano-comparison.webp) · [Floresta](media/live-forest-comparison.webp) · [Santuário](media/live-traps-comparison.webp)
- [Rituais](media/ritual-island-phases.webp) · [Famílias da Feira](media/festival-v2-comparison.webp)

Os modos de captura usam o mesmo diretor/estado de combate, com relógio amostrado para repetir as fases e contrajogo verificável. A integração online Unity com o servidor Unity ainda não está implementada; as interfaces por ID/seed/tempo são preparação para autoridade de host. O teste artístico não significa identidade pixel a pixel com as concepts nem prova de FPS em GPU física.
