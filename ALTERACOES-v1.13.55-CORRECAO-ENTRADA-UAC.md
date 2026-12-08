# LabComandos v1.13.55 — Correção e diagnóstico de entrada UAC

## Alterações
- Auxiliar UAC: consulta a resolução por `GetSystemMetrics` em vez de `Screen.PrimaryScreen`, evitando depender da inicialização do subsistema Windows Forms no processo SYSTEM/Winlogon.
- Auxiliar UAC: registra etapa, exceção completa e último erro Win32 em `Cliente-Servico-Entrada-UAC.log` quando ocorrer uma exceção interna (Código 41).
- Master/Cliente: ao receber uma recusa do auxiliar, consulta o desktop de entrada. Se o desktop já for `Default`, descarta a rota UAC e retoma imediatamente o envio normal de teclado e mouse, mesmo que `consent.exe` ainda esteja encerrando.
- Cliente: falhas de `SetCursorPos` no desktop normal agora informam erro Win32 e desktop detectado, além de registrar a ocorrência.
- Serviço: não registra o conteúdo do comando de entrada (evita gravar texto digitado nos logs).
- Master e Cliente: versão 1.13.55.0.

## Arquivos de diagnóstico
- `%ProgramData%\LabComandos\Logs\Cliente-Servico-Entrada-UAC.log`
- `%ProgramData%\LabComandos\Logs\Cliente-Entrada-Remota.log`
- `%LOCALAPPDATA%\LabComandos\Logs\Master-Entrada-UAC.log`

## Teste necessário em Windows 10
1. Atualizar Master e Cliente para 1.13.55.0 e reiniciar o serviço `LabComandosAdmin`.
2. Abrir UAC e testar movimento, clique esquerdo, clique direito e teclado.
3. Confirmar o UAC com senha e Enter; testar teclado e mouse imediatamente após voltar ao desktop normal.
4. Cancelar o UAC com Esc e repetir o teste.
5. Se houver falha, enviar as linhas novas dos três logs, especialmente `etapa=` e `win32=`.

A revisão foi estática. Este ambiente não dispõe de compilador Windows/.NET Framework nem de sessão Windows para validar a execução; não declarar a correção como testada até realizar os passos acima.
