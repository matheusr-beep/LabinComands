using System;
using LabComandos;

// Testes offline da validação de autenticação e horário.
// Não altera relógio do Windows e não abre conexões de rede.
internal static class Program
{
    static int failures;
    static void Check(string title, AuthenticationResult actual, AuthenticationResult expected)
    {
        if (actual != expected)
        {
            Console.Error.WriteLine("FALHA: " + title + " — " + actual + " (esperado " + expected + ")");
            failures++;
        }
        else Console.WriteLine("OK: " + title);
    }
    static Packet Signed(long timestamp, string key)
    {
        var p = new Packet
        {
            Action = "ping", Argument = "", Nonce = Guid.NewGuid().ToString("N"), Timestamp = timestamp
        };
        p.Signature = Protocol.Sign(p, key);
        return p;
    }
    [STAThread]
    static int Main()
    {
        const string key = "chave-de-teste-com-mais-de-vinte-caracteres";
        const long now = 1800000000;
        Check("assinatura correta/hora correta", Protocol.VerifyAuthenticationAt(Signed(now,key),key,now), AuthenticationResult.Valid);
        Check("limite exato -60 s", Protocol.VerifyAuthenticationAt(Signed(now-60,key),key,now), AuthenticationResult.Valid);
        Check("limite exato +60 s", Protocol.VerifyAuthenticationAt(Signed(now+60,key),key,now), AuthenticationResult.Valid);
        Check("atraso de 61 s", Protocol.VerifyAuthenticationAt(Signed(now-61,key),key,now), AuthenticationResult.ClockSkew);
        Check("adianto de 61 s", Protocol.VerifyAuthenticationAt(Signed(now+61,key),key,now), AuthenticationResult.ClockSkew);
        Check("chave incorreta com hora ruim", Protocol.VerifyAuthenticationAt(Signed(now-300,key),"chave-diferente",now), AuthenticationResult.Invalid);
        var tampered = Signed(now,key);
        tampered.Argument="shutdown";
        Check("pacote adulterado", Protocol.VerifyAuthenticationAt(tampered,key,now), AuthenticationResult.Invalid);
        var malformed = Signed(now,key);
        malformed.Signature="***";
        Check("assinatura malformada", Protocol.VerifyAuthenticationAt(malformed,key,now), AuthenticationResult.Invalid);
        Check("pacote nulo", Protocol.VerifyAuthenticationAt(null,key,now), AuthenticationResult.Invalid);
        Console.WriteLine(failures == 0 ? "Todos os testes passaram." : failures+" falhas.");
        return failures == 0 ? 0 : 1;
    }
}
