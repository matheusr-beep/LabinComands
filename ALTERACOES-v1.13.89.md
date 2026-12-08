# LabComandos 1.13.89 — Ajustes na tela de capturas e temporização

## Master 1.13.89.0
- Corrigida a referência ao namespace `System.Threading`, que faltava para `SemaphoreSlim` e causava CS0246 em `Master/Program.cs`.
- Tela de atividade reorganizada: resumo compacto acima da galeria e navegação de páginas centralizada no rodapé, com botões menores.
- A navegação deixou de ficar alinhada à direita.
- O coletor do Master passa a consultar Clientes 1.13.77.0.

## Client 1.13.77.0
- Após detectar movimentação do mouse no intervalo, aguarda 1 segundo antes de capturar a tela.
- A espera ocorre no processamento da requisição de rede, sem bloquear a interface gráfica do Client.

## Implantação
- Esta versão exige atualizar o Master e os Clients do grupo de teste para 1.13.77.0 para aplicar o novo atraso de captura.
- Manter a distribuição limitada aos 20 PCs de teste.
- Não foi possível compilar/validar o WinForms neste ambiente; testar em Windows antes de distribuir.
