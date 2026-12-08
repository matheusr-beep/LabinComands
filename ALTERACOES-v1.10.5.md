# LabComandos v1.10.5 — Grade magnética (Snap to Grid)

Base: v1.10.4. O Cliente, a rede, os comandos CMD/arquivos e o inventário remoto não foram modificados.

## Usando a grade

1. Abra a visualização **Mapa** e clique em **Habilitar edição**.
2. Abra o menu **Grade ON · 20** ao lado de **Desfazer**. Em telas mais estreitas, ele fica no menu de overflow `»` da barra.
3. Escolha **Encaixar PCs na grade** (ligado por padrão), **Mostrar linhas da grade** (ligado por padrão) e o espaçamento de **10, 20, 40 ou 80 unidades**.
4. Use **+ PC** ou **Mover PC**. A posição de destino será aproximada do ponto de grade mais próximo.
5. Para arrastar diretamente um computador, clique nele com a edição ativada e arraste. A seleção múltipla continua disponível (Ctrl para adicionar PCs, Shift + arrastar para selecionar área). Ao mover vários PCs juntos, um PC serve como referência de encaixe e as distâncias relativas entre todos os PCs são preservadas.
6. **Alt pressionado durante o movimento** ignora temporariamente a grade, permitindo ajuste livre sem desligá-la.

## Preservação de dados

- PCs anteriormente posicionados **não são movimentados automaticamente** ao ativar ou mudar o espaçamento da grade.
- A exibição da grade é independente do encaixe: é possível ocultar as linhas e continuar encaixando, ou mostrar as linhas com o encaixe desativado.
- O tamanho e os controles de zoom dos andares continuam como antes.
- O `Ctrl+Z` continua funcionando para posicionar e mover computadores.
- As opções da grade ficam no mesmo `school-map.json`, salvo em `%APPDATA%\LabComandos`, junto à planta. As coordenadas já existentes são preservadas.
- Não há alterações no executável Cliente, no protocolo, na chave compartilhada ou na porta TCP 45980.

## Limitação

Não foi possível compilar ou executar a interface no Windows neste ambiente. Abra a solução no Visual Studio com o .NET Framework 4.8 Developer Pack e siga `TESTES-v1.10.5.md` antes de instalar em todas as máquinas.
