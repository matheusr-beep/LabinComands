# LabComandos v1.13.73 — Mapa: ampliação visual e navegação

## Base
- Alterações feitas sobre o projeto completo v1.13.72.
- Escopo desta entrega: primeira etapa de modernização visual do mapa e melhorias de navegação. Não representa a implementação integral de todos os itens do pedido.

## Alterações
- Ao abrir o mapa, a barra inferior de comandos gerais é recolhida, liberando altura para a planta.
- Cabeçalho principal fica mais compacto enquanto o mapa está aberto.
- Navegação lateral passa a usar faixa estreita de ícones com dicas de ferramenta.
- Novo modo de tela cheia dentro da própria janela principal: esconde cabeçalho, navegação, barra inferior e rodapé, mantendo a área do mapa e suas ferramentas.
- Tecla Esc sai da tela cheia; o botão alterna entre Tela cheia e Sair da tela cheia.
- Novo comando Ajustar à tela calcula enquadramento considerando salas e computadores posicionados no andar atual.
- Zoom pela roda do mouse passa a preservar o ponto do mapa sob o cursor.
- Pan continua disponível pelo botão do meio ou direito e passa também a aceitar Espaço + botão esquerdo.
- Zoom, pan e seleção existentes são preservados ao alternar para tela cheia; o mapa não é recriado.
- Barra superior específica do mapa foi ligeiramente compactada.

## Compatibilidade e persistência
- O arquivo `school-map.json` e os modelos atuais de andares, salas e PCs foram preservados.
- Associação dos PCs pelo ClientId/UUID e fallback por IP permanecem inalterados.
- Nenhum protocolo de comunicação ou serviço do Cliente foi modificado.
- Somente o Master recebe versão 1.13.73. O Cliente permanece na versão 1.13.71, pois não houve alteração no seu código.

## Limitações desta fase
Ainda não foram implementados: objetos físicos genéricos (mesas, cadeiras, portas, janelas, impressoras etc.), painel de propriedades genérico recolhível, seleção múltipla por arrasto de objetos não-PC, agrupamento/camadas, biblioteca de objetos, desfazer/refazer completo para todos os tipos de objeto e novo sistema JSON de objetos genéricos. O editor existente continua focado em andares, salas e computadores.
