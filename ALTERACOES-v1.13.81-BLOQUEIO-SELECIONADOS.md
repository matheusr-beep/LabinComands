# LabComandos v1.13.81 — Bloqueio dos computadores selecionados

## Master
- Adicionado um único botão na barra inferior para bloquear/liberar os computadores selecionados.
- O botão alterna entre “Bloquear tela” e “Desbloquear tela” conforme o estado informado pelos Clientes.
- A ação respeita exclusivamente a seleção atual; não usa a lista completa de computadores.
- A confirmação informa quantos computadores serão afetados.
- O ícone de Ferramentas foi redesenhado como chave inglesa.

## Cliente v1.13.72
- Novos comandos autenticados `lockscreen` e `unlockscreen`.
- Exibe uma sobreposição preta em todos os monitores e usa a API do Windows para bloquear teclado e mouse físicos.
- Suspende também a injeção de teclado/mouse pelo controle remoto enquanto o bloqueio estiver ativo.
- Ctrl+Alt+Del permanece reservado ao Windows.
- Liberação automática de segurança após 60 minutos; o comando remoto de desbloqueio também libera a entrada.
- O estado é informado ao Master nas respostas de ping.

## Implantação
- A função exige Master 1.13.81 e Cliente 1.13.72.
- Atualizar somente os 20 PCs do grupo de teste já definido; os demais computadores permanecem sem atualização até autorização.
- O ZIP contém os fontes. A compilação e o teste real devem ser feitos em Windows com .NET Framework 4.8.
