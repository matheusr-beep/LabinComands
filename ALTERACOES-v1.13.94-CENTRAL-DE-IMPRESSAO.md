# LabComandos 1.13.94 — Central de impressão (primeira implementação integrada)

## Implementado
- Menu do Cliente: “Solicitar impressão...” com seleção de arquivo.
- Envio do documento ao Master pela porta TCP 45983, com autenticação HMAC, validação de timestamp/nonce, limite de 50 MB, hash SHA-256 e formatos permitidos.
- Central de impressão no Master, acessível em Configurações > Impressora centralizada > Abrir fila de impressão.
- Fila com computador, usuário, nome do documento, horário e situação.
- Aprovação manual por padrão; checkbox de impressão automática inicia desmarcado.
- Seleção da estação da impressora permanece pelo UUID já configurado na versão 1.13.93.
- Ao aprovar, o Master transfere o documento ao Cliente escolhido e solicita ao Windows que o aplicativo associado execute a ação “print”.
- Registro de eventos em `%ProgramData%\LabComandos\PrintSpool\historico-impressao.log`.

## Requisitos e limites importantes
- A central/fila precisa estar aberta no Master para receber solicitações (listener ativo enquanto a janela estiver aberta).
- Liberar entrada TCP 45983 no Firewall do Windows do Master, restrita à rede local.
- O computador escolhido deve estar online, com o Cliente atualizado, driver da impressora instalado e impressora configurada como padrão do Windows.
- O comando “print” é encaminhado ao aplicativo associado ao tipo de arquivo. O status confirma que o Windows recebeu o pedido, não que a página saiu fisicamente; confirme a fila da impressora.
- Formatos aceitos: PDF, DOC/DOCX, XLS/XLSX, PPT/PPTX, TXT, RTF, JPG/JPEG e PNG. Limite 50 MB.
- O histórico em arquivo é mantido no Master; a fila em memória não é restaurada automaticamente se o Master fechar.
- Não foi possível compilar/testar em Windows/.NET Framework 4.8 neste ambiente. Teste funcional real ainda é obrigatório antes de distribuir.
- Não houve atualização remota de computadores.
