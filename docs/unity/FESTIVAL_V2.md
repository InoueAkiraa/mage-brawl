# Feira dos Relicários Impossíveis — quebra de linguagem visual

A ideia não é apenas trocar o cajado por outra versão estilizada, mas provocar uma mudança inesperada de direção artística dentro da fantasia. Ao lado dos quatro utensílios clássicos, uma segunda família de artefatos de outra realidade usa geometria industrial, carcaças chanfradas, metal escovado, cromado, borracha, vidro óptico, LCD e pequenas inscrições físicas.

| Família clássica | Família de outra realidade |
|---|---|
| Bule do Oráculo | Scanner Interdimensional |
| Sino do Riso | Câmera do Amanhã |
| Lamparina do Caos | Holofote da Realidade |
| Ampulheta Desastrada | Console do Outro Mundo |

Os quatro artefatos modernos são originais e fictícios; nenhum modelo, interface, animação ou mecanismo de arma real/proprietária foi reproduzido. O contraste vem da estética PBR **dentro** da direção artística estilizada, com a textura artística permanente do projeto preservada. São adereços não operacionais: continuam sendo cajados mágicos. Uma seed escolhe a família e a ordem dos quatro objetos, com o mesmo objeto para o local e sua representação no mundo.

A inspeção moderna é um gesto original de 2,05 s (aproximação e giro amplo do instrumento para mostrar detalhes ópticos), distinta do gesto clássico de 1,45 s. **I** ou D-pad acima; qualquer cast aceito, dash, morte, saída ou preempção cancela de maneira limpa. Mão, cristal, alcance, dano, recarga e comando continuam iguais.

A família moderna é demonstrada pela seed de partida 401 e a clássica pela 400; a matriz nativa cobre três presets da família moderna, inspeção, outros magos e família clássica. A madeira/bronze original e a malha ótica real se restauram sem duplicatas.

## Capturas nativas e orçamento

![Troca e inspeção no executável](media/festival-v2-comparison.webp)

![Artefatos dos outros magos, duas famílias](media/festival-v2-world.webp)

![Moderno em Alto, Médio e Batata](media/festival-v2-profiles.webp)

As quatro execuções verificaram quatro variantes distintas por partida, cinco representações (quatro no mundo e a local em primeira pessoa), cristal e grip, gesto cancelável, restauração, e 177 colisores antes/depois. O conteúdo permanece legível em Batata; o raster mais baixo suaviza as pequenas inscrições. Em ângulos específicos, reflexos intensos podem ocultar texto de micromaterial: ressalva artística, sem claim de fotorrealismo ou reprodução de outro jogo.

| Família / preset | Triângulos únicos das relíquias | Draws antes → ativo | Mediana ms antes → ativo | Deslocamento da inspeção |
|---|---:|---:|---:|---:|
| Moderna / Alto | 35,790 | 6166 → 6157 | 342.6 → 334.9 | 0.248 m |
| Moderna / Médio | 35,790 | 5828 → 5816 | 264.4 → 260.7 | 0.248 m |
| Moderna / Batata | 35,790 | 2943 → 2941 | 172.4 → 163.0 | 0.249 m |
| Clássica / Alto | 39,136 | 6166 → 6157 | 342.0 → 339.2 | 0.110 m |

Amostra pareada de 8 frames em 960×540, OpenGL Core/llvmpipe, sem inferir desempenho em GPU física. [Relatório nativo completo](festival-v2-report.json) · [Índice de validação](PHENOMENA_VALIDATION.md).
