# LabComandos v1.13.5 — Inventário e desinstalação remota

## Incluído
- Novo botão “Desinstalar programas...” na página Ações remotas.
- Inventário de programas registrados em HKLM/HKCU e nas visões de Registro 32/64 bits.
- Lista consolidada dos computadores selecionados, filtro por nome/fabricante/versão e indicação de disponibilidade do QuietUninstallString.
- Confirmação única por lote; a solicitação é enviada somente aos PCs em que a entrada correspondente foi encontrada.
- Comunicação através do protocolo HMAC existente e resultado individual por computador.
- O Cliente reabre a entrada no Registro local e aceita apenas hive/view/subchave dentro da chave padrão de desinstalação; não aceita comandos shell arbitrários enviados pelo Master.
- Usa QuietUninstallString quando registrado; caso contrário, inicia UninstallString normal e informa que pode exigir interação/UAC.
- Para desinstaladores silenciosos, aguarda até 120 segundos e relata código de saída ou necessidade de reinicialização.

## Limitações importantes
- Inventário limitado a 1200 entradas por Cliente.
- O inventário usa as chaves padrão “Uninstall”; aplicativos portáteis ou instaladores que não registram a desinstalação podem não aparecer.
- Um resultado “desinstalador iniciado” não comprova que o assistente interativo terminou nem que a remoção foi concluída.
- O processo não eleva privilégios nem contorna UAC. Quando necessário, o Windows pode solicitar credenciais/confirmação no Cliente.
- Atualize Master e Clientes para a mesma versão; Clientes antigos não reconhecem as ações novas.
- Compatibilidade de compilação e execução deve ser confirmada no Visual Studio/Windows 7 e Windows 10 antes da distribuição em massa.
