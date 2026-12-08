# Testes — v1.13.30

1. Compilar Master e Cliente no Visual Studio com o mesmo framework-alvo do projeto.
2. Atualizar Cliente e Serviço no PC12 pelo mecanismo de atualização que também atualize o Serviço Administrativo.
3. Confirmar que `LabComandosAdmin` está em execução.
4. Tentar novamente a desinstalação silenciosa do CPUID CPU-Z.
5. Se houver recusa, executar `icacls "C:\Program Files\CPUID\CPU-Z\unins000.exe"` e enviar a saída completa.
6. Confirmar no inventário que o CPU-Z foi removido; códigos 3010/1641 indicam reinicialização necessária.

A correção não concede permissões adicionais nem ignora ACEs efetivas. Ela apenas não considera como efetiva no objeto atual uma ACE explicitamente marcada `InheritOnly`.
