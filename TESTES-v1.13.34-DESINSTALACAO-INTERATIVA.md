# Testes pendentes — v1.13.34

1. Atualizar Cliente/Serviço para 1.13.30.0 e Master para 1.13.34.0.
2. Escolher um programa HKLM que tenha UninstallString, mas não QuietUninstallString, MSI ou Inno Setup reconhecido.
3. Solicitar desinstalação no Master.
4. Confirmar que o auxiliar aparece na sessão do usuário e que o UAC é exibido quando necessário.
5. Confirmar/cancelar o UAC e verificar as mensagens no cliente.
6. Concluir a remoção e atualizar o inventário.
7. Repetir em PC sem sessão ativa: a operação deve falhar com mensagem clara, sem iniciar processo como SYSTEM.

Não compilado nem executado neste ambiente; validação funcional depende dos PCs de laboratório.
