# Testes — v1.13.32

1. Compilar Master e Cliente em .NET Framework 4.8.
2. Atualizar Cliente/Serviço no PC12 e reiniciar o serviço `LabComandosAdmin`.
3. Confirmar `FileVersion` 1.13.28.0 do executável do cliente.
4. Repetir a desinstalação silenciosa do CPUID CPU-Z 2.10.
5. Confirmar que ACEs `BUILTIN\Usuários: (RX)` não provocam recusa.
6. Confirmar que concessões de criação/gravação a usuários comuns continuam bloqueadas.
7. Testar também ACL com grupo local personalizado com permissão de escrita e ACL herdada com `InheritOnly`.

A compilação e os testes funcionais não foram executados neste ambiente.
