# Validação de fonte — v1.10.5

Base: LabComandos v1.10.4. Alterações funcionais apenas no `Master/MapEditor.cs` e número de versão em `Master/Program.cs`.

Verificações executadas neste ambiente:
- Integridade lexical de parênteses, colchetes, chaves e strings nos arquivos .cs.
- XML .csproj válido e todos os caminhos `Compile Include` apontando para arquivos existentes.
- Verificação estática das integrações do menu da grade, encaixe de PC, movimento de grupo, desenho, ativação/desativação e persistência.
- Verificação aritmética de posicionamentos e limites nas quatro opções de espaçamento, em vários tamanhos de andar.
- Comparação de bytes: Cliente, Shared e Master/RemoteFeatures.cs idênticos à v1.10.4.
- Validação estrutural e CRC do arquivo ZIP de entrega.

**Limitação:** não há compilador do .NET Framework 4.8 WinForms neste ambiente. Não foi possível executar a solução ou testar o efeito visual/operacional com PCs reais. Compile e siga o roteiro em `TESTES-v1.10.5.md` no Visual Studio antes de distribuir.
