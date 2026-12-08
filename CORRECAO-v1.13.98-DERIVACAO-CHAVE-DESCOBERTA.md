LabComandos 1.13.98 — Correção da descoberta automática do Master

Causa identificada:
- O Master assina anúncios usando Protocol.DeriveClientKey(segredo original).
- O Cliente já armazena a chave derivada em client-key.txt (tanto na importação .labkey quanto na instalação).
- A validação da 1.13.97 derivava novamente a chave armazenada no Cliente, produzindo uma chave diferente.

Correção:
- ValidateAnnouncement agora usa diretamente a chave derivada já armazenada pelo Cliente.
- Atualizadas as versões dos assemblies Master e Cliente para 1.13.98.

Validação realizada neste ambiente:
- Conferência estática do fluxo de geração/importação/armazenamento/validação da chave.
- Integridade do ZIP.
- Não foi possível compilar nem testar a comunicação em uma rede Windows neste ambiente.
