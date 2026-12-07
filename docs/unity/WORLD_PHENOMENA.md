# Fenômenos do mundo — as quatro arenas restantes

O mesmo diretor determinístico que controla os acontecimentos da Cidadela e Ruínas Celestes ganhou três assinaturas para cada uma das quatro outras arenas. A agenda é local e preparada para autoridade host por IDs/seed/tempo; não altera o protocolo Unity/servidor nem afirma multiplayer online implementado.

## Geleira

- **Aurora nas Fendas** — cortinas dobradas e animadas realmente em 3D, céu polar temporário e refletância fria. O ponto luminoso do panorama não gira.
- **A Rachadura Antiga** — fissuras irregulares de alto contraste, núcleo ciano elétrico, anel radial e fragmentos de gelo luminosos agrupados na malha dos setores reais vivos, limitados ao contorno e altura do piso. Seguem as transformações das plataformas, desaparecem se o setor já foi destruído e não reconstituem HP. Nesta versão, o fenômeno é cenográfico; dano continua a cargo das magias e armadilhas reais.
- **Sopro do Gigante Adormecido** — titã mineral esculpido, de olhos e runas luminosos, emerge do desfiladeiro entre correntes glaciais. O aviso anuncia atrito global multiplicado por 0,80 durante o clímax; não adiciona inimigo, collider ou zona de dano.

## Vulcão

- **Respiração do Caldeirão** — erupção colossal ancorada na cratera existente, pluma turbulenta, ondulações de condensação e fragmentos incandescentes que permanecem fora da área jogável.
- **Cinzas de Obsidiana** — frente escura atravessa a fonte luminosa real, atenua sua intensidade, e a emissão da lava pulsa. Uma propriedade global estreita do shader de lava, zerada na saída, não sobrescreve materiais/estados de combate.
- **Nascente Invertida** — seis canais de drenagem cenográficos existentes passam a lançar espirais de magma para o céu. A gravidade reduz a 0,84 após aviso; as regras dos perigos de lava e de suas plataformas são mantidas.

## Floresta

- **Floração Miraculosa** — flores modeladas, vinhas e folhas em uma onda de crescimento junto a 18 troncos reais, com pólen. Adereços de estruturas destruídas desaparecem.
- **Caminhada da Mata** — árvores colossais e articuladas atravessam o horizonte, além do perímetro com colisão; pernas, tronco e copas são malhas originais. O primeiro teste integrado revelou uma potência fracionária cujo arredondamento gerava NaN no extremo de uma pétala: a geração agora restringe o domínio e valida vértices, índices, normais e limites antes de subir a malha à GPU.
- **Carnaval dos Familiares** — quatro chapéus botânicos absurdos e cinco apresentações de adornos nos cajados (incluindo a primeira pessoa). Seguidores da transformação real de ossos/cajados, sob a raiz do evento, evitam substituir o rig ou copiar adereços para ragdolls. Conjuração, mão e cristal intactos.

## Santuário

- **Marcha dos Sinos Fantasmas** — sinos espectrais ocos, dois principais elevados e ampliados, badalos e ondas aéreas de ressonância atravessam o complexo.
- **Ressonância dos Oito Altares** — ogivas elevadas conectam oito estações e coroas de luz avançam pela sequência elemental. Não invocam ataques nem mudam carga de armadilha.
- **Lua Espelhada** — imagem lunar translúcida e arcadas de abadia invertidas no céu. É uma miragem, não nova fonte física: mantém lua original, direção das sombras, controles e colisões.

## Propriedade e custo

Todos os novos meshes e sinais sonoros são fontes procedurais originais. Raízes de apresentação pertencem ao diretor. Catálogo define avisos antes de qualquer modificador; regras do evento não dependem do preset. Restauração limpa raízes, efeitos transitórios, propriedades globais e poses de apresentação, inclusive quando uma ult aceita preempta um fenômeno. Todos os eventos novos são cenográficos, exceto os dois multiplicadores globais explicitamente anunciados (Geleira e Vulcão). Não há novo dano neutro disfarçado, ponte falsa, obstáculo físico ou reinício de HP.

| Assinatura | Orçamento de renderizadores Alto/Médio/Batata |
|---|---:|
| Aurora | 6 / 5 / 3 |
| Rachadura | Até 30 conforme setores elegíveis, densidade reduzida nos presets |
| Gigante | 11 / 9 / 6 |
| Caldeirão | 21 / 14 / 9 |
| Cinzas | 9 / 7 / 5 |
| Nascente | 20 / 14 / 9 |
| Floração | 21 / 16 / 10 |
| Caminhada | 12 / 9 / 6 |
| Carnaval | 9 / 9 / 9 |
| Sinos | 12 / 9 / 6 |
| Ressonância | 16 / 12 / 8 |
| Lua | 8 / 6 / 5 |

## Revisão nativa

A automação `review_phenomena.py` percorre os modos/fases do executável, valida JSON/imagens e gera uma prova vinculada ao hash do player/dados/assemblies. É retomável por combinação e usa uma instância gráfica de cada vez, evitando concorrência de renderização durante medições. Os gates incluem quantidade de objetos por perfil, HP, colisor, luz, atmosfera, restauração e rejeição/aceitação de ults.

```sh
python tools/unity_pipeline/dev.py build --reuse-prepared
python tools/unity_pipeline/review_phenomena.py --events --rituals --classic --frames 8 --width 960 --height 540
# depois dos testes Unity e das capturas:
python tools/unity_pipeline/review_live_events.py report --arena glacier --work art-review/art-next/phenomena-v3/live-glacier --frames 8 --width 960 --height 540
# repetir com volcano, forest e traps.
```

### Revisão de arte e comparações no player

A primeira rodada em Alto foi examinada visualmente antes de fechar os três perfis: ampliamos o contorno escuro e o núcleo luminoso das fissuras, substituímos a silhueta rochosa das cinzas por nuvens suaves, aproximamos o adereço do cajado na primeira pessoa do Carnaval e elevamos os sinos principais. A repetição dos 36 casos, nove de cada arena, passou nos gates e foi inspecionada nos três presets. Cada galeria provém do executável, não de concept art.

| Arena | Comparativo antes/clímax/horizonte | Fases e restauração | Perfis | Dados |
|---|---|---|---|---|
| Geleira | [Capturas](media/live-glacier-comparison.webp) | [Fases](media/live-glacier-phases.webp) | [Alto/Médio/Batata](media/live-glacier-profiles.webp) | [JSON](live-glacier-report.json) |
| Vulcão | [Capturas](media/live-volcano-comparison.webp) | [Fases](media/live-volcano-phases.webp) | [Alto/Médio/Batata](media/live-volcano-profiles.webp) | [JSON](live-volcano-report.json) |
| Floresta | [Capturas](media/live-forest-comparison.webp) | [Fases](media/live-forest-phases.webp) | [Alto/Médio/Batata](media/live-forest-profiles.webp) | [JSON](live-forest-report.json) |
| Santuário | [Capturas](media/live-traps-comparison.webp) | [Fases](media/live-traps-phases.webp) | [Alto/Médio/Batata](media/live-traps-profiles.webp) | [JSON](live-traps-report.json) |

Os gigantes da Floresta são deliberadamente distantes e podem ficar parcialmente ocultos pelo dossel no enquadramento de primeira pessoa; a captura ampla mostra o deslocamento. No Batata, as assinaturas e os avisos persistem: simplificam-se ornamentos, quantidade de elementos cenográficos e custo de apresentação, sem modificar a simulação.

[Índice de validação, memória, draws, tempo de quadro e limites do laboratório](PHENOMENA_VALIDATION.md).
