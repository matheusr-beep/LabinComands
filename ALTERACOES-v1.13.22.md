# LabComandos v1.13.22 — Desinstalação inteligente em lote

- Revertida a modalidade de remoção forçada introduzida na v1.13.21.
- Removida a rotina que encerrava processos e apagava pastas/entradas de registro manualmente.
- Mantida a desinstalação pelo comando original registrado pelo fabricante, usando método silencioso apenas quando conhecido e compatível.
- Quando não existe método silencioso seguro, o desinstalador original é aberto na sessão do computador remoto; a mensagem deixa claro que abrir não confirma a remoção.
- Não são inventados parâmetros silenciosos para instaladores desconhecidos; nesses casos, abre-se o assistente original.
- Mantido o inventário agregado e a execução nos vários computadores selecionados: o programa é desinstalado em cada PC onde foi encontrado.
- Confirmação informa quantos computadores possuem o programa; ao final, recomenda consultar novamente o inventário.
- Nenhuma pasta, serviço, driver ou chave de registro é apagada à força. UAC e políticas do Windows não são contornados.

## Validação

ZIP validado estruturalmente. Compilação em Visual Studio não executada neste ambiente. Testar primeiro em PCs de laboratório com um aplicativo não crítico.
