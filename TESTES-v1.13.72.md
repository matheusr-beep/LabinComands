# Plano de testes — LabComandos v1.13.72

1. Compilar a solução no Visual Studio com .NET Framework 4.8.
2. Abrir o Master e aguardar um Cliente 1.13.71 responder.
3. Abrir o menu de três pontos do PC e selecionar **Ver UUID / identidade...**.
4. Confirmar que nome e IP correspondem ao PC e que o UUID é exibido no formato GUID (ex.: `xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx`).
5. Clicar em **Copiar UUID** e colar em um editor de texto para confirmar que somente o UUID foi copiado.
6. Abrir os detalhes de um registro legado/sem UUID e confirmar que aparece a mensagem de UUID ainda não recebido e que o botão de cópia fica desabilitado.
7. Alterar o IP do Cliente (DHCP) e confirmar que o UUID permanece igual após o Master atualizar o cadastro.

## Situação da validação nesta entrega
A alteração foi verificada estaticamente no código-fonte. Não foi possível compilar nem executar testes de interface/rede neste ambiente, pois não há toolchain do Visual Studio/.NET Framework disponível.
