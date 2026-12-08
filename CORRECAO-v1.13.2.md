# Correção v1.13.2 — compilação do controle remoto

- Corrigida a ordem de declaração do estado compartilhado da janela de controle remoto (`inputGate`, `busy`, dimensões da tela, estado de tela cheia e botão do mouse pressionado).
- A correção trata os erros CS0165/CS0165 exibidos pelo Visual Studio em `Master/RemoteFeatures.cs` ao capturar variáveis locais nas ações e funções locais.
- Os avisos não relacionados em `MapEditor.cs` não foram alterados, pois não impedem a compilação.

## Validação

O ZIP foi reempacotado e a integridade do arquivo foi verificada. Este ambiente não dispõe do compilador MSBuild/.NET Framework para confirmar uma compilação real. Compile em Visual Studio; se surgirem novos erros, envie a lista atualizada.
