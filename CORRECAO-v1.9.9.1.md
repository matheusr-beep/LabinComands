# LabComandos v1.9.9.1 — Correções de compilação

Base: LabComandos v1.9.9 (CMD e transferência de arquivos).

## Correções
- Cliente/RemoteFeatures.cs: importado System.Globalization para resolver os erros CS0103 nas linhas que usam CultureInfo.CurrentCulture.TextInfo.OEMCodePage.
- Cliente/Program.cs: tratamento de conexões aceitas despachado por ThreadPool.QueueUserWorkItem em vez de uma Task iniciada sem observação; evita o aviso CS4014 mantendo múltiplas conexões atendidas em paralelo.

A comunicação, porta TCP 45980, chave compartilhada, CMD, envio de arquivos, funções de Chrome e layout do Master não foram modificados.

## Como testar
1. No Visual Studio, abra LabComandos.sln.
2. Selecione a configuração Release.
3. Use Compilar > Recompilar Solução. Confira se não restaram erros.
4. Atualize o executável do Cliente apenas nos computadores de teste, encerrando a instância anterior pela bandeja do Windows.
5. Teste os comandos ipconfig e whoami, depois envie um pequeno arquivo .txt.
6. Confira o recebimento em Documentos\LabComandos\Recebidos.

## Validação feita
- Alterações pontuais conferidas diretamente no código-fonte.
- Estrutura do projeto e integridade do ZIP verificadas.
- Compilação e execução no Windows NÃO realizadas neste ambiente.
