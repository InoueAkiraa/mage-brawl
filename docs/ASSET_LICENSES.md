# Origem e licenças de assets

## Assets desta contribuição
Todos os 37 arquivos GLB, PNG e WAV de `client/assets/art/citadel/` são geometria, texturas e áudio procedurais originais feitos pelos scripts locais `tools/art_pipeline/`; não incluem arquivos, imagens, pesos de modelos nem samples de terceiros. O `.blend` e os geradores são as fontes editáveis. A imagem de referência em `docs/reference/citadel-concept.png` é o conceito original criado e aprovado para esta direção artística; não é importada no runtime nem uma cópia de assets de jogo de terceiros. A licença indicada no manifesto (`LicenseRef-Original-Project`) é um identificador local para contribuição original, **sem introduzir restrições de terceiros**; o responsável pelo projeto decide a licença pública do código e assets. Não impor uma licença nova ao repositório, que não contém LICENSE raiz. O manifesto registra hash e origem de cada asset.

## Existentes (auditados no commit base)
| Recurso | Origem/licença | Ação |
|---|---|---|
| Elemental Magic FX Free (Binbun3D) | https://binbun3d.itch.io/elemental-magic-fx — CC0, licença em `client/assets/BinbunVFX_Vol2/ElementalMagicFX/license.txt` | Mantido. Crédito voluntário Binbun3D. |
| Ícones de magias | https://game-icons.net — CC BY 3.0 conforme README original; Lorc, Delapouite e outros | Mantidos; preservar crédito. Antes de lançamento comercial identificar o autor/URL individual dos oito SVGs e registrar eventuais modificações. |
| Obssidian Free Combat VFX | https://obssidian-art.itch.io/ — licença de uso comercial no produto integrado, proíbe republicação do código-fonte inclusive modificado | Removido do working tree da contribuição e incluído em `.gitignore`; `PackFx` consulta existência e usa VFX procedural original quando ausente. Usuários licenciados podem instalar a própria cópia local. |
| Colyseus Godot SDK GDExtension 0.18.10 e dependências do servidor | https://github.com/colyseus — distribuição do SDK, dependências via `package-lock.json` | Preservados. Confirmar licença/avisos da distribuição exata do SDK e dependências antes de exportar jogo comercial. |

**Bloqueio de publicação:** o commit base público contém o pacote Obssidian original. Remover os arquivos do novo commit não remove o conteúdo do histórico anterior. NÃO criar/push de fork público nem redistribuir o checkout/histórico enquanto o dono não confirmar autorização de distribuição ou disponibilizar uma base limpa. Não reescrever o histórico do dono. Entregar screenshots e patch/branch local, sem publicar material restrito; discutir com responsável antes de PR.
