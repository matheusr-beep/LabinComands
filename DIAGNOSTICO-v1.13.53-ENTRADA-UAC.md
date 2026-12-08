# v1.13.53 — Diagnóstico de entrada UAC

- Preserva o fluxo de teclado já existente no auxiliar SYSTEM.
- Eventos de mouse no desktop Winlogon agora usam `SendInput` para botão/roda, após posicionar o cursor.
- A recusa do auxiliar agora informa o código e a etapa, incluindo o erro Win32 de `SendInput`.
- Master e Cliente identificados como 1.13.53.0 para evitar confusão na substituição manual.

## Teste
1. Substitua Master e Cliente; reinicie `LabComandosAdmin`.
2. No UAC, teste primeiro uma tecla e depois clique esquerdo.
3. Feche o UAC e teste uma tecla e um clique no desktop normal.
4. Se houver falha, copie a mensagem completa: agora ela deve trazer `Código N: descrição`.

A alteração foi revisada estaticamente e o ZIP será verificado. Não foi possível compilar/executar em Windows neste ambiente.
