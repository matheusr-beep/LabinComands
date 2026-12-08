# LabComandos v1.10.2 — dimensões individuais por andar

Base: v1.10.1 (correção do mapa 2D).

## Novidade

Cada andar agora possui **largura e altura próprias**, salvas no mesmo arquivo
`%APPDATA%\LabComandos\school-map.json`.

### Como redimensionar

1. Abra a visualização **Mapa** e escolha o andar com as setas.
2. Na barra de andares, clique em **Tamanho do andar**.
3. Informe a largura (400 a 5000 unidades) e a altura (260 a 3500 unidades).
4. Deixe **Escalar salas e PCs proporcionalmente** **desmarcado** para aumentar a
   área livre sem mudar os objetos existentes; marque para redimensionar todo
   o conteúdo ao mesmo tempo.
5. Clique em **Aplicar**.

Também é possível arrastar a borda **direita**, a borda **inferior** ou a alça
no **canto inferior direito** do mapa. O arrasto preserva o tamanho e a posição
lógica das salas e dos PCs; só ajusta o tamanho da planta. Para uma redução
que passaria por cima de uma sala ou PC, mova os elementos primeiro ou use o
redimensionamento proporcional na janela de dimensões.

O número exibido à direita da barra de andares mostra a largura e a altura
atuais. As medidas são unidades do mapa, não metros reais.

### Compatibilidade e persistência

- Mapas antigos sem essas propriedades carregam com **1000 × 620**.
- Novos andares usam inicialmente as dimensões do andar atual; podem ser
  alterados independentemente.
- As alterações são salvas automaticamente com backup `.bak`.
- **Somente o projeto Master mudou**. O Cliente, o protocolo, a porta e os
  comandos CMD, transferência e Chrome continuam exatamente como antes.

## Teste

Faça backup da pasta `%APPDATA%\LabComandos` antes de testar.
Compile o Master no Visual Studio, selecione Mapa e teste expansão por arrasto
ou pela janela, troca de andares, reinício do Master, posicionamento de novos
computadores e a opção de escala proporcional.

**Validação:** conferência estática e integridade do ZIP. Não foi possível
compilar WinForms/.NET Framework neste ambiente Linux.
