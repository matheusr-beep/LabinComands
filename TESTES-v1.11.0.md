# Roteiro de testes — v1.11.0

1. Recompilar solução no Visual Studio (Release | x86). Verificar zero erros.
2. Abrir Master > Mapa, Habilitar edição > + PC; confirmar três opções na janela.
3. Adicionar três PCs, cada um com opção diferente. Verificar nomes/IP/usuário na planta.
4. Fechar/reabrir Master: os três modos e coordenadas devem permanecer iguais.
5. Selecionar PC existente, alterar `Rótulo no mapa`; clicar Desfazer e verificar retorno.
6. Aproximar dois PCs e verificar que nomes não se sobrepõem e mostram linhas de ligação.
7. Selecionar `Usuário conectado`; atualizar status no Master e verificar o usuário atual. Testar indisponibilidade/offline.
8. Alternar Habilitar/Concluir edição: seletor deve ficar desabilitado fora do modo edição.
9. Confirmar que Cliente 1.10.9 responde normalmente aos comandos já existentes (Chrome, CMD, transferências, status).
10. APENAS UMA MÁQUINA: após confirmar atualizador v1.10.9, enviar `Cliente\bin\Release\LabComandosCliente.exe` (v1.11.0.0), verificar resultado `OK` e versão via Consultar versões; cliente permanece online após reiniciar.
11. Se aparecer AGENDADO mas não retornar online, NÃO realizar novos envios. Verificar `C:\ProgramData\LabComandos\last-update.txt`, estado da tarefa e backup. Não apagar chaves.

Testes são instruções; não foram executados neste ambiente.
