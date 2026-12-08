using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using LabComandos;
using System.Linq;

namespace LabCliente
{
    // A aplicação Cliente já é iniciada em HKCU\Run: esta classe usa a sessão
    // e a pasta Documentos do próprio usuário conectado, sem exigir admin.
    partial class ClientContext
    {
        Response ExecuteCmd(string command)
        {
            if (string.IsNullOrWhiteSpace(command) || command.Length > 2000 || command.IndexOf('\0')>=0)
                return Fail("Digite um comando CMD com até 2.000 caracteres.");
            try
            {
                var output=new StringBuilder();
                object gate=new object();
                bool truncated=false;
                Action<string,string> append=(prefix,line)=>
                {
                    if(line==null)return;
                    lock(gate)
                    {
                        if(output.Length + line.Length + prefix.Length + 2 > 24576) {truncated=true;return;}
                        output.Append(prefix).AppendLine(line);
                    }
                };
                using(var process=new Process())
                {
                    string working=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                    if(!Directory.Exists(working))working=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    process.StartInfo=new ProcessStartInfo("cmd.exe","/d /c " + command)
                    {
                        UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,
                        RedirectStandardError=true,WorkingDirectory=working,
                        StandardOutputEncoding=Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage),
                        StandardErrorEncoding=Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage)
                    };
                    process.OutputDataReceived+=(s,e)=>append("",e.Data);
                    process.ErrorDataReceived+=(s,e)=>append("ERRO: ",e.Data);
                    process.Start();process.BeginOutputReadLine();process.BeginErrorReadLine();
                    bool finished=process.WaitForExit(15000);
                    if(!finished)
                    {
                        try{process.Kill();process.WaitForExit(2000);}catch{}
                        return Fail("CMD excedeu 15 segundos; processo encerrado.\r\n"+output.ToString());
                    }
                    process.WaitForExit(); // Aguarda finalização dos eventos de saída.
                    string result=output.ToString();
                    if(truncated)result+="\r\n[Saída truncada em 24 KB]";
                    if(result.Length==0)result="(sem saída)";
                    return new Response{Ok=process.ExitCode==0,Message="Código de saída: "+process.ExitCode+"\r\n"+result};
                }
            }
            catch(Exception ex){return Fail("Falha ao executar CMD: "+ex.Message);}
        }


        Response ExecuteCmdAsAdmin(string command)
        {
            if (string.IsNullOrWhiteSpace(command) || command.Length > 2000 || command.IndexOf('\0') >= 0)
                return Fail("Digite um comando CMD com até 2.000 caracteres.");
            try
            {
                Response response = Protocol.SendAdmin("127.0.0.1",
                    Protocol.MakeUsingClientKey("cmdadmin", command, key));
                return response ?? Fail("O Serviço Administrativo não retornou resposta ao comando.");
            }
            catch (Exception ex)
            {
                return Fail("Não foi possível executar em modo administrador. Verifique se o Serviço LabComandosAdmin está instalado e iniciado. " + ex.Message);
            }
        }

        // Upload binário autenticado: a linha JSON é lida sem pré-bufferizar os dados.
        void ReceiveUpload(Stream network,Packet packet)
        {
            string staging=null;
            try
            {
                var info=Protocol.Json.Deserialize<UploadMetadata>(packet.Argument??"");
                if(info==null||info.Length<0||info.Length>Protocol.MaxFileBytes||
                   string.IsNullOrEmpty(info.Sha256))throw new InvalidDataException("Metadados do arquivo inválidos.");
                string relative=Protocol.SafeRelativePath(info.RelativePath);
                string root=Protocol.DocumentsRoot();
                string destination=Path.GetFullPath(Path.Combine(root,relative));
                string canonicalRoot=Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
                if(!destination.StartsWith(canonicalRoot,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Destino fora da pasta permitida.");
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                staging=destination+"."+Guid.NewGuid().ToString("N")+".part";
                Protocol.WriteResponse(network,Good("READY"));
                long remaining=info.Length;
                byte[] buffer=new byte[65536];
                using(var output=new FileStream(staging,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    while(remaining>0)
                    {
                        int read=network.Read(buffer,0,(int)Math.Min(buffer.Length,remaining));
                        if(read<=0)throw new EndOfStreamException("Upload interrompido.");
                        output.Write(buffer,0,read);remaining-=read;
                    }
                }
                string digest=Protocol.HashFile(staging);
                if(!string.Equals(digest,info.Sha256,StringComparison.Ordinal))
                    throw new InvalidDataException("Falha de integridade: o arquivo recebido não corresponde ao enviado.");
                if(File.Exists(destination))File.Delete(destination);
                File.Move(staging,destination);staging=null;
                Protocol.WriteResponse(network,Good("Recebido em Documentos\\LabComandos\\Recebidos\\"+relative));
            }
            catch(Exception ex)
            {
                try{Protocol.WriteResponse(network,Fail("Falha no envio: "+ex.Message));}catch{}
            }
            finally {if(staging!=null)try{File.Delete(staging);}catch{}}
        }

        Response PrintReceivedFile(string relativePath)
        {
            try
            {
                string relative = Protocol.SafeRelativePath(relativePath);
                string root = Protocol.DocumentsRoot();
                string full = Path.GetFullPath(Path.Combine(root, relative));
                string canonical = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (!full.StartsWith(canonical, StringComparison.OrdinalIgnoreCase) || !File.Exists(full)) return Fail("Documento recebido não encontrado na pasta autorizada.");
                string ext = Path.GetExtension(full).ToLowerInvariant();
                string[] allowed = { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".rtf", ".jpg", ".jpeg", ".png" };
                if (!allowed.Contains(ext)) return Fail("Formato de documento não permitido para impressão.");
                var info = new ProcessStartInfo { FileName = full, Verb = "print", UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden };
                Process.Start(info);
                return Good("Documento encaminhado ao aplicativo associado do Windows para impressão. Confirme se a fila da impressora recebeu o trabalho.");
            }
            catch (Exception ex) { return Fail("Falha ao encaminhar documento para impressão: " + ex.Message); }
        }

        Response CopyShare(string json)
        {
            try
            {
                var request=Protocol.Json.Deserialize<ShareCopyRequest>(json??"");
                string src=request==null?"":(request.Source??"").Trim().Trim('"');
                if(!src.StartsWith(@"\\",StringComparison.Ordinal)||src.StartsWith(@"\\?\",StringComparison.Ordinal)||
                   src.StartsWith(@"\\.\",StringComparison.Ordinal)||src.Length>1024)
                    return Fail(@"Informe uma pasta ou arquivo de rede UNC, por exemplo \\servidor\ensino\material.");
                string root=Protocol.DocumentsRoot();Directory.CreateDirectory(root);
                if(File.Exists(src))
                {
                    string name=Protocol.SafeRelativePath(Path.GetFileName(src));
                    SafeCopyFromShare(src,Path.Combine(root,name));
                    return Good("1 arquivo copiado para Documentos\\LabComandos\\Recebidos\\"+name);
                }
                if(!Directory.Exists(src))return Fail("O caminho de rede não foi encontrado, ou o usuário não possui acesso: "+src);
                string folder=Protocol.SafeRelativePath(Path.GetFileName(src.TrimEnd('\\')));
                string dest=Path.Combine(root,folder);
                int count=0;long total=0;
                foreach(string path in Directory.EnumerateFiles(src,"*",SearchOption.AllDirectories))
                {
                    count++;
                    if(count>Protocol.MaxBatchFiles)throw new IOException("Pasta contém mais de 500 arquivos.");
                    long length=new FileInfo(path).Length;
                    if(length>Protocol.MaxFileBytes||total+length>Protocol.MaxBatchBytes)
                        throw new IOException("Limite de 200 MB por arquivo / 1 GB por envio excedido.");
                    total+=length;
                    string relative=Protocol.SafeRelativePath(path.Substring(src.TrimEnd('\\').Length).TrimStart('\\'));
                    SafeCopyFromShare(path,Path.Combine(dest,relative));
                }
                return Good(count+" arquivo(s) copiado(s) da rede para Documentos\\LabComandos\\Recebidos\\"+folder);
            }
            catch(Exception ex){return Fail("Cópia da rede falhou: "+ex.Message);}
        }
        static void SafeCopyFromShare(string source,string destination)
        {
            var length=new FileInfo(source).Length;
            if(length>Protocol.MaxFileBytes)throw new IOException("Arquivo de rede maior que 200 MB.");
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            string temp=destination+"."+Guid.NewGuid().ToString("N")+".part";
            try
            {
                using(var from=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.Read))
                using(var to=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    byte[] buffer=new byte[65536];int n;
                    while((n=from.Read(buffer,0,buffer.Length))>0)to.Write(buffer,0,n);
                }
                if(File.Exists(destination))File.Delete(destination);
                File.Move(temp,destination);
            }
            finally {try{File.Delete(temp);}catch{}}
        }
    }
}
