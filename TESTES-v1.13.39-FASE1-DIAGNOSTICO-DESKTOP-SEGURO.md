# Testes — v1.13.39

1. Atualizar Cliente e Master.
2. Na tela **Telas**, validar que um computador normal aparece como `Online • Default`.
3. Em computador de teste, provocar uma solicitação UAC e observar se o estado muda para `UAC / Área segura`.
4. Confirmar que, quando a consulta for negada pelo Windows, o status não afirma falsamente que o Secure Desktop foi detectado.
5. Repetir em Windows 7 e Windows 10.
6. Confirmar que, ao fechar a página Telas, a atualização periódica para, como na versão anterior.

A compilação e os testes de runtime precisam ser executados no Visual Studio/Windows; este pacote foi verificado estruturalmente, mas não compilado neste ambiente.
