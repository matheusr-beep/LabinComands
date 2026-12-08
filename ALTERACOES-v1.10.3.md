# LabComandos v1.10.3 — Edição segura, desfazer e rótulos de PCs

**Base:** v1.10.2. O protocolo, o Cliente, os comandos CMD, a transferência de arquivos e o Chrome não foram alterados.

## Modo de edição

- O mapa abre em **modo visualização**. Não é possível arrastar, criar, excluir, renomear ou redimensionar itens acidentalmente.
- Na segunda linha de ferramentas do Mapa, clique **Habilitar edição**. O botão passa a dizer **Concluir edição** e destaca o modo ativo.
- Ao concluir, os botões de criação, exclusão e movimentação são desativados e as alças das salas e andares desaparecem.
- Mesmo com edição bloqueada, continuam disponíveis seleção de PCs, informações/propriedades, navegação entre andares, zoom e deslocamento do mapa.

## Desfazer

- O botão **Desfazer** fica próximo ao botão de edição e mostra a quantidade de etapas disponíveis.
- Também aceita **Ctrl+Z** com foco na planta 2D.
- Recupera até **40 alterações anteriores na sessão aberta**: criação/exclusão/renomeação de salas e andares, dimensões, posicionamento/remoção de PCs e arrastos de salas e grupos.
- Cada arrasto conta como **uma** etapa, não uma etapa por movimento do mouse.
- As posições recuperadas são salvas automaticamente em `%APPDATA%\LabComandos\school-map.json`.
- A pilha de desfazer fica somente em memória: **é reiniciada ao fechar o programa**. O mecanismo de backup `.bak` do mapa permanece inalterado.
- Desfazer não interfere em comandos remotos já executados.

## Nomes de computadores

- Os rótulos são posicionados automaticamente para não se sobrepor entre si nem cobrir os ícones dos PCs, buscando posições próximas acima, abaixo ou nas laterais.
- Uma linha discreta associa cada nome ao respectivo computador, mesmo com o rótulo deslocado.
- Os rótulos são recalculados quando se move um PC, altera o andar, usa zoom ou redimensiona a janela. **As coordenadas dos PCs não mudam** por conta do posicionamento dos nomes.
- Os nomes deslocados também podem ser clicados para selecionar seus PCs.
- Em zoom extremamente reduzido ou tela superlotada, se não houver espaço físico para todos os rótulos legíveis, o programa prioriza a ausência de sobreposição; a identificação continua disponível ao clicar ou passar o mouse sobre o PC.

## Instalação

1. Faça backup do arquivo `%APPDATA%\LabComandos\school-map.json`, se já possuir uma planta importante.
2. Abra `LabComandos.sln` no Visual Studio e recompile o projeto **Master** em Release.
3. Mantenha o **Cliente atual**: não há modificações em seus arquivos.
4. Use `TESTES-v1.10.3.md` para validar a interface no Windows.

**Validação neste ambiente:** integridade do ZIP, verificações estáticas de código e comparação dos arquivos não modificados. **Não foi possível compilar ou executar o WinForms no Windows aqui.**
