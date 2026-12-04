# Pipeline de produção — Brawl Arcano

## Estado e ferramentas
Base auditada: `985b53334c9f5305c99cc413dbf2c529b00f2b67`. Godot 4.7.2 (Mobile, GDScript), Blender 4.3.2 (Blender Python API e GLTF exporter), Python 3.12 (NumPy, SciPy, Pillow), Node 24/Colyseus 0.18, FFmpeg 7.1.5. Godot, Blender CLI e os módulos Python foram realmente utilizados para gerar/importar a biblioteca. Sem GPU dedicada detectada neste ambiente. A revisão gráfica da nuvem usa Mesa por CPU; não representa o hardware do jogador.

### Como reproduzir
No diretório raiz do repositório (Linux/macOS com as ferramentas no PATH):

```sh
python3 tools/art_pipeline/pipeline.py preflight
# Só se os módulos Python não estiverem instalados:
python3 -m venv tools/art_pipeline/.venv
# Ative a venv e instale tools/art_pipeline/requirements.txt nela.
python3 -m pip install -r tools/art_pipeline/requirements.txt
python3 tools/art_pipeline/pipeline.py generate all
python3 tools/art_pipeline/pipeline.py validate
npm --prefix server ci
python3 tools/art_pipeline/pipeline.py check-game
npm --prefix server test
```

Para capturas, use um desktop gráfico (ou display X11 virtual) e o driver desejado; Mobile é o renderer do projeto:

```sh
python3 tools/art_pipeline/pipeline.py review --arena island --view ground --output art-review/ground.png
python3 tools/art_pipeline/pipeline.py review --arena island --view wide --output art-review/wide.png
python3 tools/art_pipeline/pipeline.py review --arena island --view edge --output art-review/edge.png
python3 tools/art_pipeline/pipeline.py review --arena island --view detail --output art-review/detail.png
python3 tools/art_pipeline/pipeline.py review --arena island --view reference --output art-review/reference.png
python3 tools/art_pipeline/pipeline.py review --arena island --view character --output art-review/character.png
godot --path client res://tests/vfx_review.tscn -- --dir=art-review
# Alternativa para máquinas sem Vulkan, explicitamente registrada:
python3 tools/art_pipeline/pipeline.py review --renderer gl_compatibility --view ground
```

Para desenvolver no Windows, aponte os comandos para `python` e `blender`/`godot` no PATH; não é necessário o setup Windows de TripoSR. Se usar máquina sem áudio, o teste usa Dummy; não modifica opções do jogo. Não inclua caches `.godot`, `node_modules`, `art-review`, binários de ferramentas ou drivers de teste no Git.

## Fluxo real
1. Consultar Art Bible e escolher família de material, escala e envelope de colisão já existente. Adicionar um construtor original a `models.py`; formas e detalhes são gerados como malhas Blender através da API, pivô na base, normais recalculadas, UVs projetadas por face em metros. O `.blend` da biblioteca permite edição; o script é a fonte canônica determinística. O familiar jogável possui uma malha com skin e armadura editável em `source/familiar.blend`, produzida por `familiar.py` (também chamada por `generate models`). A animação é controlada pelos estados visuais em `Wizard`, e o cajado segue o osso `HandR`.
2. `textures.py` cria albedo, normal (+Y) e roughness periódicos (seeds fixos); para pedra/piso/céu, processa as pinturas originais versionadas em `source/painted` (sem depender de API no momento da regeneração). Ajusta base/normal antes de elevar resolução. `audio.py` gera WAV PCM 44,1 kHz, mono, sementes fixas e envelopes de ganho. O lajeado da Ilha (`flagstone`, 1024²) continua a partir de `source/painted/flagstone.png`. O relevo não é um bake do Cycles: o bake não é estável bit a bit entre máquinas. `textures.py` deriva, com sementes fixas, altura por pedra, junta funda com areia, lasca na quina, cavidade a partir da altura e roughness mais fosco na junta. O shader `citadel_floor.gdshader` quebra o tiling com um offset por célula e um detalhe de alta frequência numa única amostra (uma segunda busca de textura pesava no raster por CPU e não cabe no alvo), põe um polimento no caminho entre os spawns e a torre, e limita musgo às frestas da rima e à sombra das estruturas grandes. Anéis, selos e `resonance_*` permanecem no shader.
3. Exportar GLBs com os nomes de superfície padronizados; verificar contagem de triângulos, UV e ausência de referências externas com `pipeline.py validate`. Godot integra via `CitadelArt.make_model()`, que preserva o material por nome e compartilha as texturas. A rotina antiga `Arena.fit_prop()` continua disponível para TripoSR; não usá-la para os modelos PBR do kit, pois ela sobrescreve materiais.
4. Imports do Godot são gerados com `--editor --import --quit`; manter `.import` e `.uid` versionados, mas nunca `.godot`. Modelos visuais de estrutura entram sob `_visual`, usando `fit_to_footprint()`; respeitar física, os estados `break_apart` e `restore` e a autoridade do servidor. O catálogo de estruturas cobre as seis arenas; o piso, panorama e perfil de atmosfera da Cidadela permanecem exclusivos de `island`. O familiar jogável e cajados são compartilhados. A Cidadela conserva as estátuas dos magos veteranos.
5. `pipeline.py validate --write-manifest` atualiza `docs/asset_manifest.json` com SHA-256, origem, dimensões, triângulos e hash das pinturas-fonte. Exigir manifesto atualizado; ele só cobre assets novos originais. `docs/ASSET_LICENSES.md` cobre dependências pré-existentes e restrições.
6. Fazer captura da cena real, corrigir o que não atingir leitura e contraste, repetir. Testar mapas/efeitos, rodar server smoke e testar conexão com `net_probe.gd`. Com `npm --prefix server start` em outro terminal, use `godot --headless --path client res://tests/gameplay_probe.tscn` para exercitar Game + Net + bots reais. Não use captura do Blender ou imagem de conceito como se fosse screenshot do jogo.

O adorno da Ilha (`hanging_vine`, `orbit_chip`, `rim_post`, `fallen_block`, `rim_crystal`, `sky_chain`, `mist_fall`) é gerado no mesmo `models.py` e instanciado sem colisão. Postes, cristais e lajes caídas ficam na borda externa; cipós e o fio de névoa ficam abaixo do plano de caminhada; fragmentos e correntes ficam fora do raio jogável, e uma corrente só é criada se o segmento não entra em `radius + 12 m`. Panos das arcadas reutilizam `citadel_banner.gdshader`. Pólen, pétalas, panos, musgo e o balanço dos fragmentos novos leem `reduced_motion`.

## Ilustrações de feitiços

Quatro folhas-mestre pintadas de 1536×1024 (`tools/art_pipeline/source/spell_art/`) produzem as 24 obras independentes de 512×512, uma para cada ID de `client/data/spells.json`. A separação em WebP é determinística, sem retoque, por `spell_art.py`. Os PNGs-fonte e o manifesto separado conservam a origem e a região de recorte. `pipeline.py generate spells` reencoda a série; `validate` verifica os IDs, dimensões, unicidade, hashes e orçamento. O `SpellArt` compartilha as texturas no grimório e HUD, com fallback para os SVGs existentes. Veja [SPELL_ART.md](SPELL_ART.md).

## Identidade do HUD e acabamento do cenário

A folha-fonte `tools/art_pipeline/source/hud_art/ornaments.png` (RGBA) guarda os quatro ornamentos pintados originais (vida, mana, selo, estrela celeste). `pipeline.py generate hud` recorta/otimiza PNGs com transparência; `validate` verifica a identidade e os hashes dos recursos e das duas fontes OFL. Os shaders de preenchimento e recarga usam estado real, sem modificar eventos. `WorldFinish` fica na camada de canvas 0, abaixo do HUD (5) e menu (10). O acabamento texturizado é permanente; a suavização SMAA nativa é separada e pode ser desativada no menu. Veja [ARCANE_HUD.md](ARCANE_HUD.md).

## Grimório físico do menu

`pipeline.py generate menu` prepara as duas pinturas originais em `source/menu_art/` (livro e placa de ouro), com WebP e transparência. `Menu` posiciona Controls interativos nas regiões seguras do livro e a câmera do menu mostra a arena real. Revisão em 1280×720 e 1600×900, modos normal/econômico/configurações, foco, seleção e conexão. Consulte [GRIMOIRE_FRONTEND.md](GRIMOIRE_FRONTEND.md).

## Ferramentas avaliadas — o que adotar agora
| Projeto | Avaliação e decisão |
|---|---|
| TheMarco/godot-game-skills e setcodes/gamedev-skills (MIT) | Referências para princípios e verificação; Skills próprias alinhadas à arquitetura, sem duplicar material externo. |
| Coding-Solo/godot-mcp (MIT) | Abre editor, roda e depura. A CLI já executa tudo de forma estável neste chat; não instalar servidor MCP redundante. Considerar se edição interativa se tornar necessária. |
| Blender MCP (GPL-3.0) | Integração interativa útil depois, mas Blender Python CLI verificado exporta GLB sem add-on nem serviço de fundo. Não adotado nesta versão. |
| Material Maker (MIT), Godot demo projects (MIT) | Boa opção para materiais interativos; NumPy produz mapas repetíveis, e Godot já oferece shaders. Não é dependência da primeira entrega. |
| ComfyUI (GPL-3.0), Hunyuan3D-2.1 (licença do modelo exige avaliação separada; metadado do repo NOASSERTION), TRELLIS (código MIT), TripoSR (MIT) | Não baixar pesos ou instalar stacks CUDA nessa máquina CPU; validar licença de pesos e requisitos separadamente caso projeto precise. TripoSR tem setup CPU Windows no repo, mantido. A malha procedural é mais controlável para este kit. |
| Scenario skills (MIT) | Referência de processos, não chamar Scenario MCP nem serviço pago. |
| Kenney, Quaternius, Poly Pizza, OpenGameArt, ambientCG, Poly Haven, itch.io, Freesound | Fontes para futuro: verificar licença **individual** e distribuição comercial; nesta entrega não foi baixado nenhum asset dessas bibliotecas. |

## Automação e evolução
As 18 Skills do projeto em `.agents/skills` usam os scripts e documentos desta pipeline. Para uma nova arena, criar um perfil de ambiente específico e catálogo distinto com o mesmo conjunto de materiais-base. Não alterar dados compartilhados por cliente/servidor para melhorar apenas a aparência. A armadura de 17 ossos do familiar já é produzida e importada por essa pipeline. Geometry Nodes e modelos generativos permanecem extensões futuras, não dependências da entrega atual.
