# Testes — v1.13.36

1. Compilar Master e Cliente no Visual Studio.
2. Atualizar Cliente/Serviço em um PC de teste e reiniciar `LabComandosAdmin`.
3. Selecionar um programa HKLM sem `QuietUninstallString` cujo `UninstallString` tenha caminho sem aspas e com espaços.
4. Confirmar que o serviço não retorna mais “Executável do desinstalador não encontrado”.
5. Confirmar que o auxiliar aparece na sessão interativa e que o UAC/desinstalador é apresentado.
6. Confirmar que comandos com caminho entre aspas continuam funcionando.
7. Confirmar que caminhos inseguros, remotos ou interpretadores genéricos continuam recusados.
