# LabComandos v1.13.37 — validação real da desinstalação

- O serviço não presume mais que todo executável cujo nome começa com `unins` seja Inno Setup. O modo silencioso automático por switches Inno fica restrito ao padrão `unins` + dígitos + `.exe` (ex.: `unins000.exe`).
- Entradas sem `QuietUninstallString` e que não correspondem a esse padrão seguem para o assistente interativo na sessão do usuário. Isso evita executar `uninstall.exe` do iTALC com parâmetros Inno não confirmados.
- Após um desinstalador silencioso retornar código 0, o serviço aguarda 2 segundos e verifica novamente a entrada HKLM e o executável registrado. Só informa remoção confirmada se ambos não existirem.
- Se algum indicador permanecer, retorna erro explícito em vez de falso sucesso.

## Limites
A verificação é conservadora: uma chave de registro residual ou executável remanescente impede a confirmação, mesmo que o fornecedor tenha removido os componentes principais. O código 3010/1641 continua indicando reinicialização necessária, não remoção já verificada.
