# Roteiro de testes — v1.13.81

1. Atualizar Master e apenas um dos 20 Clientes de teste para v1.13.72.
2. Selecionar um único PC e clicar em “Bloquear tela”; verificar que somente ele fica com a tela preta e sem entrada de teclado/mouse.
3. Clicar novamente; confirmar que o botão passa a “Desbloquear tela” e que a entrada volta.
4. Selecionar dois PCs e repetir; confirmar que somente os dois selecionados são afetados.
5. Com seleção mista (um bloqueado e outro liberado), clicar para bloquear; ambos devem ficar bloqueados. Depois clicar novamente para liberar ambos.
6. Testar liberação por comando remoto e a liberação automática de segurança após 60 minutos (ou reduzir temporariamente o intervalo em ambiente de teste).
7. Testar PCs com Cliente antigo: o Master deve exibir erro de comando desconhecido, sem afetar o PC.
8. Confirmar que a seleção e o mapa continuam preservados.

Não foi possível compilar nem executar testes WinForms neste ambiente.
