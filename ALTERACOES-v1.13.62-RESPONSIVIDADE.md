# LabComandos 1.13.62.0 — Galeria e interface responsiva

Base: pacote 1.13.61.0 validado pelo usuário. O mecanismo de captura/entrada de login e UAC não foi alterado.

## Alterações
- Removido de **Ações Remotas** o botão antigo **Ver telas dos PCs** e removido o diálogo modal independente que ele abria.
- Mantida a página **Telas** no menu principal, agora com galeria redimensionável e rolagem vertical.
- Cartões da galeria menores, com miniaturas proporcionais e largura recalculada conforme a área disponível; ao mudar o tamanho da janela, os cartões se reorganizam em colunas.
- Limpeza dos cartões/imagens anteriores ao reconstruir a galeria para evitar acúmulo de controles e bitmaps.
- Na janela **Controlar este PC**, adicionado no menu superior o campo **Atualizar (s)**, de 1 a 60 segundos. Padrão: 2 segundos. O botão **Atualizar tela** continua disponível para captura manual.
- Ajustes de largura da barra lateral/cabeçalho e alturas das faixas principais conforme o tamanho da janela; títulos de seção acompanham a largura disponível.
- Versão do Master e Cliente atualizada para 1.13.62.0.

## Testes recomendados no laboratório
1. Abrir a página **Telas**, selecionar mais de 20 computadores e verificar rolagem até o último cartão.
2. Redimensionar o Master em monitor 1366×768 e em 1920×1080; confirmar reorganização da galeria sem cartões cortados.
3. Abrir **Controlar este PC**, mudar **Atualizar (s)** para 1, 2, 5 e 10; confirmar a cadência aproximada das capturas e que a interface continua respondendo.
4. Testar mouse/teclado em desktop normal, UAC e tela de login, confirmando que a regressão não afetou o fluxo validado em 1.13.61.0.
5. Alternar entre Computadores, Ações Remotas e Telas; confirmar que não existe mais o diálogo antigo de miniaturas.

## Limites desta entrega
A alteração foi feita por inspeção e edição estática do código-fonte. Este ambiente não possui MSBuild/.NET Framework targeting pack para compilar Windows Forms; portanto, a compilação e os testes visuais/reais precisam ser executados no Visual Studio em Windows.
