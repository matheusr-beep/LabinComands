# LabComandos 1.13.91 — Fechamento ampliado de janelas

## Master 1.13.91.0
- Mantido o botão existente “Fechar programas” e o envio somente aos computadores selecionados.
- Atualizado o texto de versão.
- A captura de atividade continua aceitando Clientes 1.13.77.0 e 1.13.78.0.

## Cliente 1.13.78.0
- O comando `closeapps` agora enumera janelas visíveis da sessão interativa e solicita o fechamento normal com `WM_CLOSE`.
- Inclui aplicativos comuns, jogos com janela e janelas de pastas do Explorador (`CabinetWClass` / `ExploreWClass`).
- No Explorer, fecha apenas janelas de pastas; preserva desktop e barra de tarefas.
- Preserva o próprio Cliente, Master e processos/elementos essenciais do Windows.
- Não encerra processos à força: aplicativos podem solicitar salvamento de documentos e permanecer abertos até o usuário responder.
- A resposta informa quantas janelas tiveram fechamento solicitado, falhas e janelas ignoradas/protegidas.

## Implantação e testes
- Esta alteração exige atualizar o Cliente para 1.13.78.0 nos computadores de teste que receberão o comando.
- Atualizar primeiro somente os 20 PCs do grupo de teste; não incluir os outros 30.
- Fonte revisada estaticamente. Não foi possível compilar/testar em Windows neste ambiente.
