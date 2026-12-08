# LabComandos 1.13.67.0 — revisão global de rolagem e listas suspensas

## Alterações
- Centralizada a aplicação do acabamento visual em `Master/ResponsiveUi.cs` para controles criados na inicialização e controles adicionados posteriormente.
- Padronizadas as cores de caixas de combinação (`ComboBox`) e listas (`ListBox`, `ListView` e `TreeView`) com a paleta escura do Master.
- Aplicado o tema nativo escuro, quando suportado pelo Windows, a caixas de combinação e a controles que possuem barras de rolagem: painéis roláveis, caixas de texto, `RichTextBox`, listas, grades e barras de rolagem independentes.
- Mantida a compatibilidade: se o Windows não aceitar o tema nativo escuro (incluindo Windows 7), o controle continua usando o tema nativo do sistema. Não há substituição da lógica de rolagem nem de eventos dos controles.
- Mantida a correção de acesso às propriedades `TextBox.ScrollBars` e `RichTextBox.ScrollBars`.
- Versões Master e Cliente atualizadas para `1.13.67.0`.

## Observação técnica
O Windows controla a pintura de algumas barras de rolagem nativas. O tema escuro por `SetWindowTheme` depende da versão/build do Windows; em sistemas sem suporte, a barra permanece no estilo nativo. A revisão padroniza todos os controles identificados no código do Master, mas não força desenho proprietário das barras, evitando quebrar interação, acessibilidade ou compatibilidade com Windows 7.

## Validação
- Revisão estática dos pontos de criação de `ComboBox`, `ListBox`, `ListView`, `TreeView`, `DataGridView`, painéis e caixas de texto.
- Integridade do ZIP verificada após empacotamento.
- Compilação .NET Framework 4.8 e teste visual em Windows 7/10 ainda precisam ser confirmados no Visual Studio e nas máquinas de destino.
