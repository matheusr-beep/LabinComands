# Validação manual no Windows — v1.10.6

- [ ] Recompilar a solução (Master e Cliente) em Release e confirmar **0 erros**.
- [ ] Iniciar o Cliente v1.10.6 na sessão de um usuário comum do Windows 7 e do Windows 10 (quando disponíveis).
- [ ] No Master, clicar em **Atualizar**: a coluna **Usuário** deve mostrar a conta da sessão.
- [ ] Testar o filtro **Pesquisar computador** informando o nome do usuário.
- [ ] Alternar entre **Lista**, **Cartões** e **Mapa**; verificar o usuário nas informações do PC.
- [ ] Iniciar o Cliente antigo em outro PC: deve continuar online, com o campo **Usuário** como `—`.
- [ ] Desligar/desconectar um PC: o usuário deve aparecer como `—`, sem exibir o nome antigo.
- [ ] Trocar a conta do Windows, reiniciando o Cliente na nova sessão; clicar em **Atualizar** e conferir a mudança.
- [ ] Validar comandos existentes: Abrir Chrome/site, CMD, arquivos, reiniciar/desligar (em máquina de teste).
- [ ] Reiniciar o Master: aguardar a atualização automática; não deve surgir nome antigo enquanto não houver nova resposta.
