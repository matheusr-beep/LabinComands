# Testes de aceitação — v1.10.8

**Ainda não executados em Windows nesta entrega.** Compilar no Visual Studio com .NET Framework 4.8 e verificar:

1. Abrir `LabComandos.sln`, selecionar **Release | x86** e recompilar os projetos **Cliente** e **Master** sem erro.
2. No Master, escolher **Ferramentas → Exportar kit inicial**, apontando para `Cliente\bin\Release\LabComandosCliente.exe`.
3. Conferir que o kit contém `client.labkey`, `update-public.xml`, `LabComandosCliente.exe` e `REPARAR-FIREWALL.cmd`.
4. Em um PC de teste, instalar o Cliente e conferir a regra `LabComandos - Cliente TCP 45980 (Gerenciado)` com origem restrita às duas redes.
5. **Teste de conflito:** em um PC controlado, verificar uma regra `Block` para o caminho instalado. O instalador/reparo deve perguntar antes de desabilitar e tocar somente regras do executável instalado (não criar bloqueios em máquinas de produção apenas para testar).
6. **Recusa:** escolher Não no diálogo; o instalador deve preservar bloqueios e mostrar aviso.
7. **Aceitação:** escolher Sim; o bloqueio específico deve ficar desabilitado e o Master deve conectar pela porta 45980.
8. No Master, executar `Test-NetConnection <IP> -Port 45980` e atualizar o PC. Validar com Chrome, CMD ou consulta de status.
9. Testar `REPARAR-FIREWALL.cmd` em uma instalação já existente, sem desinstalar ou trocar chaves.
10. Validar abertura do Cliente no login e atualizador agendado, incluindo reinício automático.
11. Testar instalação e reparo também em Windows 7 SP1 com .NET Framework 4.8, se esse cenário for utilizado.
12. Confirmar que o mapa 2D, status de usuário, CMD, transferência de arquivos e Chrome continuam funcionais.

Os resultados de teste acima dependem de uma máquina Windows; validações estáticas não garantem que o Firewall de cada rede aceite as regras (GPOs e ferramentas de segurança podem prevalecer).
