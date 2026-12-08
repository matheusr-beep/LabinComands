# LabComandos v1.13.36 — Correção de interpretação do UninstallString

## Problema
O Serviço Administrativo separava comandos sem aspas no primeiro espaço. Em caminhos como `C:\Program Files\Fabricante\uninstall.exe /remove`, isso fazia o serviço procurar `C:\Program`, retornando “Executável do desinstalador não encontrado”.

## Correção
A rotina `AdminService.Split` agora reconhece o fim do executável pela extensão `.exe` quando o comando não começa com aspas, mantendo o restante como argumentos. Comandos entre aspas continuam sendo tratados pelo fechamento das aspas. A correção mantém a validação de caminho local, ACL e bloqueio de interpretadores genéricos antes de iniciar o auxiliar interativo.

## Versões
- Master: 1.13.36.0
- Cliente/Serviço: 1.13.32.0

## Validação
Revisão estática e integridade do ZIP. Não foi possível compilar nem executar o projeto neste ambiente; validar no Visual Studio e em um PC cliente antes de distribuir ao laboratório.
