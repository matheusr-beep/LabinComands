# Roteiro de testes — LabComandos v1.10.0

## Compilação

- [ ] Abrir `LabComandos.sln` no Visual Studio para Windows e recompilar em Release.
- [ ] Confirmar 0 erros nos projetos Master e Cliente (incluindo a referência `System.Management`).
- [ ] Confirmar que os dois executáveis iniciam; fechar o Cliente antigo antes de iniciar o novo.

## Editor de mapa

- [ ] Abrir Lista, Cartões e Mapa alternadamente, sem perder cadastro de PCs.
- [ ] Criar salas, arrastar, redimensionar pelos lados e cantos, renomear e excluir.
- [ ] Criar os andares 0, +1, +2, +3; navegar com ▲ e ▼; renomear andar.
- [ ] Excluir um andar com PCs e conferir confirmação; computadores continuam cadastrados na Lista.
- [ ] Posicionar um PC no mapa, fechar o Master, abrir novamente e conferir posição exata.
- [ ] Abrir Mapa, clicar no PC e verificar nome, IP, online/offline, grupo, andar e sala.
- [ ] Acionar Mover PC e clicar em nova posição. ESC deve cancelar modo Mover.
- [ ] Testar seleção por área com Shift+arrastar dentro de uma sala e arrastar múltiplos PCs selecionados.
- [ ] Testar Ctrl+clique, zoom, deslocamento da planta com botão direito e Centralizar.
- [ ] Excluir um PC do mapa; confirmar que ele continua disponível em Lista/Cartões.
- [ ] Mover uma sala contendo PCs e confirmar que eles acompanham a sala.
- [ ] Abrir o arquivo `%APPDATA%\LabComandos\school-map.json` (backup `.bak` disponível).

## Propriedades

- [ ] Atualizar um Cliente e abrir Propriedades de um PC online.
- [ ] Validar CPU, placa-mãe, RAM, HD/SSD e sistema operacional com o Gerenciador de Dispositivos / Informações do Sistema.
- [ ] Desligar o PC e consultar Propriedades; último inventário salvo deve continuar legível.
- [ ] Com Cliente v1.9.9.1, confirmar que o Master indica a necessidade de atualização em vez de travar.

## Regressão e escalabilidade

- [ ] Testar Abrir Chrome, Abrir site (por exemplo `https://kahoot.com`), Opções Chrome e executar programa.
- [ ] Testar CMD (`ipconfig`), envio de um arquivo `.txt` e cópia UNC de uma pasta de teste.
- [ ] Verificar descoberta, grupos, renomear, seleção múltipla e barra de status.
- [ ] Conferir a interface com 30–50 PCs cadastrados em 1366×768 e 1920×1080 e escalas 100%/125%/150%.
- [ ] Confirmar que a tela do mapa continua operável ao redimensionar a janela.
