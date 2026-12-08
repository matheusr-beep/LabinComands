# LabComandos — configurações de compilação corrigidas

O ZIP original trazia a solução apenas com as configurações Debug|Any CPU e Release|Any CPU. O Visual Studio apresentado nas fotos estava usando a plataforma x86; por isso Release não aparecia nessa plataforma.

Esta correção adiciona à solução **Debug|x86 e Release|x86**, mantém as opções Any CPU e declara explicitamente as quatro combinações nos projetos Master e Cliente. O código-fonte C#, o protocolo, os dados e as rotinas de instalação/atualização foram preservados.

## No Visual Studio

1. Feche a solução anterior (se estiver aberta) e extraia **todo** este ZIP em uma pasta nova.
2. Abra `LabComandos.sln` dessa nova pasta (não abra diretamente o `.csproj`).
3. Na barra superior, selecione **Release** no primeiro menu e **x86** no segundo.
4. Vá em **Compilar > Gerenciador de Configurações** e confirme que tanto Master quanto Cliente exibem **Release | x86** e que a coluna Compilar esteja marcada.
5. Clique em **Compilar > Recompilar Solução**.
6. Se não houver erros, o Cliente compilado estará em `Cliente\bin\Release\LabComandosCliente.exe` e o Master em `Master\bin\Release\LabComandosMaster.exe`.
7. No Master, ao escolher **Exportar kit inicial**, selecione esse `LabComandosCliente.exe` compilado em Release, não o `.csproj` e não o ZIP.

Se o Visual Studio continuar mostrando apenas Debug, confirme que abriu o arquivo `.sln` **deste ZIP**, e não a solução antiga. Feche e reabra o Visual Studio para descartar uma configuração anterior que tenha ficado em cache.

## Observações

- A configuração x86 foi mantida por compatibilidade com os equipamentos do laboratório.
- O projeto usa .NET Framework 4.8 e requer as ferramentas de desenvolvimento correspondentes no Visual Studio.
- Esta revisão altera apenas `LabComandos.sln`, `Master/Master.csproj` e `Cliente/Cliente.csproj`. Nenhum `.cs` foi modificado.
- As configurações foram verificadas estaticamente; não há compilador MSBuild/.NET Framework para Windows neste ambiente para um teste real.
