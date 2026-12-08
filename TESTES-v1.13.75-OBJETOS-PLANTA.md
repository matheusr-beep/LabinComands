# Testes — LabComandos Master v1.13.75

## Verificações realizadas neste ambiente
- Revisão estática dos pontos de integração no `Master/MapEditor.cs`.
- Confirmada a inclusão do modelo serializável, normalização de mapas antigos sem `Objects`, inclusão, desenho, seleção, movimentação, exclusão, salvamento e chamada ao histórico de desfazer.
- Confirmada a atualização dos metadados/identificação visual do Master para 1.13.75.

## Não executado
- Compilação .NET Framework 4.8 e execução WinForms: este ambiente não possui `msbuild`, `dotnet` ou compilador C# instalado.
- Teste visual em Windows, teste de interação real e teste de abertura de mapas reais: pendentes.

## Roteiro recomendado no Master de teste
1. Abrir uma planta já existente e conferir andares, salas e PCs.
2. Habilitar edição e inserir cada tipo pelo menu `+ Objeto`.
3. Arrastar objetos, salvar/fechar/abrir e conferir persistência.
4. Excluir um objeto e testar Ctrl+Z.
5. Conferir que o cadastro e a conexão dos PCs continuam normais.

Não distribuir aos demais computadores antes da validação do grupo de 20 PCs.
