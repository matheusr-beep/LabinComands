# LabComandos v1.11.0 — Identificação dos PCs no mapa

Base: v1.10.9 (Atualizador Seguro). A lógica de atualização remota foi mantida sem alterações.

## Master / Mapa 2D
- A janela **+ PC** agora permite escolher **Nome do PC**, **Usuário conectado** ou **Endereço IP** antes do posicionamento.
- Cada PC guarda sua própria opção no campo `LabelMode` em `%APPDATA%\LabComandos\school-map.json`.
- PCs de mapas antigos continuam mostrando o nome do PC (compatibilidade retroativa).
- Ao selecionar um PC, a opção **Rótulo no mapa** no painel lateral permite mudar seu rótulo, somente com a edição habilitada.
- A alteração integra o histórico **Desfazer (Ctrl+Z)**, o salvamento automático e o backup de mapa.
- Rótulos mantêm o sistema anterior antissobreposição e as linhas de ligação.
- Em modo Usuário, o nome é lido do inventário de status já existente: sem usuário disponível, o rótulo exibe `Usuário indisponível`. Ao mudar de login, o rótulo atualiza quando o Master atualizar o status.
- O PC continua sendo identificado internamente pelo IP: trocar o rótulo não altera o cadastro nem a comunicação.

## Cliente / Teste de atualização remota
- O código do Cliente/atualizador permanece igual à v1.10.9.
- A versão do assembly foi incrementada de `1.10.9.0` para `1.11.0.0` para permitir validar a rotina de atualização remota segura em um único PC.
- O Master mostra `v1.11.0` no título.

## Limites e segurança
- Requer que o destino já tenha o atualizador seguro v1.10.9 instalado; Clientes v1.10.7/v1.10.8 precisam primeiro do reparo administrativo v1.10.9.
- Arquivo ZIP contém CÓDIGO-FONTE. Compile Master e Cliente em Release | x86 no Visual Studio, usando o mesmo certificado/chave privada de assinatura do Master anterior.
- Esta versão não foi compilada nem executada num ambiente Windows; testar em uma única máquina antes de atualizar as demais.
