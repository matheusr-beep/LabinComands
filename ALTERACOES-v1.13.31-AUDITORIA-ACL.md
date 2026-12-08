# LabComandos v1.13.31 — Auditoria conservadora de ACLs para desinstalação administrativa

## Alteração
A rotina `AdminService.IsWritableByStandardUsers` foi reforçada para não depender somente dos SIDs `BUILTIN\Users`, `Authenticated Users` e `Everyone`. Agora ela examina todas as ACEs Allow aplicáveis ao objeto, incluindo permissões herdadas e grupos locais/de domínio personalizados. ACEs `InheritOnly` continuam sendo ignoradas no objeto atual.

Também verifica o proprietário do arquivo e de cada diretório ancestral. O proprietário precisa ser SYSTEM, Administradores locais ou TrustedInstaller, pois o proprietário pode alterar a DACL. Qualquer permissão de gravação/modificação concedida a um principal não confiável resulta em recusa. Se a ACL não puder ser lida, a operação também é recusada.

## Segurança e limitações
A análise é intencionalmente conservadora: uma ACE Allow de escrita para um grupo não confiável pode causar recusa mesmo que outra ACE Deny limite parte do acesso. Isso evita liberar execução privilegiada por interpretação permissiva incompleta. ACLs personalizadas devem ser verificadas no computador antes de flexibilizar qualquer regra.

A rotina ainda verifica caminho local absoluto, ausência de reparse points no executável e nos diretórios ancestrais, registro do programa em HKLM e bloqueio de hosts genéricos de comandos. Não aceita caminho ou argumentos arbitrários enviados pelo Master.

## Versões
- Master: 1.13.31.0
- Cliente/Serviço: 1.13.27.0

## Teste sugerido no PC12
1. Atualizar Cliente e Serviço Administrativo juntos.
2. Confirmar a versão do serviço em execução.
3. Repetir a desinstalação do `CPUID CPU-Z 2.10`.
4. Se houver recusa, coletar `icacls` do `unins000.exe` e confirmar o proprietário do arquivo e das pastas com `Get-Acl`.

## Validação desta entrega
Alteração revisada estaticamente e ZIP validado. Não foi possível compilar nem executar testes reais de ACL/AccessCheck do Windows neste ambiente. Testar primeiro no PC12; não distribuir em massa antes da confirmação.
