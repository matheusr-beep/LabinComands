# Plano de testes — LabComandos 1.13.71

**Status desta entrega:** revisão estática do fonte e integridade do ZIP realizadas. Compilação e testes em Windows ainda pendentes.

## Compilação

1. Abrir `LabComandos.sln` no Visual Studio com suporte ao .NET Framework 4.8.
2. Compilar Master e Cliente em Release / x86.
3. Confirmar AssemblyVersion e AssemblyFileVersion `1.13.71.0` nos dois executáveis.
4. Confirmar que o serviço administrativo inicia normalmente e que o Cliente abre a porta TCP 45980.

## Identidade persistente

1. Instalar o Cliente normalmente em uma máquina de homologação.
2. Confirmar a criação de `C:\ProgramData\LabComandos\client.id`.
3. Reiniciar o Cliente e confirmar que o UUID não muda.
4. Reiniciar o Windows e confirmar que o UUID não muda.
5. Atualizar o Cliente para uma compilação posterior e confirmar que o arquivo permanece.
6. Confirmar que o Master recebe e grava o UUID.
7. Em modo portátil, confirmar o fallback em `%APPDATA%\LabComandos\client.id`.

## DHCP e recuperação

1. Cadastrar um Cliente e registrar nome, apelido, grupo e posição no mapa.
2. Alterar/renovar o endereço DHCP do computador.
3. Aguardar a redescoberta automática (até 10 minutos) ou executar **Localizar computadores**.
4. Confirmar que o mesmo cadastro é atualizado para o IP novo, sem duplicação.
5. Confirmar preservação de nome, apelido, grupo e posição no mapa.
6. Confirmar que Cliente 1.13.70 sem UUID continua respondendo por IP.

## Arquivamento de 72 horas

Para evitar esperar três dias, simular em uma cópia de homologação do arquivo de cadastro uma `LastSeenAt` com mais de 72 horas:

1. Deixar o Cliente sem resposta de rede.
2. Confirmar duas verificações sem resposta.
3. Confirmar que o registro sai da lista principal e aparece em **Inativos**.
4. Confirmar que um computador com menos de 72 horas sem comunicação permanece na lista Offline.
5. Confirmar que um registro sem comunicação anterior usa a data de cadastro como referência.
6. Confirmar que o Master não arquiva um computador que responde normalmente após iniciar, mesmo se o último contato salvo for antigo.

## Reativação e remoção definitiva

1. Ligar novamente um computador arquivado com o mesmo UUID.
2. Confirmar que a redescoberta o restaura à lista principal e atualiza o IP.
3. Confirmar que grupo, apelido e mapa continuam preservados.
4. Reativar manualmente um item em **Inativos** e confirmar que ele volta à lista principal.
5. Remover definitivamente um item arquivado e confirmar que seu UUID é gravado em `master-pcs-revoked.txt`.
6. Confirmar que a redescoberta ignora o mesmo UUID removido.

## Compatibilidade e regressão

1. Abrir um `master-pcs.txt` antigo de quatro colunas.
2. Abrir um `master-pcs.txt` de cinco colunas (com LastSeenAt).
3. Confirmar que nome, grupo, apelido, IP e mapa permanecem.
4. Testar comunicação, ping, ações remotas, inventário e atualização do Cliente.
5. Testar rede cabeada e Wi-Fi com aproximadamente 50 Clientes.
6. Observar o tráfego e a duração da redescoberta automática nas faixas configuradas.

## Critérios para liberar no laboratório

- Master e Cliente compilam sem erros.
- Nenhuma duplicação ocorre quando o IP muda.
- Arquivamento só ocorre após 72 horas e duas falhas de verificação.
- Cliente que retorna com o mesmo UUID é restaurado.
- Remoção definitiva bloqueia a mesma identidade.
- Grupos, apelidos e mapa permanecem íntegros.
- Nenhuma regressão nas funções já existentes.
