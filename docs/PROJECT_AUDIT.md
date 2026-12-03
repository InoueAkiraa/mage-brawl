# Auditoria e primeiro vertical slice

## Base auditada
- Repositório `InoueAkiraa/mage-brawl`, commit `985b53334c9f5305c99cc413dbf2c529b00f2b67` (main). Projeto Brawl Arcano, Godot 4.7.2 Mobile, GDScript + servidor Node/TypeScript Colyseus 0.18 (SDK Godot 0.18.10).
- Protótipo funcional: partidas FFA até 4 ou 2v2, bots, 24 feitiços em oito elementos, seleção do Grimório, dano e estado, dash/pulo, mira primeira pessoa, destruição/restauração de estruturas, plataformas com relógio sincronizado, armadilhas, lava e mapas com atrito próprio. Duelo competitivo, não exploração cooperativa; preservar proposta existente.
- `Data` lê JSON comum ao server e `Net` conecta ao Colyseus. `Game` orquestra câmera, magos, HUD e eventos; `Arena` monta pisos, ambiente, hazards e structures; `Structure` configura collider e visual, recebe HP e quebra/restaura. Personagem e cajado eram primitivos gerados em GDScript com animações procedurais.
- Cenas principais eram mínimas, geração em código. Piso procedural simples, materiais sólidos, céu procedural gradiente, ilhas distantes em cones. Não havia GLB/texturas de ambiente importadas, nem áudio. Já havia shaders de energia, anéis, lava, lente/distorsão, efeitos procedurais e dois pacotes de VFX (um com restrição de source). Ícones de elemento SVG. Renderer Mobile escolhido para hardware limitado.
- Server smoke já cobria estruturas, bots, magia e arena; probe GDExtension existente. Sem suíte de regressão artística/capturas de câmera fixa. Integração TripoSR Windows opcional existia, sem props versionados.

## Entrega inicial
| Área | Alteração |
|---|---|
| Identidade | Art Bible Cidadela Arcana; arquitetura arcana séria, materiais coerentes, mood independente por mapa. |
| Ilha (29 estruturas) | Torre, 14 colunas, 4 muros, 4 estátuas, 6 cristais, rocha da ilha, fundo e detalhes discretos de musgo; catálogo GLB, ajuste dentro das colisões. |
| Materiais | 22 PNGs procedurais, incluindo 7 materiais com albedo/normal/roughness e panorama; mips e normal imports. Piso em pedra com gravações e borda legível. |
| Câmera | Cajado GLB original, gema facetada muda com feitiço; animações existentes mantidas. |
| Áudio | Vento, cast, impacto, quebra e cristal — 5 WAVs originais, pool espacial e ambiente por mapa. |
| Produção | 10 modelos, códigos-fonte Blender/Python, .blend editável, manifesto SHA-256, 18 Agent Skills e comandos de geração/validação/captura. |
| Licença | Pacote restrito removido apenas da nova versão local; opcional com fallback; histórico upstream intacto e não publicado. |

Não modificar `client/data/arenas/*.json`, `client/data/spells.json` nem `server/`: mudanças apenas na apresentação do cliente. Os cinco mapas restantes continuam a utilizar as geometrias e perfis prévios; variações de dia/noite, personagens completos, interface, toda a biblioteca de áudio e VFX são próximas etapas, depois da avaliação do vertical slice.

## Verificação
A pipeline valida os 37 recursos originais e seus limites; estimativa conservadora de 123.895 triângulos para o kit de Ilha incluindo fundo/cajado/ornamentos, sem magos e VFX. GLBs importados com geração de LODs e shadow meshes. Material/texture compartilhados; MultiMesh para musgo e fundo sem sombras. Veja `ART_REVIEW.md` para os resultados reproduzíveis. O desempenho em GPU real precisa ser testado antes da versão comercial; a VM não tem GPU dedicada.
