# Testes v1.13.37

- ZIP baseado na fonte v1.13.36 recuperada do histórico local.
- Verificação de integridade do ZIP realizada após empacotamento.
- Compilação e teste em Windows não realizados neste ambiente.
- Teste recomendado: COMP08 com iTALC 2.0.2. Como não há `QuietUninstallString` e o comando é `C:\Program Files\iTALC\uninstall.exe`, o serviço deve solicitar o assistente interativo, não declarar sucesso silencioso.
- Após concluir o assistente no PC cliente, atualizar o inventário e confirmar que a entrada iTALC e o serviço `icas` desapareceram.
