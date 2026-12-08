# Testes pendentes — LabComandos 1.13.93

1. Compilar Master e Cliente no Visual Studio com .NET Framework 4.8.
2. Instalar primeiro em um dos 20 PCs do grupo de teste.
3. Confirmar que o Cliente exibe o IP atual do Master em “Ver Master detectado...”.
4. Alterar o IP DHCP do Master ou mover o Master para outro PC na mesma sub-rede e confirmar atualização em até 5–10 segundos.
5. Reiniciar Master e Cliente e confirmar que o endereço é reaprendido automaticamente.
6. No Master, abrir Configurações, atualizar a lista e selecionar o computador que tem a impressora; confirmar que a seleção é mantida pelo UUID após mudança de IP.
7. Confirmar que a regra UDP 45982 foi criada pelo fluxo de configuração/reparo do Firewall do Cliente.

Não distribuir aos demais computadores antes da validação do grupo de 20 PCs.
