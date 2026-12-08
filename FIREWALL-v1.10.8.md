# LabComandos v1.10.8 — Firewall durante instalação e reparo

## Problema corrigido

Em alguns computadores (como o PC09, 192.168.2.130) o executável portátil funcionava, mas a instalação em `Program Files (x86)` não respondia ao Master. O Windows tinha regras de **bloqueio** (`Block`) associadas ao caminho do executável instalado. Essas regras prevaleciam sobre uma regra de **permissão** (`Allow`) para a porta 45980.

## Novo comportamento da instalação

- O instalador inicial, executado com autorização administrativa, registra uma regra gerenciada de **entrada TCP 45980** associada exclusivamente ao `LabComandosCliente.exe` instalado.
- A permissão é limitada aos IPs de origem `192.168.2.0/24` e `192.168.3.0/24`, incluindo o perfil de rede **Pública**.
- O programa inspeciona regras ativas de **bloqueio de entrada** associadas **exatamente** ao caminho do Cliente instalado, usando a API do Firewall do Windows (`HNetCfg.FwPolicy2`).
- Quando encontra bloqueios, exibe uma confirmação explícita ao administrador. Somente se o administrador escolher **Sim**, desabilita essas regras específicas. Regras de outros programas, regras de outros caminhos e o Firewall em si não são modificados.
- Gera um registro de diagnóstico em `%ProgramData%\LabComandos\firewall-status.txt`.
- Se o administrador recusar ou uma política impedir a alteração, a instalação informa o risco de o Cliente continuar inacessível. O instalador não ignora silenciosamente o problema.

### Reparo de computador já instalado

Para um Cliente já instalado, **não é necessário remover o programa**:

1. Compile o Cliente v1.10.8 em **Release | x86**.
2. No Master v1.10.8, exporte um **novo kit inicial** apontando para o exe v1.10.8.
3. No computador que tem o problema, execute `REPARAR-FIREWALL.cmd` desse kit ou use o comando abaixo no CMD (na pasta do kit):

   `LabComandosCliente.exe --repair-firewall`

4. Autorize o UAC e, se for exibido um conflito **Block**, clique em **Sim** apenas após conferir o caminho mostrado.
5. No computador Master, verifique a conectividade: `Test-NetConnection <IP-do-cliente> -Port 45980`.
6. Atualize o status no Master. Não é necessário instalar um segundo Cliente para o reparo da regra.

No Cliente v1.10.8 instalado, o menu do ícone na bandeja também oferece **Diagnosticar / reparar Firewall...**.

### Atualização remota

- A rotina de atualização em segundo plano tenta renovar a regra gerenciada quando executada pelo **atualizador v1.10.8** com privilégio de sistema, mas **nunca desabilita regras de bloqueio sem autorização**.
- Clientes com o **atualizador antigo (v1.10.7)** não recebem automaticamente a lógica nova do atualizador. Se houver bloqueio de entrada, a atualização remota não consegue alcançá-los; use o reparo local uma vez.
- O pacote de atualização remota permanece assinado pela chave de atualização original do Master. Preserve essa identidade de assinatura ao migrar de versão.

## Segurança

- Não desative o Firewall do Windows nem altere o perfil inteiro da rede para Pública/Privada apenas para resolver este problema.
- As regras limitam a **origem do acesso**, mas a comunicação atual do LabComandos **não usa TLS**. Mantenha as máquinas em uma LAN administrativa controlada.
- O kit contém `client.labkey`, material sensível. Restrinja seu compartilhamento e remova cópias após a instalação.
- Bloqueios impostos por política de grupo ou software de segurança podem ser read-only; o instalador os reportará, sem tentar contornar essas políticas.
- O código usa a API COM do Windows para manter compatibilidade com Windows 7, no qual `Get-NetFirewallRule` pode não existir.
