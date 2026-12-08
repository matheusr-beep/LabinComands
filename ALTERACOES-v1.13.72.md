# Alterações — LabComandos v1.13.72

## Consulta do UUID no Master
- Adicionada a opção **Ver UUID / identidade...** ao menu de contexto de cada computador (menu de três pontos na lista/cartão).
- A janela mostra nome exibido, endereço IP e UUID persistente recebido do Cliente.
- Incluído botão **Copiar UUID**, habilitado somente quando há UUID válido armazenado no cadastro.
- Quando o UUID ainda não chegou ao Master, a janela mostra um aviso em vez de apresentar um valor fictício, e orienta verificar a instalação/estado do Cliente.
- Atualizada a versão do Master para 1.13.72.0. O protocolo de rede e o formato de identidade não foram alterados.

## Compatibilidade
- Mantém compatibilidade com os Clientes 1.13.71.
- O UUID só aparece depois que o Master receber ao menos uma resposta do Cliente que contenha `ClientId`.
