# Testes de validação — v1.13.28

## Estado nesta entrega
- ZIP de origem validado.
- Projetos `.csproj` validados como XML.
- Referências estáticas do novo serviço verificadas.
- Compilação e execução não realizadas: este ambiente não possui MSBuild/.NET Framework/Windows Service Control Manager.

## Teste obrigatório em máquina Windows descartável
1. Abrir `LabComandos.sln` no Visual Studio com .NET Framework 4.8 Developer Pack e compilar Master e Cliente em Release.
2. Exportar o kit no Master e conferir se `client.labkey` e `update-public.xml` acompanham o executável do Cliente.
3. Em um Windows 10 de teste, instalar usando uma conta administradora. Confirmar uma única solicitação UAC.
4. Executar `sc query LabComandosAdmin`; o serviço deve estar `RUNNING` e usar `LocalSystem`.
5. Confirmar que `C:\ProgramData\LabComandos\AdminService\admin-key.dat` e `used-nonces.log` não podem ser lidos por um usuário padrão.
6. Confirmar que o Cliente responde na porta 45980 e o serviço na 45981, com as regras de Firewall restritas às redes configuradas.
7. No Master, consultar programas e desinstalar um aplicativo MSI de teste instalado em HKLM. O processo deve usar `/x {GUID} /qn /norestart` e não abrir UAC.
8. Testar um programa Inno Setup de teste instalado em Program Files; confirmar remoção silenciosa.
9. Testar um desinstalador sem modo silencioso conhecido; o serviço deve recusar a operação sem abrir janela em Session 0.
10. Testar uma entrada HKCU; deve continuar sendo processada pelo Cliente na sessão do usuário.
11. Testar assinatura inválida, nonce repetido, pacote expirado, ação diferente de `uninstallprogram` e solicitação para HKCU na porta 45981; todas devem ser recusadas.
12. Enviar uma atualização do Cliente pelo Master; confirmar que o serviço é parado antes da troca do executável e reiniciado depois.
13. Executar o reparo local a partir do kit novo em uma instalação antiga; confirmar migração única da chave antiga e instalação do serviço.
14. Desinstalar o LabComandos; confirmar remoção do serviço, regra de Firewall e chave administrativa.

## Limitações esperadas
- O serviço executa somente desinstalações silenciosas validadas de entradas HKLM. Não exibe assistentes na sessão do usuário.
- Aplicativos com desinstaladores interativos, drivers ou requisitos específicos podem exigir procedimento manual.
- A porta 45981 usa HMAC e proteção antirrepetição persistente; o protocolo não é TLS e não cifra o conteúdo. Não transmitir senhas por esse canal.
- O kit de instalação que contém `client.labkey` deve ficar em pasta/share acessível somente a administradores. Não distribuir essa chave a usuários comuns.
