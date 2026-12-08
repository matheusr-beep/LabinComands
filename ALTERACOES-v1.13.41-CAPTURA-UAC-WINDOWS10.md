# LabComandos v1.13.41 — captura experimental do UAC no Windows 10

## Escopo

- Master: 1.13.41.0
- Cliente: 1.13.36.0
- Windows 10 (builds anteriores a 22000).
- Windows 7 não está incluído nesta fase.

## Alterações

1. O Cliente, quando não consegue abrir o desktop de entrada ou detecta `Winlogon`, solicita uma captura pontual ao Serviço Administrativo local pela porta 45981, autenticada com o HMAC da chave do Cliente, nonce antirrepetição e aceita pelo serviço somente em conexões de loopback.
2. O Serviço Administrativo, executado como LocalSystem, duplica seu token, associa-o à sessão de console ativa e inicia o próprio executável como auxiliar em `winsta0\Winlogon`.
3. O serviço exige `consent.exe` na sessão ativa para evitar capturar telas de logon/bloqueio. O auxiliar também confirma que o desktop de entrada ativo é `Winlogon` antes de capturar. Se qualquer verificação falhar, encerra sem gerar imagem.
4. A imagem JPEG temporária é gravada sob a pasta protegida do Serviço Administrativo, lida pelo serviço, enviada ao Cliente e apagada no bloco `finally`. Não existe histórico persistente de imagens.
5. Não há envio de teclado/mouse para o desktop seguro, aprovação automática de UAC ou armazenamento de credenciais.

## Segurança e limitações

- A captura só é tentada pelo serviço local instalado e autenticada pelo segredo administrativo já provisionado.
- O auxiliar verifica SID LocalSystem e o nome `Winlogon`.
- O processo auxiliar tem timeout de 5 segundos e limite de 8 MiB para a imagem retornada.
- A implementação depende de permissões reais de `LocalSystem` na estação/desktop interativo e do comportamento de GDI no build específico do Windows 10.
- Se o Windows negar a criação do processo no desktop seguro, a captura falhará de forma fechada e o painel continuará mostrando o estado de UAC suspenso.
- Esta versão é experimental: não foi possível compilar nem executar testes Windows neste ambiente. O sucesso da captura precisa ser validado em um PC Windows 10 real.
