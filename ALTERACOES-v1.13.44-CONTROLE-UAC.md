# LabComandos v1.13.45 — entrada remota no UAC (Windows 10 experimental)

- Reutiliza os eventos já enviados pelo controle remoto normal: mouse, clique/arraste, roda, teclas, atalhos e texto Unicode.
- Quando `consent.exe` está ativo na sessão interativa, o cliente encaminha os eventos autenticados ao Serviço Administrativo local.
- O serviço só aceita `secureinput` via loopback autenticado com a chave de cliente, exige `consent.exe` na sessão de console e cria um auxiliar SYSTEM efêmero em `WinSta0\Winlogon`.
- O auxiliar valida que o desktop de entrada é exatamente `Winlogon` antes de enviar qualquer evento. Não há execução de comandos, aprovação automática nem armazenamento de texto digitado.
- O texto digitado é criptografado com AES-256-CBC antes de atravessar a rede; o HMAC do protocolo autentica o pacote.
- Ao fechar o UAC, a rota volta automaticamente ao controle normal.

## Limitações

Esta é uma implementação experimental de processo auxiliar por evento. Pode haver latência perceptível, principalmente ao mover o mouse. O controle depende de Windows 10 build 10240–19045, sessão de console ativa e `consent.exe`. Não foi possível compilar nem executar testes em Windows nesta máquina. Teste primeiro em um único PC de laboratório e use apenas para aprovações administrativas autorizadas.
