# LabComandos 1.13.88 — Otimização do histórico e operações em segundo plano

## Master 1.13.88.0
- Histórico de atividade não cria mais cartões para todas as imagens de uma vez. A consulta de arquivos é executada em segundo plano.
- Exibição paginada em grupos de até 60 capturas, com navegação anterior/próxima.
- Miniaturas são decodificadas em segundo plano, com no máximo quatro leituras simultâneas; a prévia maior é carregada somente para a imagem selecionada/última da página.
- Imagens antigas são descartadas ao trocar de página/consulta para reduzir consumo de memória.
- Envio de comandos CMD permanece assíncrono e limita a seis conexões simultâneas, evitando rajadas de conexões e mantendo a interface livre.
- Atualização remota passa a trabalhar em pequenos lotes de três computadores, em tarefas de segundo plano, com progresso por lote.

## Client
- Sem alteração de protocolo ou de coleta. Client permanece na versão 1.13.76.0.
- Não é necessário atualizar os Clients; atualização somente do Master.

## Testes
- Verificação estrutural e inspeção estática do código e do pacote.
- Não foi possível compilar/executar o WinForms neste ambiente; validar no Windows antes de liberar para todos.
