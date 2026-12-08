# LabComandos v1.13.61.0 — captura e controle da tela de entrada

- Adicionadas ações administrativas `logoncapture` e `logoninput`, autenticadas com a chave administrativa derivada do segredo do Master.
- O serviço administrativo cria o auxiliar SYSTEM na sessão ativa e no desktop `Winlogon`.
- A captura/entrada de logon exige `LogonUI.exe` na sessão de console; a rota UAC existente continua exigindo `consent.exe`.
- O Master tenta primeiro a sessão interativa normal e, quando ela ainda não existe ou não responde, usa a rota administrativa de logon.
- Texto digitado continua protegido no transporte e é decifrado somente no Serviço Administrativo para a injeção tipada de teclado.
- A rota de logon não aceita CMD, execução de processos nem comandos arbitrários: somente eventos de mouse/teclado já suportados pelo controle remoto.

## Limites
- Implementação direcionada ao Windows 10 build 10240–19045, conforme a base UAC 1.13.60.0.
- Requer `LabComandosAdmin` instalado e iniciado, com as mesmas chaves e regras de firewall já provisionadas.
- A captura antes do login depende de `LogonUI.exe` estar ativo na sessão do console.
- Fonte alterada; compilação e teste em máquinas Windows ainda precisam ser executados.
