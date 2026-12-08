# LabComandos v1.13.39 — Fase 1: diagnóstico do desktop de entrada

- Acrescentados campos de diagnóstico `DesktopName`, `DesktopStatus` e `SecureDesktopDetected` à resposta de captura.
- O Cliente consulta `OpenInputDesktop` / `GetUserObjectInformation` para identificar `Default` ou `Winlogon`.
- A tela **Telas** sinaliza quando `Winlogon` é detectado.
- A consulta respeita as permissões do Windows; não troca desktop, não injeta entrada e não tenta contornar a ACL do Secure Desktop.
- A captura existente permanece inalterada e pode falhar ou mostrar a imagem anterior/diminuída durante UAC.

## Limitação desta fase
Esta versão NÃO implementa captura nem controle de mouse/teclado sobre o Secure Desktop. Ela prepara a detecção e a telemetria necessárias para a próxima fase, que exigirá um agente privilegiado por sessão e testes específicos em Windows 7 e Windows 10.
