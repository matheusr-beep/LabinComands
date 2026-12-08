# LabComandos 1.13.93 — Descoberta automática do Master e seleção da impressora

## Implementado nesta etapa
- Master anuncia presença na rede local por UDP (porta 45982), com assinatura HMAC derivada da chave compartilhada.
- Clientes escutam os anúncios, validam assinatura e validade temporal e salvam o IP de origem em `ProgramData\LabComandos\master-address.txt`.
- O anúncio é renovado a cada 5 segundos, permitindo atualizar o IP após alteração DHCP ou mudança do Master para outro computador na mesma rede local.
- Regra de Firewall gerenciada para UDP 45982, limitada à sub-rede local, adicionada à configuração do Cliente.
- Master ganhou seleção do computador conectado à impressora, persistida pelo UUID do Cliente, não pelo IP. A lista pode ser atualizada e mantém visível a seleção salva mesmo quando o computador está offline.
- Versões de Assembly Master e Cliente alinhadas em 1.13.93.0.

## Limites desta etapa
- Descoberta por broadcast funciona na mesma rede/sub-rede; roteadores normalmente não encaminham broadcast entre VLANs/sub-redes.
- A seleção do computador da impressora está implementada, mas a fila de documentos, envio do arquivo, aprovação do administrador e impressão automática sem aprovação ainda não estão conectados nesta etapa.
- Nenhum computador recebeu atualização remota. O grupo de teste permanece limitado aos 20 PCs definidos pelo administrador.

## Validação
- Conferidos os arquivos de projeto para inclusão de `Shared\MasterDiscovery.cs` nos dois executáveis.
- Conferidas as referências de versão e a persistência do IP/UUID.
- Este ambiente não dispõe de MSBuild/.NET Framework 4.8 para compilar nem de Windows para testar UDP, Firewall ou interface. Compilação e teste real permanecem pendentes no Windows.
