# Plano de teste — v1.13.41 captura UAC Windows 10

1. Atualizar o Cliente no PC de teste para 1.13.36.0; manter o Master em 1.13.41.0.
2. Confirmar que a captura normal continua funcionando e que o serviço `LabComandosAdmin` está em execução.
3. Abrir uma solicitação UAC que use o desktop seguro.
4. Verificar no painel Telas se a imagem muda para a tela do UAC, com status `Winlogon`.
5. Fechar o UAC e verificar retorno automático à captura normal.
6. Repetir com UAC cancelado e com solicitação de credenciais; não digitar credenciais reais durante o primeiro teste.
7. Verificar se nenhum arquivo `secure-capture-*.jpg` permanece em `%ProgramData%\LabComandos\AdminService` após a solicitação.
8. Confirmar que Windows 7 e Windows 11 não são tratados como plataformas suportadas por esta fase.

## Resultado esperado

- Com UAC seguro ativo: imagem atualizada do desktop `Winlogon`, se o Windows permitir a criação/captura do auxiliar.
- Sem UAC: o auxiliar deve recusar a captura e a imagem normal deve continuar.
- Se a captura privilegiada falhar: nenhuma aprovação ou interação automática deve ocorrer; o painel mantém o aviso de captura suspensa.
