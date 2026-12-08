# LabComandos v1.13.56 — Correção da API de posicionamento do mouse no UAC

## Causa identificada
O auxiliar UAC importava `SecureSetCursorPos` como se fosse uma função exportada por `user32.dll`. Esse símbolo não existe na API do Windows e provocava `EntryPointNotFoundException` antes do envio de qualquer clique.

## Correção
- Mantido o nome interno `SecureSetCursorPos`, mas o P/Invoke agora aponta explicitamente para a função real `SetCursorPos` (`EntryPoint="SetCursorPos"`).
- Preservados o fluxo do teclado, o envio de botões/roda via `SendInput`, a detecção do desktop e os diagnósticos da versão 1.13.55.
- Master e Cliente atualizados para `1.13.56.0`.

## Teste necessário
1. Compilar Master e Cliente em Release/x86.
2. Atualizar o Cliente no PC de teste e reiniciar o serviço `LabComandosAdmin`.
3. Abrir o UAC e testar movimento do ponteiro, clique esquerdo e direito, além do teclado.
4. Confirmar e cancelar o UAC em testes separados; verificar se teclado e mouse voltam a funcionar no desktop normal.
5. Se o movimento funcionar mas o clique não, enviar as linhas novas do log `Cliente-Servico-Entrada-UAC.log` para identificar eventual bloqueio de `SendInput`.

A alteração foi revisada estaticamente e o ZIP foi verificado. Este ambiente não dispõe de compilador Windows/.NET Framework nem de sessão Windows; portanto, a execução ainda precisa ser validada no PC de teste.
