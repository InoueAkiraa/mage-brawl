# Tela inicial — o grimório físico

A referência do usuário orientou a composição, não uma imagem de tela congelada. O menu é uma peça original com livro aberto em perspectiva frontal, duas folhas de couro/pergaminho escuro, bordas de bronze dourado, esfera armilar com cristal violeta, fita bordada, livros e ampulheta. O original MenuKit continua fornecendo a logo, áudio e aura animada.

- O livro e a placa dourada do botão são pinturas originais isoladas em transparência, sem letras nem botões rasterizados. As fontes, logo, 24 miniaturas, pintura de inspeção, campos, seleção, status, modal e navegação são Controls reais da Godot.
- A composição usa a área lógica 1600×900, centralizada por `CenterContainer`, com zonas seguras próprias para as duas folhas. A tela mantém os 24 feitiços ao mesmo tempo, sem rolagem.
- A câmera do menu enquadra o cenário real a partir de uma vista cinematográfica mais baixa, com o terreno no terço superior. Não é uma pintura de fundo nem muda a câmera do combate. A órbita é lenta e respeita o modo de movimento reduzido.
- A esfera e ampulheta recebem iluminação violeta localizada em `grimoire_glimmer.gdshader` e motes discretos. A placa de ouro tem estados normal, foco, hover, pressionado e indisponível. Modo econômico desliga o shader de brilho/motes e efeitos do título; nenhum efeito intercepta input.
- Campos e escolhas são insetos do pergaminho com filetes dourados e realce elemental, utilizando as fontes Marcellus/Alegreya e pinturas já aprovadas.

## Fonte
`tools/art_pipeline/source/menu_art/` contém os dois PNGs originais e `menu_art.py` gera as versões WebP com alfa. `docs/menu_art_manifest.json` valida dimensões, origem e hashes. O layout não inclui arte ou UI de outros jogos.

```sh
python3 tools/art_pipeline/pipeline.py generate menu
python3 tools/art_pipeline/pipeline.py validate
python3 tools/art_pipeline/pipeline.py check-game
godot --path client --rendering-method mobile --audio-driver Dummy --resolution 1600x900 res://tests/menu_review.tscn -- --state=normal --spell=gravity --output=art-review/grimoire-book/final-1600.png
```
