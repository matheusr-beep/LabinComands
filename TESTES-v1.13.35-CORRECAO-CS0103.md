# Testes — LabComandos v1.13.35

- [x] Inspeção estática: `SplitUninstallCommand` está declarado em `ClientContext` como `internal static`.
- [x] Inspeção estática: todas as chamadas em `Program.cs` usam `ClientContext.SplitUninstallCommand(...)`.
- [x] Versões de AssemblyInfo conferidas: Master 1.13.35.0; Cliente 1.13.31.0.
- [x] Estrutura do ZIP validada após empacotamento.
- [ ] Compilação no Visual Studio: pendente.
- [ ] Teste funcional da desinstalação interativa em PC de laboratório: pendente.

Esta entrega corrige o erro CS0103 reportado. Não declarar compilação ou teste funcional como concluídos até executá-los no ambiente Windows/Visual Studio.
