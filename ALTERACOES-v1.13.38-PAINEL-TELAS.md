# LabComandos v1.13.38 — Painel Telas

## Implementado
- Novo item **Telas** na navegação lateral.
- Página integrada ao Master, exibindo miniaturas dos computadores selecionados na página Computadores.
- Atualização automática a cada 4 segundos enquanto a página Telas estiver aberta.
- Atualização manual e botão para abrir o controle remoto individual já existente.
- A galeria acompanha mudanças na seleção quando a página é atualizada.
- Imagens anteriores são descartadas ao atualizar ou reconstruir os cartões para reduzir vazamento de memória.
- O temporizador de captura é interrompido ao sair da página e ao fechar o Master.

## Limitação explícita desta etapa
Esta versão reutiliza a captura de tela normal já existente (`screen`). Ela ainda **não captura nem controla o Secure Desktop do UAC**. O suporte à tela segura exige uma implementação separada no serviço/servidor, validação específica para Windows 7 e 10 e testes com assinatura/confiança de código. A interface identifica essa etapa como futura para não sugerir que o UAC já está coberto.

## Segurança
- Mantém a autenticação/chave compartilhada do protocolo atual.
- Não desativa UAC, não aprova elevações e não coleta credenciais.
- O controle remoto continua sendo iniciado explicitamente pelo professor por computador.
