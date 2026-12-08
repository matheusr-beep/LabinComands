# LabComandos 1.13.67.0 — opções de design

## Aparência disponível em Configurações
- **Padrão LabComandos**: mantém a identidade visual escura atual (padrão de instalação).
- **Claro Profissional**: superfícies claras, texto escuro e acento azul.
- **Azul Noturno**: fundo azul-marinho, contraste elevado e acento azul vivo.
- **Grafite Âmbar**: grafite quente, superfícies terrosas e acento âmbar.

A escolha é gravada em `%APPDATA%\\LabComandos\\interface-theme.txt`. A aplicação solicita reinício para reconstruir todas as janelas e controles com a paleta escolhida. Se o arquivo não existir ou contiver um valor inválido, o sistema usa o tema padrão atual.

A mudança é visual e não altera configurações de rede, cadastro de PCs, comandos ou protocolos dos clientes.
