# LabComandos v1.13.33 — fallback para desinstalação interativa

## Alteração
- Mantém a desinstalação silenciosa quando há `QuietUninstallString`, MSI ou instalador Inno Setup reconhecido.
- Quando não existe método silencioso conhecido, utiliza o `UninstallString` normal e abre a interface do desinstalador na sessão de console ativa do computador cliente.
- O serviço cria o processo na sessão interativa com token administrativo SYSTEM, para que a janela não fique invisível na sessão 0.
- O Master recebe o PID e uma mensagem para concluir as etapas na tela do computador cliente. O inventário deve ser atualizado depois.

## Proteções mantidas
- Somente entradas registradas em HKLM.
- Executável obtido do registro; não recebe caminho ou comando arbitrário do Master.
- Caminho local, ACL e proprietário continuam sendo validados antes da execução.
- Interpretadores e hosts genéricos de comandos continuam bloqueados.
- A interface interativa só é iniciada se houver uma sessão de console ativa.

## Observação de segurança
O desinstalador interativo é iniciado como SYSTEM para ter os privilégios necessários. Por isso, a janela deve ser usada apenas para concluir a remoção do programa solicitado; não se deve abrir outros programas ou arquivos a partir dela.
