# LabComandos 1.13.50 — restauração do encaminhamento de entrada UAC

- Master: 1.13.50.0
- Cliente: 1.13.41.0 (mantido conforme solicitado)

## Alterações
- Restaurado o roteamento que existia no protótipo 1.13.45: `IsUacConsentActive()` identifica `consent.exe` na sessão do cliente e encaminha o evento para `secureinput`.
- Removida a exigência adicional de `DESKTOP_WRITEOBJECTS` e a verificação de `GetThreadDesktop` introduzidas na 1.13.49. Essas verificações estavam antes da injeção e podiam recusar o auxiliar mesmo com a tela Winlogon ativa.
- Mantida a verificação de identidade SYSTEM e a confirmação de que o desktop de entrada é `Winlogon` antes de enviar eventos.
- Mantida a propriedade `TextEncrypted` e a descriptografia no cliente.
- Quando `consent.exe` não está presente na sessão, o fluxo volta ao mecanismo normal de entrada do cliente.

## Limitação de validação
ZIP e alterações estáticas verificados. Não foi possível compilar nem executar em Windows nesta sessão; portanto, a funcionalidade precisa ser confirmada no computador de teste.
