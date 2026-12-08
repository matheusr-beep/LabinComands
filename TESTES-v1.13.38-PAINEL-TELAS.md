# Testes — v1.13.38

## Verificações realizadas nesta entrega
- Inspeção do ZIP de origem e edição do projeto Master.
- Conferência estática dos pontos de integração: navegação, registro da página, troca de página, temporizador, captura `screen` e abertura do controle remoto existente.
- ZIP final deve passar em `unzip -t`.

## Não executado
- Não foi possível compilar neste ambiente: não há `MSBuild`, `xbuild` ou `dotnet` disponível.
- Não foram realizados testes em computadores Windows 7/10 nem testes de rede.

## Roteiro de teste no laboratório
1. Atualizar apenas o Master para esta versão.
2. Abrir **Computadores** e selecionar 2 ou 3 PCs online.
3. Abrir **Telas** e confirmar que aparecem somente os PCs selecionados.
4. Confirmar atualização periódica das miniaturas.
5. Clicar em **Abrir controle remoto** em um cartão e verificar o controle já existente.
6. Voltar a Computadores, mudar a seleção e retornar a Telas; confirmar que a galeria acompanha a nova seleção.
7. Fechar a página e confirmar que a captura periódica para.
8. Repetir em Windows 7 e Windows 10.
