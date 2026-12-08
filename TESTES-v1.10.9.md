# Roteiro de testes — LabComandos v1.10.9

## Compilação
- [ ] Abrir `LabComandos.sln` no Visual Studio e recompilar `Release | x86`, 0 erros.
- [ ] Gerar kit e verificar `REPARAR-ATUALIZADOR.cmd`, `update-public.xml`, `client.labkey` e `LabComandosCliente.exe`.
- [ ] Importante: o Cliente deve ser 1.10.9.0 ou superior.

## Primeiro teste em um único PC
- [ ] Reparar a instalação v1.10.8 localmente pelo kit com administrador (uma vez).
- [ ] Consultar versões no Master: CLIENTE e ATUALIZADOR 1.10.9.0.
- [ ] Testar `Abrir Chrome`, `ping`, `CMD ipconfig` e obter nome de usuário.
- [ ] Abrir manualmente duas vezes o EXE instalado; somente uma instância deve escutar em 45980, sem popup de porta ocupada.
- [ ] Reiniciar Windows, verificar início automático e conexão.

## Atualização remota (somente quando pré-requisitos acima passarem)
- [ ] Criar novo binário com AssemblyVersion `1.10.9.1` e mesmo assinador no Master.
- [ ] Selecionar um PC; atualizar; confirmar que Master responde **AGENDADO**, não "concluído".
- [ ] Esperar execução do agendador (até 1 min), consultar versões e `last-update.txt`.
- [ ] Conferir `OK | 1.10.9.1`, nova versão responde ping; sem Cliente duplicado.
- [ ] Emular falha de reinicialização com programa de teste ocupando 45980: deve restaurar backup ou registrar erro sem loop infinito.
- [ ] Simular falta de usuário conectado: deve registrar `INSTALADA_AGUARDANDO_LOGIN`; verificar novo login.
- [ ] Simular falha antes da substituição (Cliente não sai) e confirmar que a tarefa não tenta repetidamente.
- [ ] Verificar que Clientes com updater 1.10.8 ou desconhecido são BLOQUEADOS pelo Master.
- [ ] Validar Windows 7 SP1 e Windows 10 com Firewall ativo.

**Não distribua amplamente antes de concluir os testes em um ou dois computadores.**
