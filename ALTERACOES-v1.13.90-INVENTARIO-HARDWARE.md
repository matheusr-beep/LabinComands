# LabComandos 1.13.90 — Inventário geral de hardware

## Objetivo
Disponibilizar no Master uma visão centralizada do hardware dos computadores cadastrados, aproveitando a coleta WMI já existente no Cliente.

## Alterações
- Adicionado em **Ferramentas** o acesso **Abrir inventário de computadores**.
- A nova janela lista todos os computadores cadastrados, com nome, IP, estado, processador, RAM e data da última consulta.
- A ação **Atualizar inventário** consulta todos os computadores que estiverem online.
- A ação **Atualizar selecionado** permite atualizar somente o computador escolhido.
- As consultas são feitas em lotes de até quatro computadores para evitar sobrecarregar a rede ou o Master.
- Os resultados são salvos no arquivo de mapa já utilizado pelo Master (`school-map.json`), no cache de hardware existente. Assim, computadores offline continuam exibindo o último inventário recebido.
- Ao selecionar um computador, o painel de detalhes mostra o inventário completo retornado pelo Cliente: Windows, CPU, placa-mãe, módulos e total de RAM e discos físicos.
- Falhas de consulta não apagam o último inventário salvo.

## Compatibilidade e implantação
- **Master:** atualizado para 1.13.90.0.
- **Cliente:** permanece na versão 1.13.77.0; não precisa ser atualizado para esta funcionalidade, pois a ação `hardware` já existe nessa versão.
- A atualização é somente do Master. Não distribuir atualização aos Clientes nem alterar o grupo de 20 PCs de teste.

## Observações
- A coleta é somente leitura e usa WMI no Cliente.
- A consulta em lote é iniciada pelo administrador ao clicar em **Atualizar inventário**; abrir a tela não dispara consultas automaticamente.
- O inventário de programas instalados continua disponível na funcionalidade separada já existente.
- A compilação não foi executada neste ambiente, pois as ferramentas de build do .NET Framework não estão disponíveis. É necessário compilar e testar no Visual Studio antes da implantação.
