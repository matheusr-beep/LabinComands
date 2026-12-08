# LabComandos 1.14.2 — Impressão pelo menu do Windows

## O que mudou
- Adiciona o verbo **Imprimir** do Windows para os formatos já aceitos pela Central de Impressão.
- Ao iniciar, o Cliente registra a integração no perfil do usuário atual (HKCU), sem alterar associações padrão de aplicativos e sem exigir administrador.
- O comando do Explorer inicia um auxiliar curto do Cliente, que valida o arquivo, autentica a solicitação e envia o documento ao Master pela mesma porta TCP 45983 e pelo mesmo protocolo usado pela Central de Impressão.
- O documento entra na fila existente do Master. A aprovação continua obrigatória por padrão; a opção de impressão automática continua sendo controlada no Master.
- A opção **Solicitar impressão...** da bandeja e a Central de Impressão não foram modificadas.

## Teste recomendado
1. Atualize somente um dos 20 computadores de teste para o Cliente 1.14.2.
2. Encerre e abra novamente o Cliente para registrar o comando no perfil do usuário.
3. No Explorador de Arquivos, clique com o botão direito em um PDF ou TXT e selecione **Imprimir** (em alguns Windows, pode estar em **Mostrar mais opções > Imprimir**).
4. Confirme que aparece uma solicitação na Central de Impressão do Master, com computador e usuário.
5. Com a impressão automática desativada, confirme que o documento aguarda aprovação; aprove e verifique a impressão no computador host configurado.
6. Teste também um documento DOCX ou JPG.
7. Repita o teste da opção **Solicitar impressão...** na bandeja para confirmar que o fluxo anterior continua funcionando.

## Observações
- O registro é por usuário do Windows. Cada usuário precisa iniciar o Cliente uma vez para registrar o verbo no próprio perfil.
- O Windows pode ocultar **Imprimir** no menu compacto; confira **Mostrar mais opções**.
- Não foi alterada a branch main. A alteração está isolada em `correcao-impressao-shell`.
- A validação final depende de teste no Windows com Explorer e impressora reais.
