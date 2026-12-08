# LabComandos v1.10.7 — Alterações

- Implantação inicial do Cliente pelo próprio EXE, com solicitação de elevação UAC.
- Instalação em Program Files, autostart machine-wide e entrada de desinstalação.
- Atualizador separado agendado em SYSTEM, sem UAC nas atualizações seguintes.
- Transporte binário autenticado e verificação SHA-256 + assinatura RSA vinculada à identidade do Master.
- Geração, backup cifrado e restauração da identidade de assinatura do Master.
- Exportação de kit inicial com chave pública, executável e chave de autenticação.
- Atualização em lote com resultado por IP, cancelamento e consulta posterior de versão.
- Manutenção do protocolo base e da porta 45980; respostas acrescentam versão e último estado de atualização.
- Os recursos prévios de mapa 2D, grade magnética, CMD, arquivos, navegador, grupos e inventário permanecem no projeto.
- ClienteAssemblyVersion definido como 1.10.7.0. Atualizações posteriores exigem incremento manual.

**Limite:** ainda não foi realizada compilação/execução em Windows. Ver `TESTES-v1.10.7.md`.
