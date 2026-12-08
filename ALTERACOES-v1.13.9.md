# LabComandos v1.13.9 — Desinstalação silenciosa genérica

- Remove a regra especial exclusiva do iTALC.
- Prioriza `QuietUninstallString` registrado pelo próprio fabricante.
- Adiciona detecção de Windows Installer (`msiexec`) e tentativa silenciosa para desinstaladores típicos do Inno Setup (`unins*.exe`).
- Quando não há método silencioso conhecido, não inicia o assistente interativo: retorna uma mensagem explicando que é necessário identificar o parâmetro suportado pelo fabricante.
- Mantém a execução em lote no Master e o resultado individual por computador.

Limitação: não existe parâmetro silencioso universal para qualquer EXE. Programas que usam bootstrapper próprio, NSIS, InstallShield ou mecanismos personalizados podem precisar de regras específicas. Código de saída 0 indica que o processo terminou sem erro reportado, mas recomenda-se atualizar o inventário para confirmar a remoção.
