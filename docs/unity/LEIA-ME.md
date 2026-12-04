# Brawl Arcano — nova fundação Unity 6 LTS
**O Godot permanece preservado.** A migração está em uma branch própria e no diretório `unity/`.

## O que foi implementado
- Unity 6.3 LTS, URP, Input System, C#, ScriptableObjects, prefab/cena nativos via Editor Builder.
- Núcleo de combate que reutiliza o JSON canônico, 24 feitiços, 8 elementos, 3 grimórios e 3 rituais; treino offline FFA de quatro familiares, dano/efeitos elementais, destructibility, física e HUD artístico.
- Seis definições de mapa importadas; a Cidadela é a primeira experiência de jogo alvo. Arquitetura, rig e macros do jogo preservados.
- Reuso do servidor Colyseus e SDK C# reais, com schema gerado e teste ponta a ponta de transporte. O próximo trabalho é conectar a apresentação Unity à sala online.
- Asset pipeline automatizado: 43 GLBs convertidos para FBX com Blender, 1 selo procedural novo, 143 entradas validadas, PBR, arte e áudio próprios.
- Unity Editor, Hub, CLI e Pipeline/MCP oficiais instalados/configurados na nuvem, sem serviços pagos. Ativação da licença Unity é o único bloqueio para executar o Editor.

## Documentos
- [Diagnóstico técnico, matriz de port e etapas](MIGRATION.md)
- [Pesquisa de ferramentas IA, multiplayer/arte, licenças e pipeline](AI_PIPELINE.md)
- [Relatório de testes, capturas Blender e limitações](VALIDATION.md)
- [Inventário de assets e proveniência](asset_inventory.json)
- [Como executar o projeto Unity](../../unity/README.md)
- [Art Bible original](../ART_BIBLE.md)

## A partir de agora
O fluxo padrão dos agentes é diagnosticar → editar fonte → gerar assets/cenas/prefabs → compilar/testar → capturar Unity → corrigir. Evitar edições manuais em Baked sem uma fonte reproduzível; usar Blender e CLI/MCP local. Não baixar modelos generativos ou recursos com licenças inadequadas; não ligar serviços pagos; não mexer na main Godot até a aprovação da equivalência.
