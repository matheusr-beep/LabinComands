# Testes — LabComandos v1.13.82

1. Atualizar o Master para 1.13.82 e um único Cliente de teste para 1.13.73.
2. Selecionar somente esse PC e acionar Bloquear tela.
3. Confirmar que a tela fica coberta e que teclado/mouse não interagem com os aplicativos.
4. Acionar Desbloquear tela no Master e confirmar que a entrada retorna.
5. Repetir com o Cliente iniciado normalmente e após reiniciar o Windows.
6. Confirmar que o failsafe libera a entrada (em homologação, reduzir temporariamente o intervalo apenas em cópia de teste).
7. Se houver falha, copiar a mensagem completa com os códigos Win32.

Ctrl+Alt+Del permanece disponível por segurança do Windows.
