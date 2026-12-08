# LabComandos v1.13.30 — Correção de falso positivo na validação de ACL

## Causa identificada
A validação de segurança percorria as ACLs do executável e de cada diretório ancestral, mas não ignorava ACEs com `PropagationFlags.InheritOnly`. Essas entradas não concedem permissões ao objeto atual; elas existem apenas para propagar permissões a descendentes.

No diagnóstico do PC12, a raiz `C:\` apresentou `NT AUTHORITY\\Authenticated Users:(OI)(CI)(IO)(M)`. O marcador `(IO)` significa *Inherit Only*. A rotina anterior podia interpretar esse `Modify` como permissão efetiva na própria raiz e recusar o desinstalador, mesmo com `Program Files` e `CPUID` mostrando somente leitura/execução para usuários comuns.

## Alteração
`AdminService.IsWritableByStandardUsers` agora ignora regras marcadas com `PropagationFlags.InheritOnly` ao avaliar o objeto atual. As demais verificações continuam ativas: ACEs efetivas de gravação, ACLs não auditáveis, caminhos de rede, reparse points e executáveis genéricos continuam sendo recusados.

## Versões
- Master: 1.13.30.0
- Cliente/Serviço: 1.13.26.0

## Validação
A alteração foi conferida estaticamente e o ZIP foi validado. Não foi possível compilar ou executar testes Windows/.NET Framework neste ambiente. Testar primeiro em um único PC, verificando também a ACL do arquivo `unins000.exe`.
