# LabComandos v1.12.6 — Biblioteca de comandos CMD personalizados

## Novidade

Na janela **Comando CMD**, foram adicionados dois botões:

- **Salvar comando**: grava o comando atualmente digitado com um nome definido pelo administrador.
- **Meus comandos**: abre uma biblioteca de atalhos com as opções **Novo**, **Editar**, **Excluir** e **Usar comando**.

Ao selecionar **Usar comando**, o campo CMD é preenchido, mas **nada é executado automaticamente**. Para enviar aos PCs marcados é necessário clicar em **Executar CMD** e confirmar a execução, exatamente como antes.

## Persistência

Os comandos são salvos por perfil de usuário do **Master** em:

`%APPDATA%\LabComandos\cmd-presets.txt`

O arquivo preserva caracteres especiais de CMD usando Base64 UTF-8 para armazenar cada campo (formato legível após decodificação, **não criptografado**). O salvamento usa um arquivo temporário e gera uma cópia `.bak` da versão anterior ao substituir o arquivo existente. Falhas na leitura impedem sobrescrita automática.

Os comandos salvos **não são enviados para os Clientes** até o administrador executá-los. Não grave senhas, tokens nem outros segredos em comandos salvos.

Limites: nome de até 60 caracteres, comando de até 2.000 caracteres em uma linha e máximo de 200 atalhos.

## Escopo

- Apenas o **Master** foi alterado (versão de interface 1.12.6).
- **Cliente, atualizador remoto, protocolo TCP 45980 e mapa 2D permanecem intactos**.
- Não é necessário distribuir uma atualização aos Clientes para usar a biblioteca.

## Como testar

1. Compile `Master` em **Release | x86**.
2. Selecione um PC e abra **Comando CMD**.
3. Escreva `ipconfig` e clique em **Salvar comando**. Nomeie como `Configuração de rede`.
4. Clique em **Meus comandos**, edite o texto do atalho e clique em **Usar comando**.
5. Confirme que a edição preencheu o campo sem executar nada.
6. Envie usando **Executar CMD**, confirme a seleção dos PCs e confira o resultado.
7. Feche e reabra o Master: o atalho deve continuar disponível.
8. Teste **Excluir** e a confirmação de exclusão.

## Validação

A estrutura da solução, as referências dos arquivos C#, os arquivos inalterados do Cliente e a integridade do ZIP podem ser conferidos estaticamente. **A compilação e os testes de UI devem ocorrer no Windows/Visual Studio**.
