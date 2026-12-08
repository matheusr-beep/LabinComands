# LabComandos v1.13.34 — correção do fallback interativo

## Causa corrigida
- Na v1.13.33, `interactiveFallback` era inicializada como `false` e nunca recebia `true`; por isso, o fluxo continuava retornando a recusa antiga.

## Novo fluxo
- Mantém métodos silenciosos conhecidos (QuietUninstallString, MSI e Inno Setup reconhecido).
- Sem método silencioso, o Serviço Administrativo valida a entrada HKLM, o executável local e as ACLs.
- O serviço inicia um auxiliar na sessão do usuário conectado usando o token dessa sessão.
- O auxiliar relê a entrada HKLM e chama o desinstalador normal com `Verb=runas`, para o Windows exibir o UAC na sessão do usuário.
- O desinstalador gráfico não é executado como SYSTEM.
- Cancelamento do UAC e falhas de abertura são apresentados na tela do cliente.

## Segurança
- Não são aceitos caminho ou comando arbitrário enviados pelo Master.
- O auxiliar aceita somente uma identificação de entrada HKLM, relê o comando do Registro e repete a validação de caminho/ACL.
- Interpretadores e hosts genéricos continuam bloqueados.
- A elevação depende da confirmação do UAC e das políticas da máquina.

## Limitações
- O fluxo usa a sessão de console ativa. Em máquinas sem usuário conectado ou em sessões RDP sem console ativo, o fallback informa falha em vez de executar na sessão 0.
- A mensagem de sucesso do Master confirma que o auxiliar foi iniciado, não que a remoção terminou. O inventário deve ser atualizado após concluir o assistente.
