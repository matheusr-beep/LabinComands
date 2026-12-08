# LabComandos v1.13.32 — Correção da auditoria de ACL

## Problema
A rotina de auditoria combinava máscaras compostas (`Modify`, `Write` e `FullControl`) e verificava interseção de bits. Essas máscaras também incluem direitos de leitura/execução, podendo fazer uma ACE legítima `RX` ser classificada incorretamente como gravação.

## Correção
A auditoria agora verifica somente direitos elementares de escrita, criação, exclusão, alteração de permissões e tomada de propriedade. Para diretórios, verifica criação de arquivos e exclusão de filhos; não trata a permissão isolada de criar subdiretórios em um ancestral (como a ACE padrão `Authenticated Users: (AD)` na raiz de C:) como capacidade de substituir o caminho protegido. Para arquivos, `AppendData` continua sendo tratado como escrita.

Mantidas as verificações de proprietário confiável, ACEs herdadas/ explícitas, `InheritOnly`, caminhos locais e pontos de nova análise. A política continua conservadora: qualquer concessão de escrita a principal não confiável bloqueia a execução privilegiada.

## Versões
- Master: 1.13.32.0
- Cliente/Serviço: 1.13.28.0

## Validação
ZIP verificado estruturalmente. Compilação e teste em Windows ainda precisam ser executados.
