# LabComandos 1.14.01 — Correção da persistência do endereço do Master

## Problema identificado
A pasta compartilhada `C:\ProgramData\LabComandos` é configurada pela instalação para permitir leitura e execução aos usuários comuns, sem permissão de gravação. A rotina de descoberta tentava gravar `master-address.txt` nessa pasta e descartava a exceção. Por isso, o Cliente autenticava o anúncio UDP e aparecia no Master, mas a Central de Impressão lia um endereço vazio.

## Alterações
- Mantida a pasta compartilhada e suas permissões de segurança originais.
- Adicionado armazenamento alternativo por usuário em `%AppData%\LabComandos\master-address.txt`.
- A leitura prioriza o endereço por usuário, evitando que um endereço antigo somente leitura em ProgramData prevaleça após mudança de IP por DHCP.
- A gravação valida o endereço e confirma a leitura após salvar; usa arquivo temporário e substituição para reduzir risco de arquivo incompleto.
- O diagnóstico registra sucesso/falha, endereço anunciado, endereço efetivamente lido e caminho alternativo.
- Atualizada a versão do Cliente para 1.14.1.0.

## Escopo preservado
Não foram alterados o protocolo de descoberta UDP, a autenticação HMAC, as portas de comunicação, o protocolo da Central de Impressão nem o Master.

## Teste recomendado
Instalar a versão no PC de teste, aguardar o anúncio autenticado e conferir no log `Persistência do endereço do Master: resultado=OK` e `valor lido=192.168...`. Em seguida, solicitar uma impressão.
