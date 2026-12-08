# LabComandos Master v1.13.78 — Painel de Saúde

## Implementado
- Nova página **Saúde** no menu lateral do Master.
- Indicadores de computadores online, offline, inativos arquivados, falhas de comunicação/relógio/autenticação e cadastros sem UUID.
- Grade com computador, IP, estado, última comunicação, grupo e diagnóstico.
- Duplo clique em um computador abre detalhes, incluindo UUID, última verificação e falhas consecutivas.
- A tela é atualizada junto com o ciclo de atualização já existente (30 segundos) e pelo botão **Atualizar agora**.
- Os computadores arquivados após 72 horas sem comunicação aparecem como inativos; seus cadastros não são apagados.

## Compatibilidade e escopo
- Alterações somente no projeto Master.
- Cliente permanece na versão 1.13.71.
- Não altera o grupo de implantação: somente os 20 PCs de teste continuam autorizados para atualização nesta fase.
- Não cria um novo formato de armazenamento nem altera `master-pcs.txt`, `master-pcs-archived.txt` ou `school-map.json`.

## Limitações conhecidas
- O diagnóstico usa os dados que o Master já coleta; não faz varredura de antivírus, disco, CPU ou memória.
- A integração visual dos indicadores diretamente no mapa fica para uma etapa posterior, após validar este painel.
- A compilação e a interface WinForms precisam ser validadas no Windows com Visual Studio/MSBuild.
