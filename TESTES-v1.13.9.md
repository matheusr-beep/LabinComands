# Testes recomendados

1. Compilar Master e Cliente no Visual Studio, na mesma configuração/arquitetura usada no laboratório.
2. Testar em um PC descartável um MSI (por exemplo, um aplicativo de teste instalado via MSI) e confirmar que o processo usa `/qn /norestart`.
3. Testar um programa instalado por Inno Setup e confirmar o uso de `/VERYSILENT`.
4. Testar Chrome, Office e CPUID individualmente: o método dependerá do comando que cada versão registrar; se não houver método silencioso reconhecido, o Cliente deve informar que não executou a desinstalação.
5. Atualizar o inventário após cada teste e conferir se o programa realmente desapareceu.
6. Testar PCs offline e políticas administrativas sem tentar contornar bloqueios.

A integridade do ZIP pode ser verificada localmente, mas este pacote não foi compilado nem executado em Windows neste ambiente.
