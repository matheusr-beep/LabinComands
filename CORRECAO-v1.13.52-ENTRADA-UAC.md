# LabComandos 1.13.52 — correção da entrada UAC e retorno ao desktop normal

- Master: 1.13.52.0
- Cliente: 1.13.41.0 (mantido conforme a linha de versões solicitada)

## Alterações efetivamente aplicadas
- O auxiliar SYSTEM voltou à sequência de mouse do protótipo anterior: `SetCursorPos` seguido de `mouse_event` para botão/roda. Foi removida a combinação de movimento absoluto com DOWN/UP que podia ser recusada no desktop Winlogon.
- Se o serviço detectar que o desktop Winlogon já não pode ser aberto/identificado (códigos 33, 34 ou 36), o cliente deixa o caminho seguro e executa a entrada no desktop normal. Falhas diferentes continuam sendo reportadas, sem mascarar erros reais.
- Captura UAC, protocolo autenticado e criptografia do texto foram preservados.

## Instalação e validação
O Cliente continua com AssemblyVersion 1.13.41.0. Para testar esta alteração, substitua manualmente o executável Cliente compilado e reinicie `LabComandosAdmin`; o atualizador que compara versões não tratará uma build com o mesmo número como atualização mais recente.

Esta fonte foi alterada e revisada estaticamente. A compilação e o teste de entrada precisam ser confirmados em Windows 10 real.
