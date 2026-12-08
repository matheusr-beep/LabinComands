# LabComandos v1.13.28 — Serviço Administrativo

## Alterações
- Serviço Windows `LabComandosAdmin`, hospedado pelo próprio executável do Cliente em modo `--admin-service` e executado como LocalSystem.
- Instalação automática do serviço durante a instalação elevada do Cliente.
- Chaves separadas por derivação HMAC: chave do Cliente (legível pelo processo da sessão) e chave administrativa (arquivo protegido por ACL para SYSTEM/Administradores). A chave original do kit não é gravada em texto puro no computador.
- Canal TCP administrativo separado na porta 45981, autenticação HMAC, validade temporal e proteção contra repetição em memória.
- O serviço aceita exclusivamente `uninstallprogram` para entradas HKLM registradas. Não aceita CMD, PowerShell, caminho arbitrário ou operação genérica.
- Execução silenciosa apenas para MSI com GUID, Inno Setup `unins*.exe` e `QuietUninstallString` do fabricante sob diretórios permitidos. Desinstaladores interativos/desconhecidos são recusados para evitar processos invisíveis em Session 0. O serviço também rejeita executáveis e pastas com permissões de gravação concedidas a usuários comuns.
- HKCU continua sendo processado pelo Cliente na sessão do usuário.
- Regra de Firewall separada para TCP 45981 nas redes já configuradas.

## Limitações e segurança
- O canal usa autenticação HMAC com chave administrativa derivada separadamente, nonce e validade temporal; não é TLS e não fornece confidencialidade do conteúdo. A solicitação contém apenas identificador de registro, não senha.
- A proteção da chave administrativa depende das ACLs NTFS do Windows. Administradores locais/SYSTEM podem acessá-la por definição. A chave original do kit não é mantida no computador; a chave do Cliente e a chave do Serviço são derivadas por contextos HMAC independentes.
- O serviço só autoriza desinstaladores silenciosos com caminhos validados; não pode garantir que todo fabricante implemente corretamente o modo silencioso.
- Serviço em Session 0 não exibe janelas no desktop do usuário.
- Não há compilação nem teste em Windows nesta execução. Compilar em Visual Studio/MSBuild com .NET Framework 4.8 e testar primeiro em uma máquina descartável antes de distribuir.

- Para clientes já instalados com a versão antiga, executar uma vez o kit novo e escolher reparo/atualização. O reparo migra a chave antiga e instala o serviço; não é necessário digitar novamente a chave se ela ainda estiver no ProgramData.

## Versões
- Master: 1.13.28.0
- Cliente: 1.13.24.0
