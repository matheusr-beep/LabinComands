# LabComandos 1.13.84 — modo de execução CMD

## Alterações
- Adicionado checkbox na janela Comando CMD para escolher entre executar como usuário conectado (padrão) ou em modo administrador pelo Serviço LabComandosAdmin (SYSTEM).
- O modo escolhido é usado também pelo temporizador CMD.
- A execução administrativa é autenticada localmente entre o Client e o serviço; o serviço limita o comando a 2.000 caracteres, 15 segundos e saída de 24 KB.
- A confirmação antes da execução informa o modo selecionado.
- Nenhuma alteração no mapa, bloqueio de tela ou cadastro de computadores.

## Versões
- Master: 1.13.84.0
- Client: 1.13.75.0

## Segurança e observações
- O modo administrador executa sob a conta LocalSystem, que possui privilégios superiores aos de um administrador comum. Use apenas em PCs administrados e para comandos confiáveis.
- O checkbox inicia desmarcado.
- Requer atualização do Client para 1.13.75 nos PCs que usarão o modo administrador.
- Compilação e testes funcionais no Windows ainda precisam ser realizados.
