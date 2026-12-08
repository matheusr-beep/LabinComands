# Correção v1.13.46 — propriedade TextEncrypted

Corrigida a classe `ClientContext.RemoteInputCommand` em `Cliente/Program.cs`: adicionada a propriedade booleana `TextEncrypted`, usada pelo Master para indicar que o texto foi criptografado antes do envio.

Sem essa propriedade, o cliente não compilava (CS1061).

Versões: Master 1.13.46.0; Cliente 1.13.41.0.
