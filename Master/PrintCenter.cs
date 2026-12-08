using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using LabComandos;

namespace LabMaster
{
    internal sealed class PrintJob
    {
        public string Id, FilePath, FileName, Computer, ClientId, UserName, Status;
        public DateTime CreatedAt;
    }

    internal sealed class PrintCenterForm : Form
    {
        const int PrintPort = 45983;
        readonly string secret;
        readonly Func<string, PcInfo> findPrinter;
        readonly Func<string> getPrinterId;
        readonly List<PrintJob> jobs = new List<PrintJob>();
        readonly ConcurrentDictionary<string,long> seenNonces = new ConcurrentDictionary<string,long>();
        readonly string auditPath;
        readonly DataGridView grid = new DataGridView();
        readonly CheckBox autoPrint = new CheckBox();
        readonly Label status = new Label();
        TcpListener listener;
        volatile bool stopping;
        readonly string spool;

        public PrintCenterForm(string masterSecret, Func<string, PcInfo> resolvePrinter, Func<string> selectedPrinter)
        {
            secret = masterSecret ?? ""; findPrinter = resolvePrinter; getPrinterId = selectedPrinter;
            spool = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "LabComandos", "PrintSpool");
            Directory.CreateDirectory(spool);
            auditPath = Path.Combine(spool, "historico-impressao.log");
            Text = "LabComandos — Central de impressão"; StartPosition = FormStartPosition.CenterParent;
            Size = new Size(900, 540); MinimumSize = new Size(700, 400); Font = new Font("Segoe UI", 9f);
            BackColor = Color.White;
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Padding = new Padding(12) };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            autoPrint.Text = "Imprimir automaticamente, sem aprovação do administrador"; autoPrint.Dock = DockStyle.Fill; autoPrint.Checked = false;
            root.Controls.Add(autoPrint, 0, 0);
            grid.Dock = DockStyle.Fill; grid.ReadOnly = true; grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.Columns.Add("time", "Recebido"); grid.Columns.Add("computer", "Computador"); grid.Columns.Add("user", "Usuário"); grid.Columns.Add("file", "Documento"); grid.Columns.Add("status", "Situação");
            root.Controls.Add(grid, 0, 1);
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
            var approve = new Button { Text = "Aprovar e imprimir", Width = 150, Height = 34 };
            var cancel = new Button { Text = "Cancelar solicitação", Width = 150, Height = 34 };
            var refresh = new Button { Text = "Atualizar", Width = 100, Height = 34 };
            status.AutoSize = false; status.Width = 300; status.Height = 36; status.TextAlign = ContentAlignment.MiddleLeft;
            approve.Click += async (s, e) => await ProcessSelected(true);
            cancel.Click += (s, e) => CancelSelected(); refresh.Click += (s, e) => RefreshGrid();
            bottom.Controls.Add(approve); bottom.Controls.Add(cancel); bottom.Controls.Add(refresh); bottom.Controls.Add(status);
            root.Controls.Add(bottom, 0, 2); Controls.Add(root);
            Shown += (s, e) => StartListener(); FormClosed += (s, e) => StopListener();
        }

        void StartListener()
        {
            try { listener = new TcpListener(IPAddress.Any, PrintPort); listener.Start(20); stopping = false; Task.Run((Action)AcceptLoop); status.Text = "Aguardando solicitações na porta TCP " + PrintPort + "."; }
            catch (Exception ex) { status.Text = "Não foi possível abrir a porta " + PrintPort + ": " + ex.Message; }
        }
        void StopListener() { stopping = true; try { if (listener != null) listener.Stop(); } catch { } }
        void AcceptLoop()
        {
            while (!stopping)
            {
                try { var client = listener.AcceptTcpClient(); ThreadPool.QueueUserWorkItem(_ => Receive(client)); }
                catch { if (!stopping) Thread.Sleep(500); }
            }
        }
        void Receive(TcpClient client)
        {
            string staged = null;
            using (client)
            {
                try
                {
                    client.ReceiveTimeout = 120000; client.SendTimeout = 30000;
                    using (var stream = client.GetStream())
                    {
                        string line = Protocol.ReadFrameLine(stream, 1024 * 1024);
                        Packet packet = Protocol.Json.Deserialize<Packet>(line ?? "{}");
                        string clientKey = Protocol.DeriveClientKey(secret);
                        if (packet == null || packet.Action != "printrequest" || Protocol.VerifyAuthentication(packet, clientKey) != AuthenticationResult.Valid)
                            throw new InvalidDataException("Solicitação de impressão não autenticada.");
                        if (!seenNonces.TryAdd(packet.Nonce, packet.Timestamp)) throw new InvalidDataException("Solicitação repetida.");
                        foreach (var nonce in seenNonces) if (nonce.Value < DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 120) { long ignored; seenNonces.TryRemove(nonce.Key, out ignored); }
                        var meta = Protocol.Json.Deserialize<PrintRequestMetadata>(packet.Argument ?? "{}");
                        if (meta == null || meta.Length <= 0 || meta.Length > 50L * 1024 * 1024 || string.IsNullOrWhiteSpace(meta.FileName))
                            throw new InvalidDataException("Documento inválido ou maior que 50 MB.");
                        string ext = Path.GetExtension(meta.FileName).ToLowerInvariant();
                        string[] allowed = { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".rtf", ".jpg", ".jpeg", ".png" };
                        if (!allowed.Contains(ext)) throw new InvalidDataException("Formato não permitido para impressão: " + ext);
                        staged = Path.Combine(spool, Guid.NewGuid().ToString("N") + ext);
                        using (var output = new FileStream(staged, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        {
                            byte[] buffer = new byte[65536]; long remaining = meta.Length;
                            while (remaining > 0) { int n = stream.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining)); if (n <= 0) throw new EndOfStreamException("Envio interrompido."); output.Write(buffer, 0, n); remaining -= n; }
                        }
                        if (!string.Equals(Protocol.HashFile(staged), meta.Sha256, StringComparison.Ordinal)) throw new InvalidDataException("A integridade do documento não foi confirmada.");
                        var job = new PrintJob { Id = Guid.NewGuid().ToString("N"), FilePath = staged, FileName = Path.GetFileName(meta.FileName), Computer = meta.Computer ?? "Computador", ClientId = meta.ClientId ?? "", UserName = meta.UserName ?? "", CreatedAt = DateTime.Now, Status = "Aguardando aprovação" };
                        staged = null;
                        Audit(job, "Recebido");
                        BeginInvoke((Action)(async () => { jobs.Add(job); RefreshGrid(); if (autoPrint.Checked) await ProcessJob(job); }));
                        Protocol.WriteFrameLine(stream, "OK");
                    }
                }
                catch (Exception ex) { try { using (var s = client.GetStream()) Protocol.WriteFrameLine(s, "ERRO: " + ex.Message); } catch { } }
                finally { if (staged != null) try { File.Delete(staged); } catch { } }
            }
        }
        void RefreshGrid()
        {
            grid.Rows.Clear(); foreach (var j in jobs.OrderByDescending(x => x.CreatedAt)) grid.Rows.Add(j.CreatedAt.ToString("dd/MM HH:mm:ss"), j.Computer, j.UserName, j.FileName, j.Status);
        }
        PrintJob SelectedJob() { return grid.SelectedRows.Count == 0 ? null : jobs.OrderByDescending(x => x.CreatedAt).ElementAtOrDefault(grid.SelectedRows[0].Index); }
        async Task ProcessSelected(bool approved) { var job = SelectedJob(); if (job == null) { status.Text = "Selecione uma solicitação."; return; } await ProcessJob(job); }
        async Task ProcessJob(PrintJob job)
        {
            if (job == null || job.Status == "Imprimindo" || job.Status == "Concluído") return;
            string printerId = getPrinterId(); PcInfo printer = findPrinter(printerId);
            if (string.IsNullOrWhiteSpace(printerId) || printer == null || !printer.Online) { job.Status = "Falha: computador da impressora offline/não selecionado"; RefreshGrid(); status.Text = job.Status; return; }
            job.Status = "Enviando para " + printer.DisplayName; RefreshGrid();
            try
            {
                string relative = "PrintJobs\\" + job.Id + "_" + Protocol.SafeRelativePath(job.FileName);
                var uploaded = await Task.Run(() => Protocol.Upload(printer.IP, job.FilePath, relative, secret, CancellationToken.None));
                if (uploaded == null || !uploaded.Ok) throw new IOException(uploaded == null ? "Sem resposta no envio." : uploaded.Message);
                var printed = await Task.Run(() => Protocol.Send(printer.IP, Protocol.Make("printfile", relative, secret)));
                if (printed == null || !printed.Ok) throw new IOException(printed == null ? "Sem resposta do computador da impressora." : printed.Message);
                job.Status = "Enviado ao Windows para impressão"; Audit(job, job.Status); status.Text = "Documento enviado ao computador da impressora.";
            }
            catch (Exception ex) { job.Status = "Falha: " + ex.Message; Audit(job, job.Status); status.Text = job.Status; }
            RefreshGrid();
        }
        void CancelSelected() { var job = SelectedJob(); if (job == null) return; if (job.Status == "Enviado ao Windows para impressão") return; job.Status = "Cancelado pelo administrador"; Audit(job, job.Status); try { File.Delete(job.FilePath); } catch { } RefreshGrid(); }
        void Audit(PrintJob job, string action)
        {
            try { File.AppendAllText(auditPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " | " + (job.Computer ?? "") + " | " + (job.UserName ?? "") + " | " + (job.FileName ?? "") + " | " + action + Environment.NewLine, new UTF8Encoding(false)); } catch { }
        }
    }
}
