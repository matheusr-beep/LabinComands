# Testes — desinstalação remota v1.13.5

1. Abra a solução no Visual Studio e compile `Release | x86`.
2. Atualize o Master e somente um Cliente de teste.
3. Selecione o Cliente e abra Ações remotas > Desinstalar programas.
4. Confirme se aplicativos 32 bits e 64 bits aparecem; compare com Programas e Recursos.
5. Filtre um aplicativo de teste não essencial e confira o número de PCs onde existe.
6. Execute a desinstalação em apenas um Cliente primeiro e confirme o resultado localmente.
7. Teste um programa com `QuietUninstallString` e outro sem ele; confirme que UAC/assistente não é contornado.
8. Teste Cliente offline, chave incorreta e programa removido do Registro entre inventário e execução.
9. Só então teste um lote pequeno; não remova componentes do Windows, antivírus ou software essencial do laboratório sem autorização.

A integridade do ZIP não substitui compilação e execução de teste em Windows.
