# Roteiro de teste — v1.13.40

1. Atualize Master e Cliente para as versões incluídas.
2. Abra **Telas** e confirme que o frame é atualizado normalmente.
3. No cliente, provoque um prompt UAC com a política de desktop seguro habilitada.
4. Observe se o painel remove a imagem antiga e apresenta o aviso de possível UAC/desktop seguro, sem marcar o cliente como desconectado.
5. Feche o prompt UAC no próprio cliente.
6. Aguarde um ciclo de atualização (até 4 segundos) e confirme que a imagem atual reaparece e o status volta para Online.
7. Repita em Windows 10 e Windows 7, anotando versão do Windows e texto exibido.

Se aparecer apenas “Falha ao capturar a tela” ou o cliente ficar offline, salve o texto exato do status e os logs do cliente. O resultado depende de como a versão do Windows reporta a falha de acesso ao desktop.

**Não validado por compilação ou execução neste ambiente.** Este pacote precisa ser compilado e testado nos computadores de laboratório antes de distribuição ampla.
