# Testes sugeridos — v1.10.3

1. No Visual Studio, `Compilar > Recompilar Solução` e confirmar 0 erros.
2. Abrir Mapa e confirmar que começa com **Habilitar edição**. Tentar arrastar sala, PC e borda do andar; nada deve mover.
3. Ainda em visualização, testar zoom, seleção de PC, Propriedades e troca de andar.
4. Habilitar edição, criar sala, renomear, mover e ajustar cantos/bordas. Confirmar que salva.
5. Mover sala contendo PCs, clicar **Desfazer** e observar se sala e PCs retornam juntos.
6. Redimensionar andar pela borda ou pelo botão Tamanho do andar e clicar Desfazer.
7. Posicionar PC, usar Desfazer. Remover PC do mapa com confirmação, usar Desfazer; o cadastro do Master deve permanecer.
8. Adicionar e excluir andar; testar Desfazer para retornar ao estado anterior.
9. Colocar vários PCs lado a lado na mesma sala; verificar se os rótulos não se encavalam e se cada linha aponta ao PC certo.
10. Testar zoom e redimensionar janela. Verificar que os nomes se rearranjam sem alterar a localização real dos PCs.
11. Concluir edição, tentar arrastar objetos e confirmar que o mapa permanece bloqueado.
12. Reiniciar o Master e confirmar que a planta continua salva; a pilha de Desfazer deve começar vazia.
13. Testar abertura de Chrome, `ipconfig` via CMD e envio de arquivo para um computador de teste. Não há mudanças intencionais no Cliente.
