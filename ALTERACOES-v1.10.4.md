# LabComandos v1.10.4 — Barra compacta e zoom lateral

Esta atualização foi feita a partir da **v1.10.3**, sem reconstruir o programa ou alterar os Clientes.

## Melhorias do Mapa 2D

- Substituídas as duas faixas com rolagem horizontal por **barras de ferramentas nativas do WinForms (`ToolStrip`)**. Elas não geram barras de rolagem: quando a janela é estreita, o conteúdo excedente fica acessível pelo botão de overflow **`»`**.
- Controles de andares compactados: navegação ▲/▼, nome do piso, + Andar, Renomear, Excluir e Dimensões.
- Controles de edição compactados: Habilitar/Concluir edição, Desfazer, + Sala, Renomear sala, Excluir sala, + PC, Mover PC e Remover PC.
- **Zoom +, Zoom − e 1:1 (centralizar e restaurar)** movidos para uma **coluna vertical de 49 px na lateral direita da planta**, antes das informações do computador. Eles não ficam mais nas faixas superiores nem encobrem a planta.
- Mantidos os atalhos de zoom pela roda do mouse, o modo de edição, histórico de desfazer, coordenadas, salvamento automático, seleção em área e os nomes de PCs com linhas de ligação.
- Mantidos todos os comandos remotos: Chrome, site, CMD, arquivos, execução de programas, desligamento e reinicialização.

## Instalação

1. Faça backup do projeto anterior e de `%APPDATA%\LabComandos\school-map.json`.
2. Abra `LabComandos.sln` no Visual Studio com o .NET Framework 4.8 Developer Pack.
3. Recompile o projeto **Master** em Release.
4. Substitua apenas o `LabComandosMaster.exe`; o Cliente da v1.10.3 pode continuar instalado.

## Validação

Revisão estática realizada. Não foi possível compilar ou testar graficamente no Windows neste ambiente. Verifique em especial a exibição do menu `»` e os botões laterais com janelas pequenas ou escala de DPI de 125%/150%.
