# Menu — estado da integração do MenuKit

## O que foi feito
O menu existente foi refatorado **na própria classe Menu**, mantendo suas propriedades públicas, sinais de conexão, formulário de host, FFA/2v2, oito elementos e três escolhas por elemento, seleção persistida, informação de feitiço e recuperação de erros. O tema base usa painéis escuros, bordas bronze, tipografia serifada nos títulos, ornamento vetorial geométrico, imagem 3D ao vivo, shader de atmosfera e animação de entrada. O teste `art_extended_regression.tscn` verifica o contrato funcional.

## O que ainda depende do arquivo
`BrawlArcano_MenuKit.zip` não foi disponibilizado no workspace (incluindo attachments/shared/library-files) e não apareceu em busca pelo nome no Drive conectado. Por isso **não foi possível extrair o ZIP, ler docs/PROMPT_PARA_IA.md nem integrar a logo, shaders, animações e efeitos específicos dele**. O ornamento/identidade de texto atual é um fallback, não a logo do pacote.

Após receber o ZIP, listar os arquivos, verificar paths, extrair numa pasta de trabalho separada, ler integralmente `docs/PROMPT_PARA_IA.md` e aplicar as instruções verificando origens/licenças do conteúdo. Reutilizar os sinais e o estado público de Menu e preservar `main.gd`, Data e Net; revisar o menu real a 1280×720 e 1600×900 e rerodar o teste de UI e uma conexão real. Não publicar fork/PR enquanto a autorização histórica do pacote restrito anterior não estiver resolvida.
