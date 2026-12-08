# Testes — LabComandos v1.13.31

- [ ] Compilar Master e Cliente no Visual Studio com a configuração Release.
- [ ] Instalar/atualizar Cliente e Serviço juntos em um PC de teste.
- [ ] Confirmar que a versão do Cliente/Serviço é 1.13.27.0 e Master 1.13.31.0.
- [ ] Em PC12, verificar ACL e proprietário de `C:\Program Files\CPUID\CPU-Z\unins000.exe` e diretórios ancestrais.
- [ ] Repetir desinstalação silenciosa do CPU-Z.
- [ ] Confirmar que uma ACL com `Authenticated Users` apenas em `InheritOnly` não é tratada como permissão no objeto atual.
- [ ] Confirmar que uma ACE Allow de escrita para grupo local/de domínio personalizado causa recusa.
- [ ] Confirmar que arquivo/pasta com proprietário não confiável causa recusa.
- [ ] Confirmar que ACL ilegível, caminho UNC, reparse point e executável alterável por usuário comum continuam recusados.
- [ ] Confirmar que `cmd.exe`, PowerShell e outros hosts genéricos continuam bloqueados.
- [ ] Verificar logs do serviço e confirmar que não registram chaves ou segredos.

**Importante:** a checagem é conservadora e pode recusar uma ACE Allow mesmo quando uma ACE Deny também exista. Não relaxar a validação sem revisar a ACL completa.
