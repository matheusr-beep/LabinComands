# LabComandos v1.10.9 — atualizações remotas com recuperação

Base: v1.10.8. Projeto WinForms .NET Framework 4.8, Master e Cliente, solução Release | x86.

## Mudanças

- Cliente usa mutex por sessão para não abrir múltiplas instâncias disputando a porta TCP 45980.
- Atualizador exige bloqueio único; o pedido de atualização é consumido UMA ÚNICA VEZ, mesmo após falha.
- Sentinela de encerramento fica em `%ProgramData%\LabComandos\pause-for-update.flag` (pasta protegida); arquivos de upload continuam em `Updates`.
- Só a instância instalada em `Program Files (x86)\LabComandos` é aguardada e substituída. Clientes portáteis não são finalizados pelo atualizador.
- Faz cópia de backup do executável antes da troca e confere hash e assinatura RSA da atualização.
- Cliente antigo encerra graciosamente, somente depois de uma atualização aprovada. Reinício em sessão interativa pelo auxiliar, com tentativa de recuperação usando o token da sessão de console pelo processo SYSTEM.
- Confirma a nova versão por **ping autenticado** (não apenas por socket aberto). Se não responder, tenta restaurar o backup, e registra o erro.
- Registra `OK`, `FALHA_SEM_TROCA`, `RESTAURADA`, `ERRO_RECUPERACAO` ou `INSTALADA_AGUARDANDO_LOGIN` em `C:\ProgramData\LabComandos\last-update.txt`.
- Evita repetição infinita a cada minuto. Tenta atualizar o auxiliar de atualização no próximo reinício, quando necessário.
- O Master verifica a versão do próprio **auxiliar de atualização** e se recusa a enviar executáveis para auxiliares antigos (inferiores à v1.10.9).
- No kit, adicionada a ação `REPARAR-ATUALIZADOR.cmd` para migração supervisionada de Clientes já instalados na v1.10.7 ou 1.10.8, preservando chaves e mapas.

## Primeira transição — muito importante

A rotina antiga de `LabComandosUpdater.exe` **não pode ser corrigida apenas atualizando o `LabComandosCliente.exe` remotamente**. A cópia auxiliar separada continua na versão antiga, que causou o ciclo de reinicialização.

1. Compile a solução em **Release | x86**.
2. Execute o Master v1.10.9 e vá a **Ferramentas → Exportar kit inicial**, selecionando `Cliente\bin\Release\LabComandosCliente.exe`.
3. Para **um único PC de teste** já instalado na v1.10.8, copie o kit inteiro e execute `REPARAR-ATUALIZADOR.cmd` localmente. Aceite a elevação e aguarde a confirmação. O reparo troca o Cliente E o atualizador, sem apagar `client-key.txt` ou `update-public.xml`.
4. Volte ao Master, use **Consultar versões**. É necessário que **Cliente** e **Atualizador** indiquem pelo menos **1.10.9.0**.
5. Para testar atualizações futuras, compile uma versão MAIOR do Cliente, por exemplo **1.10.9.1**, alterando **ambas** as versões em `Cliente\AssemblyInfo.cs`. Confirme o comportamento primeiro em UM PC antes de distribuir em lote.
6. Os Clientes já atualizados com o novo auxiliar poderão receber versões posteriores pelo Master sem reinstalação manual.

**Não** tente enviar a v1.10.9 aos auxiliares antigos pelo modo de atualização remota. O Master bloqueia essa operação de propósito.

## Recuperação

Se houver falha, examine `C:\ProgramData\LabComandos\last-update.txt` e confira se `LabComandosCliente.exe` voltou a abrir e se responde à consulta autenticada. O arquivo `LabComandosCliente.exe.bak` permanece para eventual recuperação. O mecanismo NÃO repetirá a falha automaticamente.

Quando não houver usuário logado, o executável é instalado e reiniciará via chave `HKLM\...\Run` no próximo login; o estado ficará `INSTALADA_AGUARDANDO_LOGIN` e não é considerado confirmação de operação.

## Compatibilidade e limites

- Mantida a porta TCP 45980, a autenticação atual, Chrome, CMD, transferência, mapa 2D, inventário e grade magnética.
- O atualizador requer instalação inicial por administrador e tarefa agendada com SYSTEM; na atualização normal o usuário não precisa executar programas como administrador.
- O auxiliar instalado recebe novas versões no próximo reboot por troca protegida. Essa etapa deve ser verificada na consulta de versões.
- **Não foi possível compilar e executar Windows 7/10 neste ambiente.** São necessários testes reais e um plano de recuperação antes de habilitar atualizações em lote.
