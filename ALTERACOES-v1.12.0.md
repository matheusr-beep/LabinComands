# LabComandos v1.12.0 — Modernização visual do Master

## Escopo

Modernização exclusivamente visual em cima da **v1.11.1**, preservando o aplicativo desktop em Windows Forms, os controles existentes e o posicionamento geral da interface.

### Alterações no Master

- **Paleta central** renovada em `Master/Program.cs` (`Palette`): grafite neutro e superfícies em camadas, textos de contraste adequado, verde-água discreto para ações e status, vermelho reservado para ações de desligamento.
- **Botões normais** (`ModernButton`): desenho em GDI+, cantos arredondados de 7 px, hover/press/foco e estado desabilitado, sem depender do estilo clássico do Windows ou fontes de ícones externas. O helper existente `Button(...)` agora cria esses controles, sem mudar handlers dos comandos.
- **Navegação lateral**: seleção com fundo arredondado discreto e barra fina de destaque. Mantidos os mesmos nomes de abas e eventos.
- **Barra de busca e seletor Lista/Cartões/Mapa**: harmonizados com a paleta e o padrão dos botões existentes.
- **Indicadores do cabeçalho**: cartões com fundo arredondado e contorno fino.
- **Tabela**: cabeçalho mais limpo, tipografia e espaçamento revisados, linhas alternadas suaves e bordas menos evidentes. Permanecem a seleção múltipla e a ordenação por clique da v1.11.1.
- **Cartões dos computadores e comandos**: superfícies arredondadas, estados selecionados mais sutis e bordas consistentes; ações individuais preservadas.
- **Mapa 2D**: grade, salas, rótulos, linhas e seleção com cores discretas compatíveis com o novo tema; ToolStrips usam a nova paleta.
- **Barra de título do Windows**: tentativa opcional de modo escuro pela API DWM quando disponível. Em Windows 7 ou builds incompatíveis, o programa usa a barra de título padrão.
- **Versão exibida pelo Master**: 1.12.0.

### Preservação de funcionalidades

**Não foram alterados**: Cliente, comunicação TCP 45980, chaves, descoberta, atualização remota, assinatura, CMD, transferência de arquivos, Chrome, comandos de energia, dados dos PCs, persistência de mapas, grade magnética, rótulos e ordenação.

O projeto **Cliente permanece na versão anterior**. Esta é uma atualização do Master apenas.

## Limitação da validação

Foram realizadas verificações estáticas e de integridade do pacote. Não há compilador .NET Framework 4.8 / ambiente gráfico WinForms do Windows disponível neste ambiente, então **não foi possível compilar ou validar a aparência renderizada**. Confira a compilação e a interface em um computador de teste antes de substituir o Master em produção.
