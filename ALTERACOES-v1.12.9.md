# LabComandos v1.12.9 — Visualização periódica das telas

- Adicionado botão **Ver telas dos PCs...** em Ações remotas.
- O Master solicita capturas autenticadas aos Clientes selecionados e exibe miniaturas em galeria.
- Atualização aproximada a cada 3 segundos; captura JPEG redimensionada para reduzir tráfego.
- A visualização é somente leitura: não transmite teclado ou mouse.
- O Cliente deve estar na sessão interativa do usuário para capturar a tela.
- A porta TCP 45980 já utilizada pelo LabComandos continua sendo usada.

## Validação

- Esta versão foi editada por inspeção de código, mas não foi compilada nem executada no Windows neste ambiente.
- Compile `LabComandos.sln` em `Release | x86` e teste primeiro com um Master e um Cliente.
- Se o Cliente executar como serviço na sessão 0, a captura pode não corresponder à tela do usuário; use a instalação normal do Cliente na sessão interativa.
- A captura pode falhar se o Windows estiver bloqueado, se não houver sessão de desktop ou por restrições do ambiente gráfico.
