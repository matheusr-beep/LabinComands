# LabComandos v1.13.83 — Sincronização do estado de bloqueio

## Problema corrigido
O Cliente aplicava o bloqueio, mas o Master podia continuar exibindo “Bloquear tela” porque a variável `screenLocked` era escrita na thread da interface e lida pela thread de comunicação. Sem garantia explícita de visibilidade entre threads, uma resposta de ping podia reportar um estado antigo.

## Alterações
- Declarado `screenLocked` como `volatile`, garantindo que as threads de comunicação leiam o estado atualizado do bloqueio.
- Mantido o Master atualizando o estado local assim que recebe confirmação dos comandos `lockscreen` e `unlockscreen`.
- O botão continua considerando somente os computadores selecionados: mostra “Desbloquear tela” quando todos os selecionados estão bloqueados; se houver mistura de estados, oferece bloquear todos os selecionados.
- Nenhuma alteração no mapa, cadastro, seleção ou nos demais comandos.

## Versões
- Master: 1.13.83.0.
- Cliente: 1.13.74.0.

## Instalação e teste
1. Atualize o Master para 1.13.83.
2. Atualize somente um PC do grupo de teste para Client 1.13.74.
3. Selecione esse PC e clique em “Bloquear tela”. O botão deve mudar para “Desbloquear tela”.
4. Clique em “Desbloquear tela”. O botão deve voltar para “Bloquear tela”.
5. Confirme também que o estado permanece correto após a atualização periódica de status.

## Validação
Revisão estática do fonte e integridade do ZIP realizadas. Compilação e teste funcional no Windows não foram executados neste ambiente.
