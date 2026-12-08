# Testes de validação — v1.10.5

1. Abrir `LabComandos.sln` no Visual Studio, **Recompilar Solução** em Release e confirmar ausência de erros.
2. Iniciar o Master e abrir **Mapa**. O controle **Grade ON · 20** deve aparecer na barra de edição (ou no overflow `»` quando estreito).
3. Habilitar edição, posicionar um PC clicando entre duas linhas da grade: deve encaixar no ponto mais próximo.
4. Arrastar individualmente o PC, verificar que salta entre pontos da grade. Segurar **Alt** e repetir: deve deslocar livremente.
5. Desligar **Encaixar PCs na grade** e arrastar: movimento livre. Ligar novamente: não modificar PCs já posicionados.
6. Ocultar e exibir linhas. Alternar 10, 20, 40, 80 unidades e conferir a distância entre os pontos.
7. Selecionar 2 ou mais PCs e arrastar o conjunto: preservar as distâncias relativas entre os PCs; o PC arrastado deve alinhar à grade.
8. Testar movimentos próximos às bordas: nenhum PC deve ultrapassar os limites do andar.
9. Acionar **Desfazer** após posicionar e mover PCs. Confirmar restauração.
10. Alternar andares e reabrir o Master: posições anteriores e configurações da grade devem permanecer salvas.
11. Testar Lista/Cartões, abrir Chrome/site, CMD e transferência. O Cliente permanece igual à v1.10.4.
12. Repetir com janela reduzida e escalas Windows de 100% e 125%, verificando acesso ao menu Grade.
