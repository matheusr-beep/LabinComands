# LabComandos 1.13.70

## Objetivo
Melhorar a tolerância do Master a atrasos e perdas transitórias em redes locais mistas (Ethernet/Wi-Fi), sem alterar o protocolo de comandos nem quebrar clientes existentes.

## Alterações
- Aumentado o timeout de estabelecimento TCP do Cliente de 650 ms para 1.500 ms.
- Aumentado o timeout de resposta de `ping` para 5.000 ms.
- Uma falha de verificação mantém o estado anterior e sinaliza `Instável`; duas falhas consecutivas marcam o Cliente como `Offline`.
- Respostas explícitas de autenticação ou relógio continuam sendo tratadas imediatamente como problemas específicos.
- O Master registra a última resposta bem-sucedida e a persiste no cadastro local, preservando compatibilidade com arquivos de cadastro antigos (quatro colunas).
- Atualizados os metadados de versão dos assemblies para 1.13.70.

## Limitações conhecidas
- O cadastro ainda usa IP como chave. DHCP pode alterar o endereço e exigir nova descoberta/reassociação manual. A identificação persistente por dispositivo é uma etapa posterior que exige extensão compatível do protocolo e migração cuidadosa do cadastro e do mapa.
- O timeout de conexão maior pode aumentar o tempo máximo de uma varredura de descoberta; não foi alterada a concorrência da descoberta.
- A compilação precisa ser validada no Visual Studio/MSBuild com .NET Framework 4.8 em Windows. Este ambiente de trabalho não possui toolchain .NET para produzir/validar os executáveis.

## Segurança e compatibilidade
- Nenhuma autenticação foi removida ou enfraquecida.
- HMAC, nonce, timestamp e portas existentes permanecem inalterados.
- Nenhuma exclusão do Windows Defender ou mecanismo de ocultação foi adicionado.
