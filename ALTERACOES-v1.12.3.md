# LabComandos Master v1.12.3 — Acabamento corporativo

Base: v1.12.2. Mudanças apenas no Master.

## Diálogos
- Cabeçalho, ícones e botões próprios com paleta grafite/ciano.
- Mensagens de aviso e erro com ícones diferenciados.
- Respostas extensas com painel rolável e botão **Copiar texto**.
- Confirmações de operações do mapa, CMD, arquivos e atualizações usando o mesmo diálogo.
- Exclusões do mapa mantêm **Cancelar** como ação padrão onde já era o padrão.
- Barra de título escura em versões compatíveis de Windows; fallback nativo preservado.

## Mapa 2D
- Grade discreta com linhas principais a cada cinco divisões.
- Preenchimento sutil e bordas mais leves nas salas, mantendo os estados de seleção.
- Barra de ferramentas com botões arredondados e painel lateral mais coeso.
- Painel de informações, zoom e rodapé técnico alinhados à identidade visual.
- Mantidos: dimensões/andares, salas, posições, rótulos, grade magnética, seleção por área, movimentação, Ctrl+Z e propriedades.

## Componentes
- Alturas de ações revisadas; largura mínima dos botões considera o texto.
- Espaçamentos revisados na barra inferior, sem mudar os comandos.
- Nenhuma mudança em Cliente/, Shared/, autenticação, porta 45980 ou atualizador remoto.

## Limitações de validação
- Verificação estática das fontes e integridade do arquivo ZIP efetuadas neste ambiente.
- Compilação WinForms e inspeção em 100%, 125% e 150% de escala precisam ser realizadas no Visual Studio/Windows.
