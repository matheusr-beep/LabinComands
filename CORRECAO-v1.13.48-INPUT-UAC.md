# v1.13.48 — diagnóstico de acesso de entrada no desktop UAC

- A validação do auxiliar de entrada agora abre o desktop de entrada com `DESKTOP_READOBJECTS | DESKTOP_WRITEOBJECTS`.
- Confirma também que a thread do auxiliar está vinculada a `Winlogon` antes de enviar eventos.
- Novos códigos de diagnóstico: 42 (thread sem desktop) e 43 (thread não está em Winlogon).
- A rotina de captura de imagem e o roteamento Default/Winlogon não foram alterados.

Master 1.13.48.0; Cliente 1.13.43.0. Mudança experimental; requer compilação e teste no Windows 10.
