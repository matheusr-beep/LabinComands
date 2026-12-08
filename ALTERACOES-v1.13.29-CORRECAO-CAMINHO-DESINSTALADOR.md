# LabComandos v1.13.29 — Correção da validação de caminho do desinstalador

## Motivo
A v1.13.28 aceitava executáveis somente em Program Files (com exceção do msiexec). Isso recusava instalações legítimas de fabricantes que usam ProgramData, diretórios próprios ou outro volume.

## Alterações
- Removida a lista fixa de diretórios Program Files como critério único.
- O serviço agora valida caminhos locais absolutos e rejeita UNC, unidades de rede e pontos de reanálise (junction/symlink).
- Verifica as ACLs do executável e de cada diretório ancestral até a raiz, recusando gravação por Users, Authenticated Users ou Everyone.
- Em caso de falha na leitura das ACLs, continua negando a operação.
- Mantém MSI pelo msiexec do Windows e mantém a exigência de método silencioso conhecido.
- Bloqueia interpretadores e utilitários genéricos (cmd, PowerShell, wscript, rundll32 etc.) como alvo direto.

## Limitações
- O serviço ainda só executa desinstalação silenciosa suportada e validada. Não força desinstaladores interativos a funcionar em Session 0.
- Alguns diretórios com ACLs permissivas continuarão sendo recusados deliberadamente.
- Esta alteração não substitui testes no Windows 7/10.
