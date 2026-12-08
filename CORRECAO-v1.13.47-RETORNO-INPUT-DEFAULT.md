# v1.13.47 — Correção de roteamento de entrada após UAC (Windows 10)

- O roteamento de teclado/mouse agora consulta `OpenInputDesktop` / `GetUserObjectInformation` em cada comando.
- Somente `Winlogon` encaminha ao serviço `LabComandosAdmin` (`secureinput`).
- `Default` retorna imediatamente ao caminho normal do Cliente, mesmo se `consent.exe` ainda estiver terminando.
- Durante uma transição em que o desktop não pode ser identificado, a entrada é pausada com diagnóstico em vez de ser enviada ao desktop errado.
- Captura UAC e captura normal não foram alteradas.

Master 1.13.47.0; Cliente 1.13.42.0. Teste real/compilação no Windows ainda necessários.
