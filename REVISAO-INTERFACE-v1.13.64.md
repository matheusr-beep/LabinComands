# LabComandos 1.13.65.0 — galeria de telas e barras de rolagem

## Alterações

- Incluído um controle deslizante em **Telas** para redimensionar os cartões e as imagens dos computadores, de 150 a 300 px.
- O tamanho inicial passou para 210 px, permitindo exibir mais computadores por linha sem exigir ajuste manual.
- A galeria recalcula a largura e a altura da prévia em tempo real e mantém a quebra automática de linhas e a rolagem vertical/horizontal conforme o espaço disponível.
- A barra inferior de comandos é recolhida enquanto a página **Telas** está aberta, devolvendo aproximadamente 142–180 px à área de visualização. Ela retorna nas demais páginas.
- A camada global de responsividade aplica o tema escuro nativo `DarkMode_Explorer` a painéis com `AutoScroll` e caixas de texto com barras de rolagem, quando o Windows oferece esse tema. Em Windows 7 ou sistemas sem suporte, a barra nativa permanece como alternativa compatível.
- Master e Cliente atualizados para a versão 1.13.65.0.

## Verificações

- Conferência estática das alterações e das referências de versão.
- Integridade do ZIP verificada após empacotamento.
- A compilação do .NET Framework 4.8 e a aparência das barras de rolagem ainda precisam ser validadas em Windows. O tema `DarkMode_Explorer` depende da versão/tema do Windows; o fallback nativo evita bloquear a rolagem em sistemas antigos.
