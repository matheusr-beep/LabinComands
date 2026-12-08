# LabComandos 1.13.63.0 — Revisão transversal de responsividade

Base: 1.13.62.0.

## Alterações
- Adicionada camada central `ResponsiveUi`, ativada na inicialização do Master e aplicada automaticamente a formulários abertos, inclusive diálogos criados dinamicamente.
- Formulários passam a usar escala por DPI e são limitados à área de trabalho do monitor em que aparecem; janelas maiores que a área útil são reduzidas e reposicionadas.
- Contêineres `Panel` com filhos que ultrapassem o viewport recebem rolagem automática, evitando que conteúdo de formulários antigos fique inacessível.
- Mantidos os layouts existentes, identidade visual e handlers de rede, captura e entrada remota.
- Atualizadas as versões Master e Cliente para 1.13.63.0.

## Limites e validação
Esta é uma camada transversal de compatibilidade, não uma reconstrução individual de todos os layouts absolutos. `FlowLayoutPanel`, `TableLayoutPanel`, grids e páginas já responsivas continuam responsáveis pela reorganização interna. É necessário validar no Windows em 100%, 125% e 150% de DPI e em 1366x768, 1920x1080 e 2560x1440. Compilação Windows/.NET Framework 4.8 não foi executada neste ambiente Linux.


## Complemento v1.13.65.0 — galeria de telas e rolagem

- Adicionado controle deslizante na barra da página Telas para redimensionar os cartões/pré-visualizações de 150 a 300 px.
- Largura inicial reduzida para 210 px, permitindo visualizar mais computadores por linha; a quebra de linhas e a rolagem acompanham o tamanho escolhido.
- A barra inferior de comandos é recolhida enquanto a página Telas está aberta, liberando sua altura para a galeria; ela retorna nas demais páginas.
- Aplicado o tema escuro `DarkMode_Explorer` às barras de rolagem nativas de painéis com AutoScroll e caixas de texto multilinha, quando suportado pelo Windows. Em versões sem suporte (incluindo Windows 7), permanece a barra nativa padrão para preservar compatibilidade.
- Versões Master e Cliente atualizadas para 1.13.65.0.

**Validação:** alterações verificadas estaticamente e pacote ZIP validado. A compilação .NET Framework 4.8 e a aparência efetiva das barras devem ser confirmadas em Windows 10/11 e Windows 7, pois não há ambiente Windows/MSBuild disponível nesta sessão.
