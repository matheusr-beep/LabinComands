# Roteiro de teste — LabComandos Master v1.12.0

1. Abra `LabComandos.sln` no Visual Studio e selecione **Release | x86**.
2. Compile **somente o projeto Master** e inicie `Master\bin\Release\LabComandosMaster.exe`.
3. Confirme o novo tema nos botões, campos, menu lateral, rodapé, cabeçalho e título; verifique hover, clique, foco pelo teclado e desabilitação.
4. Teste nas resoluções 1366×768 e 1920×1080; experimente escala 100% e 125%. Confirme que não há controles ou legendas cortados.
5. Na lista, clique em Nome, Status, IP, Grupo e Usuário e confira a ordenação; selecione alguns PCs e confirme que a seleção permanece.
6. Confira Cartões e Mapa. No mapa, teste seleção, zoom, modo de edição, movimentação, grade magnética, Desfazer e opções de rótulo.
7. Teste a barra inferior com URL e programa. Teste CMD, envio de um arquivo pequeno e opções do Chrome em um **PC de teste**, se necessário.
8. Confira as janelas de Ferramentas, Logs, Configurações, Opções Chrome e Atualização de Clientes, verificando cores e legibilidade.
9. Reinicie o Master para confirmar que lista, mapas, filtros e preferências anteriores continuam disponíveis.
10. **Não é necessário atualizar o Cliente para esta versão puramente visual.**

Se aparecer algum erro de compilação, informe o código, o arquivo e a linha indicados pelo Visual Studio.
