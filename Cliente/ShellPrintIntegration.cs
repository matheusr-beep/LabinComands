using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;
using LabComandos;

namespace LabCliente
{
    // Integra o verbo "Imprimir" do Explorer com a fila de aprovação do Master.
    // O processo auxiliar não inicia a bandeja nem disputa o mutex do Cliente.
    internal static class ShellPrintIntegration
    {
        private static readonly string[] Extensions = {
            ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
            ".txt", ".rtf", ".jpg", ".jpeg", ".png"
        };

        internal static void Register()
        {
            try
            {
                string command = "\"" + Application.ExecutablePath + "\" --shell-print \"%1\"";
                foreach (string extension in Extensions)
                {
                    using (RegistryKey key = Registry.CurrentUser.CreateSubKey(
                        @"Software\Classes\SystemFileAssociations\" + extension + @"\shell\print\command"))
                    {
                        if (key != null) key.SetValue(null, command, RegistryValueKind.String);
                    }
                }
            }
            catch { /* A falha de registro não pode impedir a inicialização do Cliente. */ }
        }

        internal static int Run(string filePath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(filePath))
                    throw new InvalidOperationException("Nenhum documento foi informado.");
                string fullPath = Path.GetFullPath(filePath.Trim().Trim('"'));
                if (!File.Exists(fullPath))
                    throw new FileNotFoundException("O documento selecionado não foi encontrado.", fullPath);

                string extension = Path.GetExtension(fullPath).ToLowerInvariant();
                bool allowed = false;
                foreach (string item in Extensions)
                    if (string.Equals(item, extension, StringComparison.OrdinalIgnoreCase)) { allowed = true; break; }
                if (!allowed) throw new InvalidOperationException("Formato não permitido para impressão: " + extension + ".");

                FileInfo fileInfo = new FileInfo(fullPath);
                if (fileInfo.Length <= 0 || fileInfo.Length > 50L * 1024 * 1024)
                    throw new InvalidOperationException("O documento deve ter conteúdo e até 50 MB.");

                string keyPath = ClientDeployment.IsInstalledProcess && File.Exists(ClientDeployment.CommonKey)
                    ? ClientDeployment.CommonKey
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LabComandos", "client-key.txt");
                if (!File.Exists(keyPath)) throw new InvalidOperationException("A chave do Cliente não foi encontrada.");
                string key = File.ReadAllText(keyPath, Encoding.UTF8).Trim();
                if (key.Length < 20) throw new InvalidOperationException("A chave do Cliente está inválida.");

                string master = ClientDeployment.GetLastMasterAddress();
                if (string.IsNullOrWhiteSpace(master))
                    throw new IOException("Nenhum Master foi detectado. Verifique se o Master está aberto na rede.");

                var metadata = new PrintRequestMetadata {
                    FileName = Path.GetFileName(fullPath),
                    Computer = Environment.MachineName,
                    ClientId = ClientDeployment.GetOrCreateClientIdentity(),
                    UserName = Environment.UserName,
                    Length = fileInfo.Length,
                    Sha256 = Protocol.HashFile(fullPath)
                };

                using (var tcp = new TcpClient())
                {
                    IAsyncResult connect = tcp.BeginConnect(master, 45983, null, null);
                    try
                    {
                        if (!connect.AsyncWaitHandle.WaitOne(5000))
                            throw new IOException("Tempo esgotado ao conectar com a Central de Impressão.");
                        tcp.EndConnect(connect);
                    }
                    finally { connect.AsyncWaitHandle.Close(); }

                    tcp.SendTimeout = 30000;
                    tcp.ReceiveTimeout = 120000;
                    using (NetworkStream stream = tcp.GetStream())
                    {
                        Packet packet = Protocol.MakeUsingClientKey("printrequest", Protocol.Json.Serialize(metadata), key);
                        Protocol.WriteFrameLine(stream, Protocol.Json.Serialize(packet));
                        using (FileStream input = File.OpenRead(fullPath))
                        {
                            byte[] buffer = new byte[65536];
                            int read;
                            while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                                stream.Write(buffer, 0, read);
                        }
                        stream.Flush();
                        string response = Protocol.ReadFrameLine(stream, 4096);
                        if (!string.Equals(response, "OK", StringComparison.Ordinal))
                            throw new IOException(string.IsNullOrWhiteSpace(response)
                                ? "O Master não confirmou o recebimento do documento." : response);
                    }
                }

                MessageBox.Show("Documento enviado à fila de impressão do professor. Aguarde a aprovação na Central de Impressão.",
                    "LabComandos — Impressão", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }
            catch (Exception ex)
            {
                try
                {
                    MessageBox.Show("Não foi possível enviar o documento para impressão:\n\n" + ex.Message,
                        "LabComandos — Impressão", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                catch { }
                return 1;
            }
        }
    }
}
