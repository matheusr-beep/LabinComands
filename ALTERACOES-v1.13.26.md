# v1.13.26 — Operações de atualização desacopladas da janela

- Fechar a janela de atualização não cancela o envio remoto já iniciado.
- A rotina continua sequencialmente no fluxo assíncrono e registra cada resultado no log principal do Master.
- Atualizações de controles são ignoradas quando a janela já foi descartada.
- O CancellationTokenSource é descartado ao final da operação, não ao fechar a janela.
- Master atualizado para 1.13.26.0; Cliente mantido em 1.13.23.0.

Limitação: esta revisão corrige especificamente a janela de atualização de Clientes. Não representa ainda a migração integral de todas as operações/janelas do Master para um gerenciador central; cada fluxo restante precisa ser migrado e testado individualmente.
