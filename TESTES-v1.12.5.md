# Checklist — LabComandos Master v1.12.5

- [ ] Abrir solução no Visual Studio, selecionar Release | x86, compilar apenas Master.
- [ ] Exportar kit inicial usando Cliente já compilado.
- [ ] Confirmar presença de: INSTALAR-LABCOMANDOS.cmd, INSTALAR-LABCOMANDOS.ps1, LabComandosCliente.exe, client.labkey, update-public.xml.
- [ ] Em Windows com .NET 4.8, clicar no CMD e confirmar que o download é dispensado e o instalador original abre.
- [ ] Em máquina de teste Windows 7 SP1 sem .NET 4.8, confirmar que há opção de instalar runtime oficial; autorizar, conferir progresso, depois conferir início do instalador do Cliente.
- [ ] Confirmar que recusar o download NÃO tenta abrir Cliente.
- [ ] Confirmar que o Windows 7 sem SP1 é bloqueado com mensagem clara.
- [ ] Simular rede desconectada: exibir instruções de download offline, sem executar arquivos de origem não confiável.
- [ ] Disponibilizar instalador Microsoft offline no mesmo diretório; confirmar que a assinatura é validada e que não tenta fazer download.
- [ ] Confirmar que um retorno 3010 da Microsoft solicita reinicialização e não inicia o Cliente prematuramente.
- [ ] Reiniciar quando solicitado, executar novamente o CMD e concluir instalação do Cliente.
- [ ] Verificar que o Cliente inicia no Windows e aparece no Master, TCP 45980.
- [ ] Não alterados: versão do Cliente, atualizador, mapa, CMD, Chrome e envio de arquivos.

A verificação nesta máquina foi estática; **não houve compilação nem execução em Windows 7**. Primeiro teste deve ser feito em um PC de laboratório antes de distribuir aos demais.
