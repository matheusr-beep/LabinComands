# LabComandos 1.13.69 — três modelos de organização

Em Configurações há uma opção independente chamada **Modelo de organização da interface**.

1. **Clássico LabComandos (padrão):** mantém cabeçalho, navegação lateral, área de trabalho e barra de comandos inferior.
2. **Navegação Superior:** transfere os módulos para uma faixa horizontal abaixo do cabeçalho; a área de trabalho ocupa toda a largura.
3. **Central de Comandos:** desloca a barra de ações para logo abaixo do cabeçalho, deixando os módulos e a área de trabalho abaixo.
4. **Painel Compacto:** substitui o menu lateral largo por uma trilha vertical de ícones, ampliando a área útil.

A escolha é salva em `%APPDATA%\LabComandos\interface-layout.txt` e aplicada após reiniciar. A paleta de cores continua independente. O modelo Clássico é o padrão quando não há preferência salva ou o valor é inválido.

Os modelos reutilizam as mesmas páginas, controles e eventos do programa; não alteram os protocolos nem as operações remotas.
\n\nAjuste adicional: no Painel Compacto, os botões laterais foram reduzidos de 52×52 para 42×42 px e os ícones de 25 para 21 px, com espaçamento vertical menor para evitar a barra de rolagem em telas menores.\n