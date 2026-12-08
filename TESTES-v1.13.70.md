# Testes — LabComandos 1.13.70

Executar em ambiente de homologação antes de distribuir aos 50 computadores.

1. Compilar Master e Cliente em Release / x86 com .NET Framework 4.8.
2. Abrir cadastro antigo `master-pcs.txt` com quatro colunas; confirmar que nomes, grupos, apelidos e posições permanecem.
3. Verificar um Cliente cabeado: deve aparecer Online e registrar a última resposta.
4. Verificar um Cliente Wi-Fi: deve aparecer Online em condições normais.
5. Bloquear temporariamente a comunicação com um Cliente por um ciclo: estado deve aparecer Instável, sem removê-lo do cadastro.
6. Manter a falha por dois ciclos: estado deve mudar para Offline.
7. Restaurar a rede: após resposta autenticada, deve voltar a Online e zerar o contador de falhas.
8. Testar chave incorreta e relógio divergente: devem continuar aparecendo como Autenticação e Relógio, não Instável.
9. Confirmar que clientes 1.9.3.1/1.9.3.2 e Cliente 1.13.69 continuam respondendo ao ping.
10. Reiniciar Master e Cliente e confirmar persistência do horário da última resposta.
11. Testar DHCP renovando o endereço: documentar que o cadastro atual ainda exige redescoberta/reassociação se o IP mudar.
