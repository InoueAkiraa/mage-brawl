# Prospecção de equipamentos 3D com acabamento realista

**Status: pesquisa, não importação.** Direção pretendida para Curto-circuito da Realidade: contraste entre o mundo estilizado e um equipamento fictício de aparência contemporânea, com materiais PBR, metal usinado, polímero, vidro, desgaste localizado e detalhes legíveis em primeira pessoa. A implementação de jogo permanece a conjuração fantástica, com o catálogo e a reserva de carga atuais. Não se trata de reproduzir um armamento operacional ou copiar modelos, animações e interfaces proprietárias.

## Candidatos prontos avaliados

A licença e a disponibilidade foram consultadas na página original e, quando possível, nos metadados oficiais do fornecedor. As contagens abaixo são as publicadas pelo autor/fornecedor, não uma inspeção da malha importada.

| Asset e origem | Licença declarada | Avaliação e situação |
|---|---|---|
| [BAK-1NG Class Power Core — lorneadavis](https://sketchfab.com/3d-models/bak-1ng-class-power-core-e55ce2838c6b4ae49149586af72124fb) | CC BY 4.0 | 8.340 triângulos; acabamento industrial, componente de energia fictícia. Candidato para roupa/equipamento de uma variante, não substituto direto do projetor. |
| [Energy Shield — klnguyen](https://sketchfab.com/3d-models/energy-shield-aa8896ebab4a4896aa930f9e3b332c15) | CC BY 4.0 | 1.112 triângulos; campo de luz de fantasia com carcaça futurista. Outra assinatura de equipamento fictício. |
| [Sci Fi Power Cell — roger.soucy](https://sketchfab.com/3d-models/sci-fi-power-cell-814eedf8b7b345948d733f4f923cbecf) | CC BY 4.0 | 1.212 triângulos; possível detalhe de cenário/energia. Não é um aparelho portátil completo. |
| [Sci-Fi Hand Scanner — bobjh](https://opengameart.org/content/sci-fi-hand-scanner) | CC BY 4.0, dependências com créditos próprios | Download real do arquivo de origem; 211 quads declarados, quatro mapas 1024. Aparência retrô e simplificada, não atende à qualidade pretendida para o protagonista. Não importado. |

Os três candidatos Sketchfab estavam marcados como disponíveis para download nos metadados oficiais, mas o endpoint de download retornou HTTP 401 sem sessão autorizada. Não foi obtido o binário; escala, rig, UVs, canais PBR, materiais e custo real de renderização não foram validados. Não contornar a autenticação. A licença CC BY 4.0 exige atribuição, link para a licença e indicação das alterações conforme as condições aplicáveis; a origem e a autoria dos arquivos efetivamente usados precisam ser conferidas antes de redistribuir.

## Gate de seleção

- Preferir um modelo pronto somente quando melhorar a direção artística e passar na revisão de origem, licenciamento e identidade própria.
- Inspecionar a malha recebida, UVs/normais, escala/pivô, materiais PBR URP, rig e deformação, orçamento de vértices/texturas, colisões decorativas e consistência de iluminação antes de integrar.
- Comparar em câmera normal, primeira pessoa e três níveis gráficos. O ponto luminoso da fantasia deve continuar alinhado ao aparato visível; a lógica e os estados do feitiço permanecem independentes da apresentação.
- Não adicionar asset genérico ou de qualidade inferior somente para preencher o catálogo. Não usar pacotes mistos de origem incerta nem substituir ativos licenciados por cópias proprietárias.

Resultado: não foi identificado um candidato pronto que simultaneamente supere o acabamento atual, se encaixe na silhueta pretendida e esteja disponível com origem e permissão verificáveis. Nenhum dos modelos acima faz parte do executável. O [catálogo das anomalias existentes](CHAOS_EXPANSION.md) permanece funcional.

## Segunda triagem: linguagem visual de FPS tático

Após o esclarecimento sobre o estilo, scanners e recipientes de energia deixaram de ser candidatos para a forma principal. Uma segunda pesquisa em bibliotecas gratuitas e fontes dos próprios artistas procurou equipamentos imaginários com acabamento industrial de primeira pessoa. O [Sci-fi Tool de Artkalsin](https://sketchfab.com/3d-models/sci-fi-tool-4768cdc427e249a2aea0124a54608f1f) (CC BY 4.0, 6.240 faces e 3.290 vértices segundo a API, sem clipes publicados) foi o candidato mais próximo dessa direção, mas apresenta acabamento simplificado, origem do conceito ainda não comprovada e download autenticado. Um emissor fantástico de cenário, [Sci Fi magnetic laser emitter de deeug](https://blendswap.com/blend/25179) (CC0), não é portátil. Ambos foram descartados para substituição imediata. Não foram obtidos novos binários ou alterados os equipamentos da anomalia.
