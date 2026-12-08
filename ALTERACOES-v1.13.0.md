# LabComandos v1.13.0 — Controle remoto interativo

- Adicionado botão “Controlar este PC” em cada miniatura.
- Janela individual com atualização da tela a cada ~1,2 s.
- Clique esquerdo/direito/meio na imagem mapeia para coordenadas da tela real do Cliente.
- Teclas enviadas quando a área da imagem está selecionada; campo de texto permite enviar texto e Enter.
- Entrada remota usa a mesma porta e assinatura HMAC do protocolo existente. Não foi criado canal sem autenticação.
- O Cliente só aceita ações de mouse, tecla e texto com limites; não executa comandos arbitrários nesta nova função.

## Limitações

- Controle funciona apenas na sessão interativa do Cliente e não contorna a tela segura de UAC, tela de bloqueio ou Ctrl+Alt+Del.
- Clique e teclado são enviados por eventos individuais; não é uma solução de streaming de baixa latência como RDP/Veyon.
- Compilação/execução em Windows não foi possível neste ambiente. Teste em um PC de laboratório antes de atualizar os demais.
