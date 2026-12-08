# LabComandos 1.14.00 — Diagnóstico de recepção UDP

## Objetivo
Identificar por que o Cliente recebe os anúncios UDP do Master na placa de rede, mas não atualiza o endereço do Master.

## Alterações
- O listener UDP do Cliente registra quando o socket é aberto em `0.0.0.0:45982` e quando ocorre falha de inicialização.
- Cada pacote recebido tem origem e tamanho registrados, sem gravar o conteúdo do anúncio nem a chave de autenticação.
- A validação agora informa a causa da rejeição: JSON inválido, campos ausentes, timestamp fora da janela, Base64 inválido ou assinatura HMAC divergente.
- Quando o anúncio é autenticado, o log registra o IP de origem e o resultado da chamada que salva o endereço do Master.
- O log é gravado em `%LOCALAPPDATA%\LabComandos\master-discovery.log`, com limite aproximado de 256 KB.
- Foi adicionado ao menu de contexto do Cliente o item **Abrir diagnóstico de descoberta...**.
- Versão do Master e Cliente atualizada para `1.14.0.0`. A lógica de envio do Master não foi alterada nesta versão.

## Como testar
1. Compile Master e Cliente em Release.
2. Atualize somente o Master e um Cliente do grupo de teste.
3. Abra o Cliente e aguarde pelo menos 15 segundos.
4. Clique com o botão direito no ícone do LabComandos Cliente, perto do relógio do Windows.
5. Escolha **Abrir diagnóstico de descoberta...**.
6. Envie o conteúdo de `master-discovery.log`.

## Interpretação esperada
- `socket UDP aberto`: o listener foi iniciado.
- `pacote UDP recebido ... rejeitado`: o pacote chegou ao aplicativo, e a mensagem informa por que a autenticação/estrutura foi recusada.
- `anúncio autenticado com sucesso`: a assinatura foi validada.
- `Endereço do Master salvo`: a descoberta e a persistência do endereço foram concluídas.

## Segurança e escopo
O log não registra segredo, chave, assinatura completa nem conteúdo JSON. Nenhuma regra de Firewall, endereço de rede, rotina de impressão ou comando remoto foi alterado. Manter o teste restrito ao Master e a um Cliente até a validação.

## Validação de build
O ZIP foi verificado quanto à integridade estrutural. Não foi possível compilar ou executar o projeto neste ambiente; a compilação deve ser feita no Visual Studio do laboratório.
