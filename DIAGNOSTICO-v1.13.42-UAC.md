# v1.13.42 — Diagnóstico e tentativa de captura UAC (Windows 10)

- O cliente passa a usar a presença de `consent.exe` na mesma sessão como indício adicional de UAC.
- Se houver indício de UAC, não tenta retornar uma captura normal que poderia estar congelada; retorna o diagnóstico do Serviço Administrativo quando a captura SYSTEM falhar.
- O tempo limite da solicitação `screen` foi ampliado de 8 para 20 segundos para acomodar a inicialização do auxiliar SYSTEM.
- Master: 1.13.42.0; Cliente: 1.13.37.0.

A captura continua experimental, somente visualização, Windows 10. Não inclui controle de mouse/teclado no desktop seguro nem aprovação automática do UAC.
