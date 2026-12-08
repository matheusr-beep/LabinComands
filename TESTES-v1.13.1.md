# Roteiro de validação — v1.13.1

## Compilação e conexão
- [ ] Abrir `LabComandos.sln` no Visual Studio.
- [ ] Compilar `Release | x86` sem erros.
- [ ] Instalar o Cliente atualizado em um único PC de teste e abrir o Master.
- [ ] Confirmar que a tela remota atualiza e que o estado de conexão é exibido.

## Mouse
- [ ] Clique esquerdo, direito e do meio.
- [ ] Arrastar uma janela e soltar fora do ponto inicial.
- [ ] Arrastar seleção de texto/arquivos dentro de um aplicativo de teste.
- [ ] Roda do mouse para cima e para baixo.
- [ ] Mover o ponteiro sem clicar.
- [ ] Iniciar arraste e tirar o foco da janela; confirmar que o botão remoto é liberado.
- [ ] Testar `Liberar mouse` em uma situação controlada.

## Teclado e janela
- [ ] Ctrl+A, Ctrl+C, Ctrl+V, Alt+Tab e Win+R.
- [ ] Enviar texto com acentos, por exemplo `ação, coração, informação`.
- [ ] Entrar e sair de tela cheia.
- [ ] Fechar a janela durante uma operação e confirmar que o Master permanece responsivo.

## Compatibilidade / implantação
- [ ] Testar resolução diferente e escala de tela do Windows.
- [ ] Testar Windows 10 e, se aplicável, Windows 7 com .NET Framework 4.8 instalado.
- [ ] Confirmar que a firewall mantém a porta de controle restrita ao Master.
- [ ] Não distribuir para todos os PCs até completar a validação.
