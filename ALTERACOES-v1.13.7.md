# LabComandos v1.13.7 — comando em lote para todos os PCs cadastrados

- Adicionado o botão **Desinstalar em TODOS os PCs...** na área de ações do Master.
- O botão abre o inventário de todos os computadores cadastrados, não apenas os selecionados. PCs offline/falhas de rede aparecem nos resultados sem impedir os demais.
- Para enviar a solicitação, filtre pelo nome do programa, selecione a entrada correta na lista e confirme uma única vez.
- O protocolo autenticado HMAC e os comandos `installedprograms`/`uninstallprogram` existentes são preservados.
- A mensagem final explica que bloqueios de diretiva de grupo não são contornados. Para um executável bloqueado, o administrador deve corrigir a política por um mecanismo autorizado.

## Teste
1. Compile `LabComandos.sln` em Release | x86.
2. Atualize Master e Cliente conforme a versão do protocolo.
3. Teste primeiro com um programa não essencial num PC de teste.
4. Use **Desinstalar em TODOS os PCs...**, filtre pelo nome, confira fabricante/versão e confirme.
5. Verifique os resultados por PC e consulte novamente o inventário para confirmar a remoção.

Este pacote foi validado estruturalmente; não foi possível compilar nem executar o projeto em Windows neste ambiente.
