# Correção da versão do Cliente — v1.13.4

A versão do assembly do Cliente estava fixada em `1.12.7.0`, apesar das alterações posteriores no código. O atualizador compara a versão do executável selecionado com a versão instalada no PC e rejeita versões iguais ou inferiores, exibindo “A versão recebida precisa ser mais recente”.

## Correção
- `Cliente/AssemblyInfo.cs`: `AssemblyVersion` e `AssemblyFileVersion` agora são `1.13.4.0`.

## Como usar
1. Abra `LabComandos.sln` no Visual Studio.
2. Selecione `Release | x86` e recompile a solução.
3. Na janela de atualização remota, selecione o novo `Cliente/bin/Release/LabComandosCliente.exe` compilado.
4. Confirme que a janela mostra a versão `1.13.4.0` antes de enviar.
5. Teste primeiro em um único computador.

**Importante:** apenas trocar o nome do ZIP/pasta não altera a versão embutida no executável. É necessário recompilar o Cliente para a versão nova ficar no arquivo `.exe`. O código-fonte foi atualizado, mas não foi possível compilar neste ambiente.
