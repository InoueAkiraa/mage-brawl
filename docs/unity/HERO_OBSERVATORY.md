# Cidadela — terceira passagem: observatório e cantaria astral

A terceira passagem toma a [prancha de construção](../reference/citadel-construction-sheet.png) e a [prancha do chão](../reference/citadel-ground-production-sheet.png) como especificações de produção. A [matriz de fidelidade](FIDELITY_TARGETS.md) registra os critérios de aceite para os seis ambientes. Esta etapa é um avanço na direção da pintura, **não uma aprovação de fidelidade final**.

## Produção

- Novo observatório autoral `hero_observatory.fbx` — 29.332 triângulos; fachada monumental, porta alta, rosácea/compasso de bronze, cantaria angular, pilastras, cornijas, ameias, lanternas e encaixes cristalinos. Quatro grupos de destruição: `RuinBase`, `DamageLower`, `DamageMiddle`, `DamageTop`.
- Coroa independente `hero_orrery.fbx` — 2.476 triângulos; três anéis e cristal central emissivo; animação de intensidade e partículas ambientais limitadas. Desaparece quando o estágio superior colapsa.
- Dois materiais PBR de pedra: `hero_paving` e `hero_ashlar`, com albedo, normal e máscara de metallic/smoothness, 1024². Mistura procedimental autoral e superfícies escaneadas CC0 de Poly Haven. Origem e hashes no inventário.
- Quatro grandes compassos rituais no próprio relevo do pavimento, recortados por setor e integrados à mesma geometria de dano. Não permanecem flutuando após a destruição. Juntas mais orgânicas e vegetação nas fissuras.
- Iluminação crepuscular quente e contrastada, duas luzes de fachada, reaproveitamento do colar de terraço existente e redução de adereços duplicados.
- Scripts-fonte em `tools/unity_pipeline/hero_observatory.py` e `hero_materials.py`, executados por `pipeline.py prepare`. FBX reimportados e medidos pelo Blender; UVs, normais e degenerações verificados.

## Evidência real

As imagens abaixo são **capturas do executável Linux Unity**, não ilustrações da IA, com exceção da última, identificada como prévia Blender.

![Observatório na arena](media/citadel-hero-reference.webp)

[Vista geral](media/citadel-hero-overview.webp) · [Combate](media/citadel-hero-combat.webp) · [Destruição](media/citadel-hero-destruction.webp)

O modo `--review=elements` executou e confirmou os oito elementos pelo mesmo caminho de conjuração/impacto do treino. A sequência é evidência de funcionamento e revisão, não uma demonstração final de qualidade de VFX.

![Registro das oito conjurações](media/citadel-hero-elements.webp)

![Prévia Blender do modelo isolado](media/citadel-hero-blender.webp)

## Validação

- Inventário: 278 entradas verificadas (114 modelos, 98 texturas). 58 modelos de biblioteca adaptados.
- Unity 6000.3.30f1: Builder, inspeção, 3/3 EditMode e 5/5 PlayMode; 241 asserções de núcleo; build nativo Linux de 210.572.516 bytes.
- Arena Cidadela: 53 estruturas com estágios, 120 setores (28 protegidos), quatro degraus navegáveis, 228 colocações de biblioteca, 689 renderers e 570.759 triângulos contabilizados na inspeção do prefab completo.
- Confirmados os oito elementos; testes de integração confirmaram compasso/terreno e coroa removidos nos estágios correspondentes.
- [Relatório de capturas e medição de frame time](media/citadel-hero-report.json). 1280×720, OpenGL Core / llvmpipe na nuvem. Desempenho medido por CPU, **sem conclusão sobre FPS em GPU real**. Dispositivo de áudio ausente no ambiente; áudio ainda requer audição local.

## Diferenças ainda visíveis

O observatório passou a ter uma silhueta e uma fachada mais próximas do conceito, e o piso possui decoração integrada e textura mineral. As capturas ainda mostram diferenças importantes: escala/densidade de estátuas e arquitetura secundária, variedade e volume da vegetação, escarpas profundas e construção do horizonte; os impactos elementais ainda são pequenos ou pouco legíveis na vista ampla. Fogo, raio e gelo precisam de novas passagens de impacto, iluminação e timing. Não confundir a confirmação da conjuração com o aceite artístico. Os outros cinco mapas ainda precisam de sua passagem visual e captura em jogo, seguindo a matriz, começando pela seleção efetiva de mapa no treino. Continuar a evolução das formas e da física com base nas capturas, além da validação em GPU.
