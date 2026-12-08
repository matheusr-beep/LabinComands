# LabComandos v1.13.8 — desinstalação silenciosa do iTALC

- Ao desinstalar uma entrada cujo nome contém `iTALC`, se o registro não fornecer `QuietUninstallString`, o Cliente acrescenta o parâmetro `/S` ao comando normal, conforme o pacote do iTALC 2.0.2 publicado no Chocolatey.
- A operação continua sendo disparada em lote pelo Master e mantém uma única confirmação antes de enviar a solicitação.
- O Cliente aguarda o processo silencioso por até 120 segundos e registra o resultado. Um retorno sem erro não substitui a conferência posterior do inventário.
- Não tenta preencher, reutilizar ou contornar credenciais/UAC. Se a janela de senha for do Windows (UAC) ou se o desinstalador não aceitar `/S`, a causa precisa ser tratada pela configuração administrativa autorizada.

## Teste obrigatório
1. Atualize Master e Cliente para a mesma versão.
2. Teste primeiro em um único PC de laboratório.
3. Confirme que a remoção ocorre sem assistente ou clique no Cliente.
4. Consulte novamente o inventário antes de aplicar aos demais PCs.
5. Se aparecer solicitação de senha, registre o título/texto da janela ou envie uma captura para identificar se é UAC, política de grupo ou prompt do desinstalador.

O pacote foi validado estruturalmente; não foi possível compilar nem executar no Windows neste ambiente.
