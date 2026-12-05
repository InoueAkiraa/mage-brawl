# Cidadela Astral — pedra, juntas vivas e ótica dos minerais

Nova passagem de produção baseada nas [pranchas de construção](../reference/citadel-construction-sheet.png) e [piso](../reference/citadel-ground-production-sheet.png). Não copiar imagens dos concepts para as texturas. A versão anterior já tinha o observatório, guardiões e seis arenas em funcionamento; o problema mais visível era a superfície pouco mineral, juntas planas, cristais fosforescentes sem profundidade e estratos escuros/blocos na borda.

## Quatro materiais de superfície novos

Foram baixadas as texturas PBR originais CC0 oficiais [Sandstone Cracks](https://polyhaven.com/a/sandstone_cracks), [Rock Boulder Cracked](https://polyhaven.com/a/rock_boulder_cracked), [Rocky Trail 02](https://polyhaven.com/a/rocky_trail_02) e [Rock Pitted Mossy](https://polyhaven.com/a/rock_pitted_mossy), com 4 mapas por fonte (1K, normal OpenGL, cor, roughness e AO). A [licença e hashes](../../tools/unity_pipeline/third_party/citadel-surfaces/NOTICE.md) estão na biblioteca. Os scans são graduados para a paleta warm/mauve da Cidadela; o musgo incorpora a textura de vegetação da biblioteca CC0 anterior. O processador gera 16 mapas PBR, sem código/serviço pago e sem substituir o projeto original Godot.

- `CitadelPaving` é PBR nativo URP. Os vértices registram a distância real à junta, a umidade/abrigo e a tonalidade constante de cada pedra; microtextura normal e cor de scan quebram a repetição, misturando musgo apenas onde há abrigo. O canal verde de metallic/smoothness carrega AO, alpha suavidade real.
- As lajes usam um anel interior geométrico e vértices de chanfro, variação de superfície discreta, bordas lascadas e cama de terra/pedrisco aprofundada visualmente. Vegetação baixa e fragmentos surgem nas frestas e pertencem ao mesmo mesh/estágio do setor: desaparecem com o colapso do chão. O MeshCollider contínuo anterior, sete/oito/nove pedras por setor, altura macroscópica e 120 setores físicos permanecem. Nenhum novo obstáculo decorativo colide.
- Cantaria usa scan real de rocha com fissuras/esfoliação, normal e AO; a argamassa tem terra granulada. A base do observatório recebe o acabamento e marcas pequenas de musgo nos quatro degraus, com os quatro colliders preservados.
- Nova coluna astrolábica `hero_column` (Blender procedural, 4.652 triângulos reimportados, UV, normais e estágios validados) tem plinto moldurado, seis fiadas de segmentos independentes, duas linhas metálicas curvas, capital esculpido com pequenos diamantes. Dentro do mesmo envelope físico. Os 13 voussoirs dos arcos de borda agora têm bisel, molduras e losango de bronze, sobre pilares CC0 adaptados.
- A borda possui estratos um pouco mais conectados abaixo da linha de caminhada, material mineral, raízes e rochas de musgo CC0 reaproveitadas; ainda se vê claramente a borda jogável, os arcos externos nunca viram plataformas. Os fragmentos são vinculados ao setor que os sustenta.

## Cristais e efeitos

Quatro materiais de gema de mundo usam `AstralGem`: Crystal, AstralCrystal, ForestRelicCrystal e SanctuaryPortalCrystal. Amostragem em escala métrica local com deslocamento ótico aparente, inclusões irregulares, brilho interno seletivo, Fresnel, luz/sombra real e uma cor por bioma. Sem textura externa, sem cuba opaca neon e sem copiar a gema do jogo de referência. A emissão temporária continua ligada aos pulsos/estado de dano. O HUD, cajado e runas de advertência não são modificados.

O artefato de tempestade elétrica abandona a cúpula translúcida por uma nuvem de puffs orgânicos com iluminação breve sincronizada aos relâmpagos da zona. A água tem mais gotas físicas/cosméticas e cristas visíveis, preservando transparência para diferenciar do gelo. O raio, hitboxes, quantidade de dano e duração das magias não mudam.

## Revisão

Capturas de comparação antes/depois nas mesmas câmeras `reference`, `composition`, `ground-detail`, `edge` e destruição real; usar `review_arenas.py` em um executável Linux nativo. As seis arenas foram recapturadas nos seus moods originais. Os modelos e texturas acima também têm revisão independente de Blender, nunca rotulada como gameplay.

### Evidência desta revisão

[Comparação de quatro câmeras idênticas](media/citadel-relief-comparison.webp) · [Referência e jogo](media/citadel-relief-concept.webp) · [Coluna no Blender](media/citadel-relief-column.webp) · [Materiais](media/citadel-relief-materials.webp) · [Destruição](media/citadel-relief-physics.webp) · [Minerais nos seis mapas](media/citadel-relief-minerals.webp) · [Impactos de água e tempestade](media/citadel-relief-vfx.webp) · [Seis arenas](media/six-arena-current-comparison.webp).

- 609 ativos catalogados, 225 modelos e 318 texturas; 16 mapas de origem CC0 e 16 derivados. O FBX da coluna tem 4.652 triângulos e quatro estágios. A inspeção da Cidadela conta 120 setores físicos, 53 estruturas (43 com estágios de dano), 250 colocações da biblioteca, 761 renderers e 697.628 triângulos instanciados (624.444 anteriormente). A vegetação nova de 30 agrupamentos e os pequenos fragmentos decorativos não criam colisões adicionais.
- Build Foundation, 9 testes EditMode e 31 PlayMode aprovados na Unity 6000.3.30f1; 254 verificações C# de núcleo e 81 arquivos analisados sintaticamente. Executável Linux real de 511.053.416 bytes. Catálogo e hashes verificados.
- 29 capturas nativas nesta comparação: quatro anteriores, dez em seis arenas (cinco na Cidadela e uma em cada outro mapa), seis aproximações de minerais e nove fases reais de três conjurações. [Relatório de câmeras](media/citadel-relief-report.json) · [Minerais](media/citadel-relief-minerals.json) · [Conjurações](media/citadel-relief-vfx-report.json). Água, onda e tempestade aceitas; a tempestade reduziu a estrutura ao estágio 1. A nova nuvem foi checada por teste de composição, mas fica pouco visível no enquadramento do impacto; sua silhueta precisa de uma revisão de câmera própria.
- OpenGLCore/llvmpipe, 1280×720, mediana de referência 395,8 → 394,7 ms; composição 399,8 → 447,2 ms; piso 434,3 → 417,1 ms; borda 346,6 → 371,5 ms. Os renders anteriores coincidiram com preparação de assets e não são benchmark controlado; estes números não representam FPS de GPU física.

A meta artística continua aberta: reduzir a escala visual das lajes, enriquecer a densidade de arquitetura e a conexão dos volumes com o terreno, melhorar a leitura das nuvens mágicas e o fluxo de lava, e revisar os outros biomas nas pranchas. A hipótese de fidelidade integral não é sustentada ainda pelas capturas. Qualidade sonora, GPU física e multiplayer real também seguem pendentes.
