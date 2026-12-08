# LabComandos v1.13.40 — tratamento da interrupção de captura no UAC

## Alterações
- O painel **Telas** diferencia uma resposta do cliente sem imagem de uma perda de conexão.
- Quando a consulta ao desktop retorna `Indisponível`, o painel informa **“Possível UAC / desktop seguro — captura suspensa. Aguardando retorno…”**.
- O último frame é removido nesse estado para não aparentar que a imagem continua ao vivo.
- O cliente continua respondendo normalmente; quando a captura normal voltar a funcionar, o próximo ciclo de atualização substitui o aviso pela imagem atual.
- Respostas de erro de captura preservam os campos de diagnóstico do desktop.
- Versões: Master 1.13.40.0; Cliente 1.13.35.0.

## Limitação importante
Esta versão **não captura nem controla o desktop seguro `Winlogon`**. Ela apenas melhora o diagnóstico e o comportamento do painel durante a interrupção, retomando a captura do desktop normal depois que o Windows retornar a ele. O serviço `LabComandosAdmin` ainda não implementa um capturador privilegiado na sessão interativa. Não foram adicionados mecanismos para ler credenciais, automatizar a aprovação do UAC ou desativar o desktop seguro.

A captura do desktop seguro é uma capacidade separada e deliberadamente não é simulada nesta versão. O Windows restringe o desktop `Winlogon` a um conjunto muito limitado de processos/contas; consulte a documentação Microsoft sobre [desktops](https://learn.microsoft.com/en-us/windows/win32/winstation/desktops) e [Winlogon](https://learn.microsoft.com/en-us/windows/win32/secauthn/initializing-winlogon).
