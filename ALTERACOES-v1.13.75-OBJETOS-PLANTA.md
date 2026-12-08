# LabComandos Master v1.13.75 — Objetos físicos na planta

## Implementado
- Adicionado modelo persistente `MapObjectData`, separado dos registros de salas e computadores.
- Inclusão de mesa, cadeira, parede, porta, janela, quadro, projetor, impressora, armário e texto pelo menu `+ Objeto`.
- Posicionamento por clique na planta, com encaixe na grade quando habilitado.
- Desenho dos objetos na planta e destaque do objeto selecionado.
- Seleção e reposicionamento por arrastar; exclusão pelo botão `Excluir objeto`.
- Operações de inclusão, movimentação e exclusão integradas ao histórico existente de desfazer (Ctrl+Z) e ao salvamento automático em `school-map.json`.
- Objetos vinculados ao andar atual.
- Compatibilidade retroativa: mapas sem a propriedade `Objects` são carregados com lista vazia; salas, andares, PCs, ClientId e HardwareCache permanecem em seus campos originais.

## Limites desta etapa
- Ainda não há redimensionamento individual, painel de propriedades, seleção múltipla de objetos, agrupamento ou camadas.
- Tipos de objeto usam dimensões iniciais padronizadas; edição detalhada fica para a próxima etapa.
- Alteração exclusiva do Master. Cliente permanece na versão 1.13.71.
- Grupo de teste permanece limitado aos 20 PCs já escolhidos.
