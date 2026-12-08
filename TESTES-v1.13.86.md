# Roteiro de teste — LabComandos v1.13.86

1. Atualize o Master para 1.13.86.
2. Atualize somente um PC do grupo de 20 para Client 1.13.76.
3. Confirme no menu da bandeja do Client o aviso de monitoramento.
4. Deixe o mouse parado por pelo menos 60 segundos: não deve surgir arquivo novo.
5. Movimente o mouse e aguarde a próxima consulta de 30 segundos: deve surgir uma captura JPEG.
6. Confira se o nome do arquivo contém o usuário da sessão do Windows.
7. Confira se a imagem tem resolução reduzida (largura máxima 480 px).
8. Confirme a pasta `%APPDATA%\LabComandos\CapturasAtividade` no perfil do usuário que executa o Master.
9. Para testar retenção, em ambiente de teste, crie uma imagem antiga com data de modificação superior a sete dias e aguarde a rotina de limpeza (até uma hora).
10. Após validar, atualize os demais PCs do grupo de teste conforme decisão do administrador. Os outros 30 PCs não são atualizados nem consultados.

A compilação e os testes funcionais precisam ser concluídos em Windows com Visual Studio/MSBuild e .NET Framework 4.8.
