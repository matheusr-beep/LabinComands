# LabComandos v1.13.35 — correção CS0103

## Problema
A rotina `RunInteractiveUninstallHelper`, declarada na classe `Program`, chamava `SplitUninstallCommand` sem qualificar a classe proprietária. O método estava declarado dentro de `ClientContext`, portanto não fazia parte do escopo de `Program` e causava CS0103.

## Correção
- A chamada passou a usar `ClientContext.SplitUninstallCommand(...)`.
- O método passou de privado (acessibilidade padrão) para `internal static`, permitindo o acesso entre classes do mesmo assembly.
- As duas chamadas em `Program.cs` foram qualificadas para evitar ambiguidades.
- Master atualizado para 1.13.35.0.
- Cliente/Serviço atualizado para 1.13.31.0.

A lógica de desinstalação e as verificações de segurança não foram alteradas nesta correção.
