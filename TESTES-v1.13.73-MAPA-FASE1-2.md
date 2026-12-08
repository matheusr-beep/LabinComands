# Testes — LabComandos v1.13.73

## Verificações estáticas executadas
- ZIP de origem v1.13.72 extraído e usado como base.
- Arquivos de projeto e referências existentes preservados; nenhum novo arquivo C# foi adicionado ao projeto.
- Versão do AssemblyInfo do Master atualizada para 1.13.73.0.
- Cliente mantido em 1.13.71.0, sem alterações no projeto Cliente.
- Integridade do ZIP de entrega e presença dos arquivos de documentação verificadas.
- Conferência textual de blocos/chaves e de handlers adicionados realizada.

## Testes funcionais ainda necessários no Windows
1. Abrir Computadores > Mapa e verificar a redução do cabeçalho e o recolhimento da barra inferior.
2. Confirmar que a navegação lateral mostra ícones sem cortes e dicas ao passar o mouse.
3. Entrar em Tela cheia; verificar que o mapa e suas ferramentas permanecem acessíveis.
4. Pressionar Esc e confirmar retorno ao modo normal.
5. Ajustar à tela com salas e PCs em posições distintas.
6. Usar a roda do mouse sobre um PC e confirmar que o ponto sob o cursor permanece estável durante o zoom.
7. Testar pan com botão do meio, botão direito e Espaço + botão esquerdo.
8. Alternar mapa/lista/cartões e confirmar que cabeçalho, menu, rodapé e barra de comandos voltam ao estado normal.
9. Repetir em 1366×768, 1600×900 e 1920×1080, com DPI 100%, 125% e 150%.

## Limitação de validação
Não há MSBuild, dotnet SDK ou compilador C# disponível neste ambiente. Portanto, não foi possível compilar nem executar testes de interface. Esta entrega não deve ser considerada validada em produção antes dos testes acima.
