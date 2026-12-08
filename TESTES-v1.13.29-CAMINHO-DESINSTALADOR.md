# Testes v1.13.29 — caminho do desinstalador

1. Compilar Master e Cliente em Release no Visual Studio com .NET Framework 4.8.
2. Instalar/atualizar em um PC de teste e confirmar serviço LabComandosAdmin em execução.
3. Testar MSI registrado em HKLM (deve usar msiexec /x /qn).
4. Testar desinstalador silencioso em Program Files.
5. Testar fabricante que instala em ProgramData ou diretório fora de Program Files com ACL protegida.
6. Confirmar recusa para executável em pasta gravável por Users ou Authenticated Users.
7. Confirmar recusa para caminho UNC, junction/symlink e cmd.exe/PowerShell.exe.
8. Conferir log e inventário após a desinstalação.
9. Repetir em Windows 7 SP1 e Windows 10.

Não distribuir em todos os computadores antes de concluir os testes.
