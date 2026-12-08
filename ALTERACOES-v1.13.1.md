# LabComandos v1.13.1 — Controle remoto avançado

## Recursos adicionados
- Arrastar e soltar: mantém o botão pressionado durante o movimento e o libera no MouseUp.
- Movimento do ponteiro remoto, com limitação de frequência e descarte de movimentos intermediários quando a rede está ocupada.
- Clique esquerdo, direito e do meio, incluindo pressionar/liberar separadamente.
- Roda do mouse (scroll).
- Atalhos rápidos: Ctrl+A, Ctrl+C, Ctrl+V, Alt+Tab e Win+R.
- Envio de combinações de teclas e texto Unicode, incluindo caracteres acentuados.
- Janela em tela cheia, estado de conexão/atualização e botão para liberar um botão do mouse preso.
- Chamadas de entrada remota executadas fora da thread da interface; movimentos podem ser descartados quando a rede ainda está ocupada para evitar fila de movimentos obsoletos.
- Mantém a autenticação HMAC e a porta TCP existentes; não foi criada uma porta de controle aberta.

## Uso recomendado
1. Compile `LabComandos.sln` em `Release | x86`.
2. Atualize primeiro somente um Cliente de teste e o Master.
3. Abra `Ver telas dos PCs` e selecione `Controlar este PC`.
4. Teste clique, arrastar/soltar, scroll, atalhos e envio de texto.
5. Somente depois da validação, distribua aos outros computadores.

## Limitações e segurança
- A imagem continua sendo atualizada por capturas periódicas (aprox. 1,2 s); isto não é vídeo de baixa latência.
- O controle atua na sessão interativa do usuário e não controla a área de trabalho segura do Windows, UAC protegido, tela de bloqueio ou Ctrl+Alt+Del.
- Win+R e outros atalhos podem abrir funções no PC remoto; use apenas em computadores administrados e com autorização.
- A qualidade de arrastar depende da latência da rede e do tempo de resposta do Cliente.
- O código não foi compilado nem executado neste ambiente; valide em um PC de teste antes da implantação.
