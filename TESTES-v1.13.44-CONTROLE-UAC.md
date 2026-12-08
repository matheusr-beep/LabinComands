# Testes v1.13.45 — roteiro

1. Compile Master e Cliente em Release / x86.
2. Atualize um único cliente Windows 10 e reinicie `LabComandosAdmin`.
3. Abra Controle remoto e force uma solicitação UAC.
4. Teste mover ponteiro, clique em opções sem aprovar, Tab/setas, digitação manual e cancelar.
5. Confirme que, ao fechar o UAC, o controle volta ao desktop normal.
6. Confira mensagens `Entrada recusada` e códigos do auxiliar caso algum evento falhe.

Não considerar validado até compilar e testar em Windows real.
