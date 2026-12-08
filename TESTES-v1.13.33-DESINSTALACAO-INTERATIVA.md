# Testes — v1.13.33

1. Confirmar que programas com `QuietUninstallString` continuam usando desinstalação silenciosa.
2. Confirmar que MSI continua usando `/x {ProductCode} /qn /norestart`.
3. Confirmar que Inno Setup reconhecido continua usando os parâmetros silenciosos existentes.
4. Para programa sem método silencioso conhecido, confirmar que a janela do desinstalador normal aparece na sessão do usuário conectado ao PC cliente.
5. Concluir a remoção manualmente na tela do cliente e atualizar o inventário no Master.
6. Sem sessão de console ativa, confirmar que o serviço retorna erro claro sem iniciar processo oculto.
7. Confirmar que caminhos graváveis por usuários comuns e entradas fora de HKLM continuam bloqueados.

Compilação e execução funcional precisam ser verificadas em Windows 10 e, se aplicável, Windows 7; não foram executadas neste ambiente.
