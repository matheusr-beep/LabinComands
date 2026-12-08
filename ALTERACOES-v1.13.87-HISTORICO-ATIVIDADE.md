# LabComandos 1.13.87 — Histórico de atividade

## Master
- Nova área **Histórico de atividade** dentro da seção anteriormente chamada Logs, com abas separadas para atividade dos computadores e comandos executados.
- Filtros por computador e data, listagem de capturas JPEG existentes e pré-visualização da imagem selecionada.
- Cada cartão mostra horário do arquivo e usuário extraído do nome da captura.
- A consulta é local ao Master e lê `%APPDATA%\\LabComandos\\CapturasAtividade\\<PC>\\AAAA-MM-DD`.
- A tela explica quando não existem registros: isso não comprova, por si só, que o computador ficou sem uso; também pode estar desligado, desconectado ou sem Client atualizado.
- Mantida a aba de histórico de comandos já existente.

## Client e coleta
- Nenhuma alteração no Client ou no protocolo nesta versão. A coleta continua sendo feita pelo mecanismo da 1.13.86 (Client 1.13.76), em intervalos de 30 segundos e condicionada à movimentação do mouse.
- A rotina existente de retenção de 7 dias permanece ativa.
- O monitoramento deve ser comunicado aos usuários do laboratório e as capturas devem ter acesso restrito à administração.

## Implantação
- Atualizar somente o Master para 1.13.87.
- Não é necessário atualizar os Clients que já estão na 1.13.76.
- A rotina de captura existente continua consultando apenas Clients identificados como 1.13.76.0; não inclui outros computadores no grupo de atualização.
