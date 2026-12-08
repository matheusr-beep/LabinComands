# LabComandos v1.13.60 — Entrada no Prompt elevado após UAC

## Alterações
- Mantém o caminho privilegiado já funcional no desktop seguro `Winlogon`.
- O cliente identifica o desktop de entrada e verifica se o processo em primeiro plano está elevado.
- Quando o desktop ativo é `Default` e o processo em primeiro plano tem token elevado, encaminha os eventos tipados de mouse, roda, teclado, combinações e texto ao Serviço Administrativo.
- O auxiliar SYSTEM é iniciado em `winsta0\Default` somente nesse cenário e revalida, dentro da sessão interativa, que o processo em primeiro plano continua elevado antes de aceitar a entrada.
- O serviço recusa destinos diferentes de `Winlogon` e `Default`; a rota `Winlogon` continua exigindo `consent.exe`.
- Diagnósticos centralizados em `%ProgramData%\LabComandos\Logs\Cliente-Servico-Entrada-UAC.log`, incluindo desktop de destino, PID em primeiro plano, elevação e códigos de recusa.
- Versões Master e Cliente: `1.13.60.0`.

## Teste sugerido
1. Atualizar Cliente e Serviço Administrativo no computador de teste.
2. Abrir o controle remoto e confirmar que mouse/teclado continuam funcionando na tela UAC.
3. Confirmar a senha e deixar o Prompt elevado aberto.
4. Tentar mover o mouse, clicar e digitar no Prompt elevado pelo Master.
5. Fechar o Prompt elevado e confirmar que o controle normal continua funcionando.
6. Se falhar, enviar o trecho completo de `Cliente-Servico-Entrada-UAC.log` do horário do teste e a mensagem exibida pelo Master.

## Segurança e limitações
- A rota SYSTEM no desktop `Default` não é geral: exige que o processo em primeiro plano seja confirmado como elevado, e essa verificação é repetida no auxiliar.
- Não aceita comandos de shell, caminhos ou execução arbitrária; somente os tipos de entrada remota já existentes.
- A verificação de elevação pode falhar em algumas configurações de ACL do Windows; nesses casos a entrada privilegiada é recusada em vez de ampliar permissões.
- Fonte preparada a partir da base v1.13.56. ZIP verificado estruturalmente. Não foi possível compilar nem executar testes Windows neste ambiente; compilar em Release/x86 no Visual Studio antes de distribuir.
