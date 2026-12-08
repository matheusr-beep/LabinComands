# Validação da v1.10.7 — checklist Windows

## Compilação

- [ ] Abrir LabComandos.sln no Visual Studio e compilar Master e Cliente em Release (ambos em .NET Framework 4.8).
- [ ] Conferir 0 erros e revisar avisos.
- [ ] Confirmar que `Cliente/AssemblyInfo.cs` tem a versão `1.10.7.0`.

## Master

- [ ] Verificar Ferramentas > Exportar kit inicial.
- [ ] Validar a presença dos arquivos `.exe`, `update-public.xml` e `client.labkey`.
- [ ] Fazer backup criptografado da identidade e restaurá-lo em um perfil Windows de teste sem chave anterior.
- [ ] Confirmar que mapa, grade, Chrome, CMD e transferência continuam funcionando.

## Instalação em UM computador de teste

- [ ] Fechar Cliente antigo pela bandeja; garantir que não há outro processo usando a porta 45980.
- [ ] Clicar `LabComandosCliente.exe` do kit, confirmar UAC.
- [ ] Verificar Programas e Recursos, pasta Program Files, chave de inicialização HKLM e tarefa LabComandosUpdater no Agendador de Tarefas.
- [ ] Verificar autenticação, nome de usuário e status Online no Master.
- [ ] Conferir a versão da bandeja.
- [ ] Reiniciar o Windows e verificar que o Cliente inicia automaticamente.

## Primeira atualização remota REAL

- [ ] Modificar versão do Cliente para 1.10.7.1 em `Cliente/AssemblyInfo.cs` e recompilar em Release.
- [ ] No Master escolher o PC de teste e enviar binário novo.
- [ ] Observar confirmação AGENDADO.
- [ ] Esperar o ciclo de agendamento (aproximadamente um minuto); confirmar que o Cliente se encerra, é substituído e inicia novamente.
- [ ] Consultar versão; confirmar `1.10.7.1` e registro `OK` da última atualização.
- [ ] Repetir com dois PCs, depois com mais unidades.
- [ ] Verificar que os dados de mapa, nomes, grupos, configurações e comandos persistem.

## Testes negativos

- [ ] Enviar binário igual/antigo: cliente deve rejeitar.
- [ ] Enviar binário assinado com outra identidade Master: deve rejeitar.
- [ ] Interromper transferência: arquivo parcial não deve ser instalado.
- [ ] Enviar arquivo diferente com o manifesto assinado: hash/assinatura deve reprovar.
- [ ] Cliente portátil antigo: deve informar que precisa de instalação inicial.
- [ ] Verificar que backup `.bak` existe após atualizar e que o log last-update.txt foi salvo.
- [ ] Testar com Windows 7 SP1 com .NET 4.8, Windows 10, resoluções diferentes e usuário padrão.

## Estado de validação fornecido junto com o ZIP

Checagens estruturais do fonte e XML dos projetos efetuadas no ambiente de preparação. Não houve compilação real com MSBuild nem teste em Windows; resultados acima deverão ser preenchidos após executar o software.
