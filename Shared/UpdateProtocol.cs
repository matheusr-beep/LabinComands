using System;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace LabComandos
{
    // Signed, versioned, hash-checked update. The regular shared key authenticates
    // the request; an independently provisioned RSA public key authorizes binaries.
    public sealed class ClientUpdateManifest
    {
        public string Version { get; set; }
        public long Length { get; set; }
        public string Sha256 { get; set; }
        public string Signature { get; set; }
    }

    public static partial class Protocol
    {
        public const long MaxClientUpdateBytes = 60L * 1024 * 1024;
        public const string ClientExecutableName = "LabComandosCliente.exe";

        public static byte[] ManifestBytes(ClientUpdateManifest value)
        {
            return Encoding.UTF8.GetBytes("LabComandosClientUpdate\n" + value.Version + "\n" +
                value.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\n" + value.Sha256);
        }
        public static void SignUpdate(ClientUpdateManifest value, string privateXml)
        {
            using (var rsa = new RSACryptoServiceProvider(2048))
            {
                rsa.PersistKeyInCsp = false;
                rsa.FromXmlString(privateXml);
                value.Signature = Convert.ToBase64String(rsa.SignData(ManifestBytes(value), CryptoConfig.MapNameToOID("SHA256")));
            }
        }
        public static bool VerifyUpdateSignature(ClientUpdateManifest value, string publicXml)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.Version) || value.Version.Length > 32 ||
                value.Length <= 0 || value.Length > MaxClientUpdateBytes ||
                string.IsNullOrWhiteSpace(value.Sha256) || string.IsNullOrWhiteSpace(value.Signature)) return false;
            try
            {
                using (var rsa = new RSACryptoServiceProvider(2048))
                {
                    rsa.PersistKeyInCsp = false;
                    rsa.FromXmlString(publicXml);
                    return rsa.VerifyData(ManifestBytes(value), CryptoConfig.MapNameToOID("SHA256"),
                        Convert.FromBase64String(value.Signature));
                }
            }
            catch (Exception) { return false; }
        }
        public static Response SendClientUpdate(string ip, string fullPath, ClientUpdateManifest manifest,
            string sharedKey, CancellationToken cancel)
        {
            if (new FileInfo(fullPath).Length != manifest.Length) throw new IOException("Arquivo modificado antes do envio.");
            using (var client = new TcpClient())
            {
                var ar = client.BeginConnect(ip, Port, null, null);
                try
                {
                    if (!ar.AsyncWaitHandle.WaitOne(4000)) { client.Close(); throw new IOException("Cliente sem resposta."); }
                    client.EndConnect(ar);
                }
                finally { ar.AsyncWaitHandle.Close(); }
                client.ReceiveTimeout = 120000;
                client.SendTimeout = 120000;
                using (var stream = client.GetStream())
                {
                    WriteFrameLine(stream, Json.Serialize(Make("clientupdate", Json.Serialize(manifest), sharedKey)));
                    Response ready = Json.Deserialize<Response>(ReadFrameLine(stream, 16384) ?? "{}");
                    if (ready == null || !ready.Ok) return ready ?? new Response { Message = "Sem confirmação inicial." };
                    using (var file = File.OpenRead(fullPath))
                    {
                        byte[] buffer = new byte[65536];
                        long remaining = manifest.Length;
                        while (remaining > 0)
                        {
                            cancel.ThrowIfCancellationRequested();
                            int n = file.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining));
                            if (n <= 0) throw new EndOfStreamException("Arquivo mudou durante o envio.");
                            stream.Write(buffer, 0, n);
                            remaining -= n;
                        }
                    }
                    stream.Flush();
                    return Json.Deserialize<Response>(ReadFrameLine(stream, 16384) ?? "{}");
                }
            }
        }
    }
}
