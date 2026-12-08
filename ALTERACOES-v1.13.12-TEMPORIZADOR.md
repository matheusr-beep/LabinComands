# LabComandos — Temporizador de comandos (v1.13.12)

- Adicionados intervalo em minutos, botão **Temporizador ON** e botão **Temporizador OFF** na janela Comando CMD.
- O temporizador é mantido no formulário principal; fechar a janela Comando CMD não o encerra.
- A barra inferior do programa mostra o estado ativo e o resultado do último ciclo.
- Cada ciclo envia o comando aos PCs selecionados na ativação. Clientes indisponíveis geram falha naquele ciclo; os próximos ciclos continuam.
- Evita sobrepor ciclos quando uma execução anterior ainda está em andamento.
- Encerrar o LabComandos interrompe o temporizador.
- Intervalo permitido: 1 a 1440 minutos.

## Observações

O comando é executado com as permissões do usuário conectado no Cliente, conforme o comportamento existente. O botão OFF interrompe as repetições futuras; não cancela um comando que já tenha sido enviado ao Cliente.

## Validação

Alteração de código-fonte. Não foi possível compilar nem executar os testes de interface neste ambiente; compilar no Visual Studio e testar em PCs de laboratório antes de distribuir.
