# LabComandos v1.13.43 — correção da detecção do Windows para captura UAC

- Substituída a verificação baseada em `Environment.OSVersion` por `RtlGetVersion` (ntdll), que consulta a versão real do Windows e não depende do manifesto de compatibilidade do executável.
- A mensagem de bloqueio agora informa a versão/build realmente detectada.
- A captura continua restrita ao Windows 10 (builds anteriores a 22000); Windows 11 permanece fora desta etapa experimental.

Esta alteração corrige a identificação do sistema, mas não comprova que a captura de `Winlogon` funcionará no computador. É necessário compilar e testar em Windows 10.
