# LabComandos v1.13.82 — Correção do bloqueio de teclado e mouse

## Causa investigada
A versão 1.13.81 dependia exclusivamente da API `BlockInput(true)`. Quando o Windows recusava essa chamada, o Cliente encerrava o comando com falha, mesmo com a sobreposição visual já criada. A versão anterior também não informava o código Win32 retornado.

## Correção
- Mantida a tentativa de bloqueio nativo por `BlockInput`.
- Se o Windows recusar a API, o Cliente ativa hooks de baixo nível do Windows para suprimir eventos físicos de teclado e mouse na sessão interativa.
- A sobreposição visual permanece em todos os monitores.
- Os hooks são removidos no desbloqueio, no failsafe de 60 minutos e no encerramento do Cliente.
- Se os dois mecanismos falharem, a resposta agora informa os códigos Win32 de cada falha.
- Ctrl+Alt+Del continua reservado ao Windows e não é interceptado.

## Versões
- Master: 1.13.82.0.
- Cliente: 1.13.73.0.

## Implantação
Atualizar o Master e somente um dos 20 computadores de teste com o Cliente novo. Não atualizar os demais computadores até validar o teste.

## Validação
Revisão estática do fonte e integridade do ZIP. A compilação e o teste funcional precisam ser realizados em Windows com .NET Framework 4.8; não foram executados neste ambiente.
