# LabComandos v1.10.7 — Instalação única e atualizações remotas

## Visão geral

Esta versão introduz um instalador inicial **dentro do próprio LabComandosCliente.exe** e uma rotina de atualização controlada pelo Master.

**Uma instalação inicial por computador** ainda precisa de uma conta administrativa. Depois disso, o Master pode transmitir novas versões do Cliente sem executar um instalador interativo em cada estação.

A implantação usa:

- `Program Files\LabComandos\LabComandosCliente.exe` — agente em sessão do usuário;
- `Program Files\LabComandos\LabComandosUpdater.exe` — cópia auxiliar separada para substituição de binário;
- tarefa agendada `LabComandosUpdater` (conta SYSTEM, execução a cada minuto);
- `HKLM\Software\Microsoft\Windows\CurrentVersion\Run\LabComandosCliente` — início com o Windows, no usuário conectado;
- entrada de desinstalação `LabComandos Cliente` em Programas e Recursos;
- `%ProgramData%\LabComandos\` — chave do Cliente e estado das atualizações;
- chave pública RSA de atualização fixada na primeira instalação;
- chave privada RSA guardada SOMENTE no Master, criptografada pelo DPAPI do usuário Windows.

## Preparação inicial no Master

1. Abra `LabComandos.sln` no Visual Studio com **.NET Framework 4.8 Developer Pack**.
2. Selecione **Release → Recompilar Solução** (Master e Cliente).
3. Abra o Master novo e confira a chave compartilhada da rede.
4. Acesse **Ferramentas → Exportar kit inicial**.
5. Escolha `Cliente\bin\Release\LabComandosCliente.exe` e a pasta de exportação.
6. O Master criará `LabComandos-Instalacao` com:
    - `LabComandosCliente.exe` — executável compilado;
    - `update-public.xml` — chave pública para autorizar futuros updates;
    - `client.labkey` — chave de conexão existente.
7. Acesse **Ferramentas → Backup assinatura** e salve o arquivo `.labupdkey` com senha forte, em local seguro e separado.

> **SEGURANÇA:** `client.labkey` dá acesso ao canal de administração remota. Não publique o kit em site público, email amplo ou compartilhamento aberto aos estudantes. Faça a distribuição administrativamente, por USB controlada ou compartilhamento restrito. Apague as cópias do kit após instalação.

## Uma única instalação no computador Cliente

1. Feche o **Cliente antigo** pelo ícone na bandeja, se houver.
2. Copie a pasta **inteira** `LabComandos-Instalacao` para um local temporário no PC.
3. Dê duplo clique em `LabComandosCliente.exe`.
4. Confirme a instalação e aprove a solicitação **UAC de administrador**.
5. O aplicativo copia os arquivos para `Program Files` (ou `Program Files (x86)` conforme a arquitetura do processo), registra a inicialização automática e instala a tarefa agendada de atualização.
6. Ao concluir, ele inicia o Cliente na sessão atual. A versão pode ser vista pelo ícone da bandeja.
7. Confira no Master que o PC aparece **Online**.
8. Apague o kit temporário, especialmente `client.labkey`.

**Se o usuário não possuir permissão administrativa**, o Windows pedirá credenciais de administrador. Essa elevação é necessária apenas na implantação inicial.

## Atualizar da v1.10.7 para outra versão remotamente

1. Ao criar uma versão nova do projeto, atualize o `AssemblyVersion` e o `AssemblyFileVersion` em `Cliente/AssemblyInfo.cs` — por exemplo, **1.10.7.0 → 1.10.7.1**.
2. Compile **Cliente em Release** no Visual Studio.
3. No Master, selecione um PC de teste.
4. Abra **Ferramentas → Atualizar selecionados** (ou menu `...` do PC → **Atualizar Cliente...**).
5. Selecione o `LabComandosCliente.exe` recém-compilado e confirme.
6. O Master assina a versão e envia o arquivo com autenticação e SHA-256.
7. O Cliente verifica a assinatura com a chave pública da instalação inicial. Após receber o arquivo, responde **AGENDADO**.
8. A tarefa agendada aplica a atualização em até aproximadamente um minuto, reiniciando o agente na sessão atual. A janela de atualização pode consultar a versão e o último resultado com **Consultar versões**.
9. Somente depois de validar o PC de teste, faça a atualização em lote.

**Importante:** o status **AGENDADO** indica apenas que o arquivo foi recebido e autenticado. A instalação precisa ser confirmada depois pela consulta de versão. Se a versão não mudar, confira o arquivo `%ProgramData%\LabComandos\last-update.txt` e o Agendador de Tarefas.

## Clientes antigos (até v1.10.6)

Não possuem o receptor de atualização nem o atualizador privilegiado. Portanto, **não é possível ativar a atualização remota apenas alterando o Master**. Eles precisam receber o instalador inicial da v1.10.7 uma vez.

## Identidade de atualização

- A primeira exportação de kit gera a identidade RSA exclusiva do Master.
- O Master guarda a chave privada em `%APPDATA%\LabComandos\update-signer.dpapi`, protegida pelo usuário atual do Windows.
- O kit contém somente a chave pública, nunca a privada.
- Para mudar de computador Master, use **Backup assinatura** no antigo e **Restaurar assinatura** no novo.
- Não gere outra chave de assinatura para PCs que já estão vinculados a uma identidade, pois eles rejeitarão binários assinados por chave diferente.

## Segurança e limites atuais

- O canal de comandos preexistente é autenticado por chave compartilhada, mas **não usa TLS**. Mantenha a porta TCP **45980** restrita à rede administrativa e aos administradores autorizados.
- Atualizações precisam ser assinadas pelo Master **e** corresponder ao hash SHA-256. Um arquivo alterado na rede é rejeitado.
- Somente uma versão **mais recente** é aceita; versões iguais e downgrade são recusados.
- Tamanho máximo do executável de atualização: **60 MB**.
- O processo de atualização preserva uma cópia `.bak` da versão anterior, mas **não implementa rollback automático**. Se a nova versão não iniciar, um administrador deve restaurar o backup na estação.
- O atualizador foi mantido separado do Cliente para que ele possa substituir o EXE com o agente encerrado. Alterações futuras no próprio atualizador podem exigir uma nova implantação de instalação.
- Computadores offline não recebem transferências; atualize quando estiverem online.
- O Cliente abre na sessão de usuário. Ambientes Windows com várias sessões simultâneas exigem adaptação adicional.
- No Windows 7 SP1 é necessário ter instalado .NET Framework 4.8; o Windows 7 está fora de suporte e deve ser mantido isolado por política de segurança.

## Desinstalar

Abra **Programas e Recursos → LabComandos Cliente → Desinstalar**. A remoção exige elevação de administrador; uma limpeza final do auxiliar pode ocorrer após reinicialização. O arquivo de chave e os logs locais em ProgramData são preservados para evitar perda acidental de configuração — sua remoção posterior é uma tarefa administrativa separada.
