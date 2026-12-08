# LabComandos v1.11.1 — Ordenação pelos cabeçalhos

Base: v1.11.0 (rótulos personalizados no mapa). Mudança feita **somente no Master**.

## Novidades

- Na visualização **Lista**, clique em **Nome**, **Status**, **IP**, **Grupo** ou **Usuário** para ordenar.
- Clique novamente na mesma coluna para inverter a ordem.
- O cabeçalho da coluna ativa exibe uma seta de direção.
- Ordenação de nomes *natural* (`PC2` vem antes de `PC10`); IPs são comparados como endereços numéricos, não como texto.
- Ao ordenar por **Usuário**, PCs sem usuário informado ficam no fim da lista.
- A preferência de ordenação fica salva em `%APPDATA%\LabComandos\list-sort.txt` e é reaplicada após abrir o programa, buscar, filtrar ou atualizar o status.
- O cabeçalho da primeira coluna continua sendo a opção **Selecionar todos**.
- A seleção fica vinculada ao IP, portanto não se perde ao reorganizar a tabela.
- As visualizações **Cartões** e **Mapa 2D**, bem como os comandos remotos, continuam disponíveis.

## Instalação

1. Abra `LabComandos.sln` no Visual Studio.
2. Escolha **Release | x86** e recompile o projeto **Master**.
3. Feche e substitua o Master anterior pelo executável gerado em `Master\bin\Release\LabComandosMaster.exe`.

O Cliente da versão **1.11.0.0** não precisa ser recompilado nem atualizado: seus fontes e o atualizador seguro não foram modificados.

## Validação

Foram realizadas verificações estáticas do código-fonte e do ZIP. **Não foi possível executar ou compilar o projeto Windows Forms neste ambiente.** Os testes de funcionamento devem ser feitos no Visual Studio/Windows; veja `TESTES-v1.11.1.md`.
