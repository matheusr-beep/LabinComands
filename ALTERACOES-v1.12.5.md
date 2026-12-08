# LabComandos Master v1.12.5 — Pré-instalador do .NET Framework 4.8

## Objetivo

A instalação inicial do Cliente não pode depender do .NET Framework 4.8 já estar no computador. Por isso, o Master agora inclui um **pré-instalador separado**, baseado em CMD + Windows PowerShell 2.0 (compatível com Windows 7 SP1).

## Fluxo

1. No Master, **Ferramentas > Exportar kit inicial**, escolhendo `LabComandosCliente.exe` compilado em Release.
2. O kit exportado incluirá `INSTALAR-LABCOMANDOS.cmd` e `INSTALAR-LABCOMANDOS.ps1`, além dos arquivos que já existiam.
3. No computador de destino, dê duplo clique em **INSTALAR-LABCOMANDOS.cmd**. É solicitada confirmação UAC/credencial administrativa.
4. O script verifica no Registro se há .NET 4.8 ou superior (`Release >= 528040`).
5. Se estiver instalado, inicia o Cliente normalmente, sem download.
6. Caso contrário, o administrador confirma a instalação do .NET 4.8.
7. Primeiro procura `NDP48-x86-x64-AllOS-ENU.exe` ao lado do kit; se não existir, baixa o pacote offline pelo redirecionador oficial da Microsoft (`https://go.microsoft.com/fwlink/?linkid=2088631`).
8. Valida a assinatura Authenticode da Microsoft antes de executá-lo.
9. Executa o instalador da Microsoft com progresso visível, sem forçar reinicialização.
10. Se não for necessário reiniciar, verifica de novo o Registro e inicia o Cliente. Em caso de reinicialização obrigatória, pede para reiniciar e executar o mesmo CMD uma segunda vez.

## Compatibilidade e limites

- **Windows 7 requer SP1**. Máquinas sem SP1 devem ser atualizadas antes.
- Sistemas Windows 7 antigos podem não conseguir estabelecer TLS 1.2 ou validar assinaturas SHA-2. Corrija as atualizações do sistema; não desative a verificação de assinatura. Como alternativa, use o pacote offline obtido da Microsoft.
- **O instalador NÃO baixa SDK ou pacote de desenvolvimento**; baixa apenas o runtime redistribuível adequado aos Clientes.
- O procedimento não remove o .NET existente nem modifica o Firewall além do que já é feito pelo instalador original do Cliente.
- Se o Windows precisar reiniciar, a retomada exige executar o mesmo CMD outra vez (o kit e o download são reutilizados).
- O duplo clique **diretamente no `LabComandosCliente.exe`** continua exigindo o .NET 4.8. Execute o novo **`INSTALAR-LABCOMANDOS.cmd`** para a primeira instalação.
- Nada foi modificado no código do Cliente, no atualizador remoto nem no protocolo TCP 45980.
- Os arquivos `client.labkey` do kit contêm uma chave administrativa da rede. Não compartilhe o kit publicamente.

## Fonte oficial

- .NET Framework 4.8: https://dotnet.microsoft.com/pt-br/download/dotnet-framework/net48
- Instalador offline Windows: https://support.microsoft.com/pt-br/servicing/dotnetframework/2019/10/microsoft-net-framework-4-8-offline-installer-for-windows
