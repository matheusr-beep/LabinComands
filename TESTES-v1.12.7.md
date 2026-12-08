# Testes recomendados — v1.12.7

## Testes offline de HMAC

Abra `TestesRelogio/TestesRelogio.csproj` no Visual Studio e execute o projeto console.
Casos: HMAC válido, +/- 60 segundos, +/- 61 segundos, chave errada e mensagem adulterada.
Não mudam o horário do PC e não acessam a rede.

## Teste em laboratório controlado

1. Atualize Master e **um** Cliente com relógios sincronizados. Confirme 1.12.7.0 e Online.
2. Com aprovação, altere temporariamente o relógio do **Cliente de teste** em 2 minutos; não faça isso em PC de uso durante as aulas.
3. Na lista do Master, clique em Atualizar e confirme `Relógio` (amarelo) e dica de horário. Tente `ipconfig` e confirme mensagem específica, sem execução.
4. Restaure a sincronização no Cliente pelo Windows, usando CMD como administrador: `w32tm /query /status`, `net start w32time`, `w32tm /resync /force` (se um comando reclamar que o serviço já está iniciado, não é erro de sincronização).
5. Confirme que ele volta a aparecer Online e `ipconfig` funciona.
6. Com Master configurado para uma chave diferente em um ambiente de teste isolado, confirme que o erro é `Autenticação inválida` e não `Relógio`. Restaure a chave original.
7. Teste um Cliente antigo: a mensagem de autenticação continua genérica, com dica de conferir chave e horário.
8. Confirme que o atualizador seguro continua atualizando outro PC de teste sem duplicar instâncias.

Não sincronize o relógio de forma automática com o Master; use NTP/domínio configurado pela instituição.
