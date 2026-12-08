# Roteiro de testes — temporizador

1. Abrir Comando CMD, inserir `hostname`, intervalo `1` e clicar Executar CMD.
2. Confirmar o resultado imediato e a mensagem de ativação na barra inferior.
3. Fechar a janela Comando CMD e verificar que a mensagem permanece e que há novo ciclo após um minuto.
4. Abrir Comando CMD novamente e clicar Temporizador OFF; confirmar que não ocorrem novos ciclos.
5. Desligar/desconectar um Cliente e confirmar que os demais continuam sendo processados.
6. Testar intervalos inválidos (0, texto, acima de 1440).
7. Encerrar o LabComandos e confirmar que não há novas execuções.
8. Confirmar que não se sobrepõem ciclos quando o comando demora.
