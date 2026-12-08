using System;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace LabComandos
{
    public sealed class UploadMetadata
    {
        public string RelativePath { get; set; }
        public long Length { get; set; }
        public string Sha256 { get; set; }
    }
    public sealed class ShareCopyRequest
    {
        public string Source { get; set; }
    }
    public static partial class Protocol
    {
        public const long MaxFileBytes = 200L * 1024 * 1024;
        public const long MaxBatchBytes = 1024L * 1024 * 1024;
        public const int MaxBatchFiles = 500;
        private static readonly Encoding WireEncoding = new UTF8Encoding(false);

        // Leitura de uma linha sem buffering: o byte seguinte pode ser o começo de um arquivo binário.
        public static string ReadFrameLine(Stream stream, int maxBytes)
        {
            using (var output = new MemoryStream())
            {
                while (true)
                {
                    int b = stream.ReadByte();
                    if (b < 0) {if(output.Length==0)return null;throw new EndOfStreamException("Conexão encerrada antes do fim da linha.");}
                    if (b == 10) return WireEncoding.GetString(output.ToArray()).TrimEnd('\r');
                    if (output.Length >= maxBytes) throw new InvalidDataException("Mensagem excede o tamanho permitido.");
                    output.WriteByte((byte)b);
                }
            }
        }
        public static void WriteFrameLine(Stream stream, string line)
        {
            byte[] bytes=WireEncoding.GetBytes(line + "\n");
            stream.Write(bytes,0,bytes.Length);
            stream.Flush();
        }
        public static void WriteResponse(Stream stream, Response response)
        {
            WriteFrameLine(stream,Json.Serialize(response));
        }
        public static string HashFile(string path)
        {
            using(var input=File.OpenRead(path))
            using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(input));
        }
        public static Response Upload(string ip,string fullPath,string relativePath,string key,CancellationToken token)
        {
            if (string.IsNullOrWhiteSpace(relativePath)) throw new ArgumentException("Destino inválido.");
            long length = new FileInfo(fullPath).Length;
            if(length > MaxFileBytes)throw new IOException("Arquivo ultrapassa o limite de 200 MB: " + Path.GetFileName(fullPath));
            token.ThrowIfCancellationRequested();
            var metadata=new UploadMetadata{RelativePath=relativePath,Length=length,Sha256=HashFile(fullPath)};
            var packet=Make("upload",Json.Serialize(metadata),key);
            using(var client=new TcpClient())
            {
                var connect=client.BeginConnect(ip,Port,null,null);
                try {if(!connect.AsyncWaitHandle.WaitOne(3000)){client.Close();throw new IOException("Conexão com o Cliente expirou.");}client.EndConnect(connect);}
                finally {connect.AsyncWaitHandle.Close();}
                client.ReceiveTimeout=30000;client.SendTimeout=30000;
                using(var stream=client.GetStream())
                {
                    WriteFrameLine(stream,Json.Serialize(packet));
                    var ready=Json.Deserialize<Response>(ReadFrameLine(stream,16384)??"{}");
                    if(!ready.Ok)return ready;
                    byte[] buffer=new byte[65536];
                    using(var file=File.OpenRead(fullPath))
                    {
                        long remaining=length;
                        while(remaining>0)
                        {
                            int n=file.Read(buffer,0,(int)Math.Min(buffer.Length,remaining));
                            if(n<=0)throw new EndOfStreamException("Arquivo de origem modificado durante o envio.");
                            token.ThrowIfCancellationRequested();
                            stream.Write(buffer,0,n);
                            remaining-=n;
                        }
                    }
                    stream.Flush();
                    return Json.Deserialize<Response>(ReadFrameLine(stream,16384)??"{}");
                }
            }
        }
        public static string SafeRelativePath(string relative)
        {
            if(string.IsNullOrWhiteSpace(relative) || relative.Length>210 || Path.IsPathRooted(relative))
                throw new InvalidDataException("Caminho relativo inválido.");
            string normalized=relative.Replace('/','\\');
            var parts=normalized.Split('\\');
            if(parts.Length>20)throw new InvalidDataException("Caminho muito profundo.");
            foreach(var part in parts)
                if(part.Length==0||part=="."||part==".."||part.EndsWith(".")||part.EndsWith(" ")||
                   part.IndexOfAny(Path.GetInvalidFileNameChars())>=0||part.IndexOf(':')>=0)
                    throw new InvalidDataException("Nome de pasta/arquivo inválido.");
            return string.Join(Path.DirectorySeparatorChar.ToString(),parts);
        }
        public static string DocumentsRoot()
        {
            string documents=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if(string.IsNullOrEmpty(documents))throw new IOException("Pasta Documentos do usuário não encontrada.");
            return Path.Combine(documents,"LabComandos","Recebidos");
        }
    }
}
