# LabComandos v1.10.6 — usuário conectado

Base: v1.10.5 (Grade Magnética). Alterações no Master, no Cliente e no modelo de resposta compartilhado.

## O que mudou

- O comando autenticado `ping` agora inclui `UserName` no JSON de resposta. O campo é opcional, mantendo compatibilidade com Clientes antigos.
- O Cliente consulta o nome do usuário interativo associado à sua sessão do Windows via `WTSQuerySessionInformationW` (Windows 7/10). Se a consulta falhar, utiliza o nome do usuário que executa o Cliente; serviços executados na sessão 0 retornam vazio.
- O Master preenche a coluna **Usuário** e permite pesquisar computadores por esse nome. O nome também aparece nos cartões (quando houver espaço) e no painel de detalhes do mapa.
- O valor é atualizado na descoberta e nos pings periódicos (30 segundos). Em caso de PC offline, Cliente antigo ou sessão sem nome disponível, a interface mostra `—`.
- Por privacidade e para evitar contas desatualizadas, o nome do usuário **não** é gravado em `master-pcs.txt` nem no arquivo do mapa.
- O inventário de hardware também usa a identificação da sessão Windows.

## Compatibilidade e instalação

1. Compile **Master e Cliente** da v1.10.6 em **Release** no Visual Studio.
2. Substitua o Master e atualize o Cliente nos computadores em que deseja ver o nome de usuário. Feche o Cliente antigo antes de substituir o executável.
3. Não altere a chave compartilhada nem o cadastro de PCs. A porta TCP permanece **45980**.
4. Abra o Master e clique em **Atualizar**. A informação será renovada automaticamente a cada 30 segundos.
5. Clientes antigos continuam conectando e executando seus comandos existentes, mas sem fornecer `UserName`.

**Observação:** se o Cliente for iniciado como serviço na sessão 0, não há garantia de identificação do usuário interativo. A implementação pressupõe o Cliente de bandeja executado na sessão do usuário.

## Limites da validação

Foram realizadas inspeções estáticas do projeto e do formato ZIP. Não há MSBuild ou Visual Studio para compilar e executar a solução Windows neste ambiente. Consulte `TESTES-v1.10.6.md` e valide primeiro em um PC.
