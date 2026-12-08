# LabComandos v1.13.54 — Diagnóstico completo de entrada UAC

## Alterações
- Master: botão **Diagnóstico** na janela de controle remoto. Abre uma janela com o histórico integral das recusas e exceções desta sessão, com quebra de linha e rolagem.
- Master: grava eventos de entrada recusada/exceção em `%LOCALAPPDATA%\LabComandos\Logs\Master-Entrada-UAC.log`.
- Cliente: registra recusas do serviço e transições de retorno ao desktop normal em `%ProgramData%\LabComandos\Logs\Cliente-Entrada-Remota.log`.
- Serviço Administrativo (SYSTEM): registra início, bloqueio ocupado, código de saída do auxiliar e exceções em `%ProgramData%\LabComandos\Logs\Cliente-Servico-Entrada-UAC.log`.
- Versões Master e Cliente atualizadas para 1.13.54.0.

## Teste
1. Compile Master e Cliente em Release/x86.
2. Atualize manualmente os dois executáveis e reinicie `LabComandosAdmin`.
3. Abra o controle remoto, reproduza uma recusa e clique em **Diagnóstico**.
4. Se necessário, consulte os três arquivos de log nos caminhos acima. O log do serviço fica em ProgramData e é gravado pela conta SYSTEM.

A alteração é de observabilidade: não modifica a política de segurança do UAC nem tenta aprovar prompts automaticamente.
