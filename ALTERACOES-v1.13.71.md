# LabComandos 1.13.71 — Identidade persistente e arquivamento de inativos

**Base:** 1.13.70  
**Tipo:** melhoria de identificação, organização da lista e recuperação de Clientes em DHCP  
**Ambiente-alvo:** Windows / .NET Framework 4.8 / rede local Workgroup

## Resumo das alterações

### 1. Identificador persistente por computador (UUID)
- O Cliente gera um UUID na primeira inicialização em que a identidade ainda não existe.
- Nas instalações com Serviço Administrativo, o UUID é criado/garantido pelo serviço em execução como SYSTEM e armazenado em `C:\ProgramData\LabComandos\client.id`.
- O Cliente inclui o UUID nas respostas do protocolo, sem alterar as ações nem as portas existentes.
- Instalações portáteis ou sem permissão de escrita em ProgramData usam fallback em `%APPDATA%\LabComandos\client.id`.
- O Master salva o UUID junto ao cadastro do computador e o utiliza para reconhecer o mesmo Cliente quando o endereço DHCP muda.

### 2. Arquivamento automático após 72 horas
- Um computador Offline sai da lista principal depois de 72 horas desde a última comunicação bem-sucedida.
- Para cadastros que nunca responderam, a contagem usa a data de cadastro.
- A limpeza exige pelo menos duas verificações sem resposta, evitando arquivar por uma única falha de rede.
- O cadastro é movido para `master-pcs-archived.txt`; não é apagado.
- Computadores arquivados ficam disponíveis no botão **Inativos**.

### 3. Recuperação automática
- O Master faz uma redescoberta ao abrir e repete a busca a cada 10 minutos nas faixas configuradas.
- Os prefixos de descoberta são persistidos em `discovery-subnets.txt`, para que a redescoberta automática continue usando as faixas configuradas após reiniciar o Master.
- Quando encontra um UUID já cadastrado, atualiza o IP atual e restaura o registro dos Inativos, sem criar duplicata.
- Nome, apelido, grupo e identidade do computador são preservados.
- A posição do mapa passa a guardar o UUID para acompanhar a troca de IP; o cache de inventário também é transferido quando possível.
- Arquivos de mapa antigos continuam aceitos; o UUID é preenchido gradualmente quando o Cliente responde.

### 4. Administração de computadores inativos
- O botão **Inativos** abre uma janela de gerenciamento.
- **Reativar selecionado:** devolve o cadastro à lista principal, aguardando a próxima comunicação.
- **Remover definitivamente:** apaga o cadastro arquivado e grava o UUID em `master-pcs-revoked.txt`, impedindo que a mesma identidade seja cadastrada novamente pela redescoberta.
- Para registros antigos sem UUID, a remoção usa IP + nome como bloqueio de compatibilidade; essa proteção é menos forte que o bloqueio por UUID.

### 5. Migração e compatibilidade
- `master-pcs.txt` mantém compatibilidade com os formatos antigos de quatro e cinco colunas; novos campos são acrescentados ao final.
- Os dados existentes de IP, nome, grupo, apelido e última comunicação são preservados.
- `school-map.json` aceita o novo campo opcional `ClientId` sem exigir conversão manual.
- Clientes antigos sem UUID continuam funcionando por IP, mas a identificação persistente e a recuperação após troca de IP exigem Cliente 1.13.71.
- HMAC, nonce, timestamp, autenticação e portas TCP 45980/45981 não foram removidos nem alterados.

## Arquivos alterados

- `Master/Program.cs` — cadastro com UUID, arquivamento, restauração, bloqueio de identidades removidas, janela Inativos e redescoberta periódica.
- `Master/MapEditor.cs` — UUID opcional nas posições do mapa e resolução de computadores pelo identificador.
- `Master/AssemblyInfo.cs` — versão 1.13.71.0.
- `Cliente/Program.cs` — inclusão do UUID nas respostas do Cliente.
- `Cliente/ClientDeployment.cs` — persistência e recuperação do UUID.
- `Cliente/AdminService.cs` — garantia de criação do UUID pelo serviço SYSTEM.
- `Cliente/AssemblyInfo.cs` — versão 1.13.71.0.
- `Shared/Protocol.cs` — campo opcional `ClientId` na resposta.

## Dados locais novos no Master

- `%APPDATA%\LabComandos\master-pcs-archived.txt` — computadores arquivados.
- `%APPDATA%\LabComandos\master-pcs-revoked.txt` — UUIDs removidos definitivamente.
- `%APPDATA%\LabComandos\discovery-subnets.txt` — prefixos usados na descoberta automática.

## Limitações e cuidados

- A redescoberta automática percorre somente os prefixos configurados em **Configurações**. Se a faixa DHCP mudar para outra sub-rede, atualize os prefixos.
- Após o Master abrir, a primeira redescoberta ocorre logo no início; depois, o ciclo é de 10 minutos. Se o Cliente ligar com o Master já aberto, ele pode levar até esse intervalo para reaparecer quando o IP mudou.
- A identidade é criada por instalação/primeira inicialização. Não capture uma imagem/clonagem do Windows depois que o Cliente já tiver gerado `client.id`; faça a clonagem antes da primeira inicialização do Cliente ou gere uma identidade diferente em cada máquina. UUIDs duplicados causam ambiguidade.
- O UUID é um identificador, não uma credencial secreta. A autenticação existente continua sendo a chave compartilhada/HMAC.
- Clientes portáteis ou sem o Serviço Administrativo podem usar fallback por usuário (`%APPDATA%`); para identidade realmente por máquina, use a instalação normal do Cliente e mantenha o Serviço Administrativo ativo.
- A compilação dos executáveis e os testes de rede reais precisam ser executados no Windows com Visual Studio/MSBuild e .NET Framework 4.8.
