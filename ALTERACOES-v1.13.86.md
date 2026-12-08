# LabComandos v1.13.86 — Capturas de atividade com retenção de 7 dias

## Versões
- Master: 1.13.86.0
- Client: 1.13.76.0

## Funcionamento
- O Client instala um hook local de mouse e registra somente eventos de movimentação (`WM_MOUSEMOVE`). Teclado não dispara captura.
- A cada 30 segundos, o Master consulta somente Clientes online que reportaram a versão 1.13.76.0.
- O Master limita a quatro consultas simultâneas para evitar picos de CPU/rede.
- Se não houve movimento do mouse desde a última consulta, o Client responde sem imagem.
- Se houve movimento, o Client usa o mecanismo de captura já existente, reduz a imagem para largura máxima de 480 px e comprime em JPEG qualidade 30 antes do envio.
- O nome do usuário da sessão interativa é incluído no nome do arquivo.
- As capturas são salvas no Master em `%APPDATA%\LabComandos\CapturasAtividade\<Computador>\<AAAA-MM-DD>\<HHmmss_fff>_<Usuario>.jpg`.
- O Master remove imagens com mais de 7 dias, executando a limpeza no máximo uma vez por hora.
- O menu da bandeja do Client informa que há monitoramento de atividade com captura condicional a cada 30 segundos.

## Compatibilidade e escopo de atualização
- Esta alteração exige Client 1.13.76 nos computadores que participarão das capturas.
- O Master só envia a consulta `activitysnapshot` para Clientes que informaram exatamente a versão 1.13.76.0. Assim, os demais computadores não atualizados (incluindo os outros 30) não são acionados.
- Atualize primeiro somente um dos 20 PCs de teste e valide o resultado antes de atualizar os demais PCs do grupo.
- O mecanismo captura a tela principal da sessão interativa, seguindo o fluxo de captura existente do LabComandos.
- Capturas de tela podem conter dados pessoais; mantenha os usuários informados e limite o acesso à pasta de armazenamento.

## Arquivos alterados
- `Cliente/Program.cs` — hook de movimentação do mouse, ação `activitysnapshot`, compressão JPEG e aviso na bandeja.
- `Master/Program.cs` — consulta a cada 30 segundos, limitação de concorrência, gravação por computador/data/usuário e retenção de sete dias.
- `Shared/Protocol.cs` — timeout de resposta para a nova ação.
- `Master/AssemblyInfo.cs` — versão 1.13.86.0.
- `Cliente/AssemblyInfo.cs` — versão 1.13.76.0.

## Validação
- A validação estática de XML dos projetos, referências de arquivos e integridade do ZIP deve ser realizada na preparação da entrega.
- Não foi possível compilar ou executar testes reais de captura/rede neste ambiente, pois não há MSBuild, .NET SDK ou compilador C# disponível.
