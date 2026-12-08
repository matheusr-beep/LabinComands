# LabComandos v1.12.7 — Diagnóstico de horário

## Mudanças

- O Cliente valida **primeiro o HMAC** e só então verifica o relógio; a janela temporal permanece em 60 segundos.
- Se o HMAC estiver correto e o horário diferir mais que 60 s, responde `ErrorCode = CLOCK_SKEW`, informa o relógio UTC local e a diferença aproximada.
- Assinatura/chave errada permanece com `Autenticação inválida`, sem revelar o horário do Cliente.
- Master diferencia `Relógio`, `Autenticação`, `Online` e `Offline` em lista e cartões; exibe detalhes ao passar o mouse e registra primeiro diagnóstico no histórico.
- Em **Ferramentas > Diagnosticar / sincronizar horário** e no menu de cada PC há instruções para Windows 7/10, com botão de copiar comandos.
- O Cliente ganha opções na bandeja para abrir `Data e hora` do Windows e solicitar sincronização NTP local, com confirmação e UAC administrativo. O resultado é mostrado em CMD; o ajuste depende da fonte NTP disponível.
- As respostas de comandos CMD e outras ações remotas passaram a exibir orientação específica de horário.
- Versão Master: 1.12.7; versão Cliente: 1.12.7.0 para permitir envio pelo atualizador remoto seguro.

## Segurança e limites

- **Não** aumenta nem ignora a tolerância de 60 s.
- **Não** configura um novo servidor de horas, não altera relógios silenciosamente nem aceita comandos não autenticados.
- Os comandos `w32tm` exigem execução local como administrador; a comunicação remota pode estar bloqueada enquanto o relógio estiver errado.
- Clientes anteriores a 1.12.7 não conseguem distinguir erro de relógio de chave errada no protocolo; o Master mostra uma dica genérica nesses casos.
- O campo de data/hora recebido é utilizado somente como orientação visual (respostas não são assinadas separadamente); jamais ajusta o relógio do Master automaticamente.
- O executável SafeUpdater e a lógica de atualização remota **não foram alterados**.

## Compatibilidade

.NET Framework 4.8, Windows 7 SP1 e Windows 10. Mantido TCP 45980 e os formatos anteriores de mensagens; campos adicionais em `Response` são opcionais.
