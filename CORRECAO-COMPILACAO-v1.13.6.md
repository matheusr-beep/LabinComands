# LabComandos v1.13.6 — correção de compilação

Corrigidas duas chamadas a `UiMessage.Show` em `Master/RemoteFeatures.cs` (linhas aproximadas 489 e 492). A classe `UiMessage` não possui uma sobrecarga de três argumentos que receba `Form` como primeiro argumento; as chamadas agora usam a assinatura existente `(texto, título)`. A confirmação em lote continua usando a sobrecarga de cinco argumentos com proprietário, botões e ícone.

## Validar
1. Abrir `LabComandos.sln` no Visual Studio.
2. Selecionar `Release | x86` e compilar a solução.
3. Testar a consulta de inventário e a confirmação em um único PC de laboratório.
4. Se houver erros restantes, enviar a lista atualizada.

O pacote foi verificado estruturalmente; não foi possível compilar em Windows neste ambiente.
