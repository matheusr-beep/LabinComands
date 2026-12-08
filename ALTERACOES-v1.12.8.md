# LabComandos v1.12.8 — Filtro Somente Online

## O que mudou no Master

- Adicionado botão compacto **Só online** à barra superior da tela **Computadores**.
- Primeiro clique: ativa o filtro, destacando o botão e ocultando os PCs offline na **Lista** e nos **Cartões**.
- Segundo clique: desativa o filtro e volta a mostrar todos os PCs cadastrados.
- O filtro funciona simultaneamente com pesquisa, seleção de grupo e ordenação por cabeçalho.
- Atualizações automáticas de status a cada 30 segundos atualizam também a lista/cartões filtrados.
- **Nenhum PC é excluído do cadastro ou do mapa**; o mapa continua mostrando a planta integral da escola.
- Seleções antigas de PCs offline são preservadas, porém ficam fora dos comandos em lote enquanto o filtro está ativado nas visualizações Lista/Cartões.
- Ao desligar o filtro, essas seleções voltam a estar disponíveis. A barra inferior informa quantas seleções estão ocultas.
- O filtro é temporário na sessão do Master. Ao abrir o programa novamente, o padrão é mostrar todos.

## Compatibilidade

Somente `Master/Program.cs` foi modificado. Os arquivos de Cliente, Shared/protocolo e Installer continuam iguais aos da v1.12.7.
Não é necessário atualizar os Clientes para usar o filtro.

## Validação recomendada

1. Abrir **Computadores > Cartões** com PCs online e offline.
2. Clicar **Só online** e verificar que os offline desaparecem, sem serem excluídos.
3. Desativar para mostrar todos novamente.
4. Repetir em **Lista** e conferir ordenação, grupo e pesquisa.
5. Manter o filtro ligado enquanto um PC passa de online para offline e clicar em **Atualizar**.
6. Selecionar um PC offline antes de ligar o filtro; confirmar que ele não entra nas ações em lote enquanto oculto.
7. Alternar para **Mapa**: os computadores permanecem visíveis na planta, inclusive os offline.

## Testes realizados neste ambiente

- Verificação de estrutura e integridade dos arquivos do projeto.
- Comparação de integridade dos arquivos de Cliente/Shared/Installer com a versão de referência.
- Não foi possível executar o WinForms ou compilar no Windows neste ambiente; validar no Visual Studio.
