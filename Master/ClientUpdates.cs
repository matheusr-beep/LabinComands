using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using LabComandos;

namespace LabMaster
{
    public partial class MainForm
    {
        // Never put the private signing key in the exported installation kit.
        string PrivateSignerPath { get { return Path.Combine(configDir, "update-signer.dpapi"); } }
        string ReadSignerPrivateXml()
        {
            if (!File.Exists(PrivateSignerPath))
            {
                using (var rsa = new RSACryptoServiceProvider(2048))
                {
                    rsa.PersistKeyInCsp = false;
                    byte[] data = Encoding.UTF8.GetBytes(rsa.ToXmlString(true));
                    File.WriteAllBytes(PrivateSignerPath,
                        ProtectedData.Protect(data, Encoding.UTF8.GetBytes("LabComandos-UpdateSigner-v1"),
                            DataProtectionScope.CurrentUser));
                }
            }
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(PrivateSignerPath),
                Encoding.UTF8.GetBytes("LabComandos-UpdateSigner-v1"), DataProtectionScope.CurrentUser));
        }
        string ReadSignerPublicXml()
        {
            using (var rsa = new RSACryptoServiceProvider(2048))
            {
                rsa.PersistKeyInCsp = false;
                rsa.FromXmlString(ReadSignerPrivateXml());
                return rsa.ToXmlString(false);
            }
        }
        // Um pre-instalador que roda ANTES do Cliente (nao depende do .NET 4.8).
        // Arquivos incorporados ao Master: funcionam mesmo quando somente o EXE
        // do Master foi copiado para a maquina de administracao.
        static void ExportInstallerResource(string resourceName,string targetPath)
        {
            using (var stream = typeof(MainForm).Assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                    throw new InvalidOperationException("Recurso de instalacao ausente: " + resourceName +
                        ". Recompile o Master com os arquivos de Installer.");
                using (var output = File.Create(targetPath)) stream.CopyTo(output);
            }
        }
        void ExportClientKit()
        {
            if (string.IsNullOrWhiteSpace(key.Text) || key.Text.Trim().Length < 20)
            {
                UiMessage.Show("Configure a chave do Master antes de gerar um kit de instalação.");return;
            }
            using (var picker = new OpenFileDialog { Title = "Escolha o Cliente COMPILADO em Release",
                Filter = "LabComandos Cliente (LabComandosCliente.exe)|LabComandosCliente.exe", CheckFileExists = true })
            {
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var assembly = System.Reflection.AssemblyName.GetAssemblyName(picker.FileName);
                    if (assembly.Name != "LabComandosCliente")
                        throw new InvalidDataException("Selecione o LabComandosCliente.exe compilado pelo Visual Studio.");
                    if (assembly.Version.CompareTo(new Version(1,10,9,0)) < 0)
                        throw new InvalidDataException("Use o Cliente v1.10.9 ou posterior para gerar o kit com atualização segura.");
                    using (var folder = new FolderBrowserDialog { Description = "Escolha uma pasta para o kit de instalação inicial" })
                    {
                        if (folder.ShowDialog(this) != DialogResult.OK) return;
                        string dir = Path.Combine(folder.SelectedPath,"LabComandos-Instalacao");
                        Directory.CreateDirectory(dir);
                        File.Copy(picker.FileName, Path.Combine(dir,"LabComandosCliente.exe"),true);
                        File.WriteAllText(Path.Combine(dir,"update-public.xml"), ReadSignerPublicXml(), new UTF8Encoding(false));
                        File.WriteAllText(Path.Combine(dir,"client.labkey"), key.Text.Trim(), new UTF8Encoding(false));
                        ExportInstallerResource("LabComandos.Installer.INSTALAR-LABCOMANDOS.cmd",
                            Path.Combine(dir,"INSTALAR-LABCOMANDOS.cmd"));
                        ExportInstallerResource("LabComandos.Installer.INSTALAR-LABCOMANDOS.ps1",
                            Path.Combine(dir,"INSTALAR-LABCOMANDOS.ps1"));
                        File.WriteAllText(Path.Combine(dir,"INSTALACAO-LEIA-ME.txt"),
                            "LABCOMANDOS - INSTALACAO INICIAL\r\n\r\n" +
                            "1. Execute INSTALAR-LABCOMANDOS.cmd neste PC (uma vez).\r\n" +
                            "2. O instalador solicita permissao de administrador e detecta o .NET Framework 4.8.\r\n" +
                            "3. Quando necessario, oferece download do .NET 4.8 oficial Microsoft.\r\n" +
                            "4. Se o Windows precisar reiniciar, reinicie e execute o mesmo CMD novamente.\r\n" +
                            "5. Com .NET instalado, a instalacao do Cliente continua normalmente.\r\n\r\n" +
                            "WINDOWS 7: exige SP1 e pode precisar de atualizacoes SHA-2/TLS.\r\n" +
                            "SEM INTERNET: copie NDP48-x86-x64-AllOS-ENU.exe oficial para esta pasta.\r\n" +
                            "https://dotnet.microsoft.com/pt-br/download/dotnet-framework/net48\r\n\r\n" +
                            "client.labkey e segredo administrativo: nao divulgue este kit.\r\n",
                            new UTF8Encoding(false));
                        File.WriteAllText(Path.Combine(dir,"REPARAR-ATUALIZADOR.cmd"),
                            "@echo off\r\ncd /d \"%~dp0\"\r\n\"%~dp0LabComandosCliente.exe\" --repair-updater\r\npause\r\n",
                            Encoding.ASCII);
                        File.WriteAllText(Path.Combine(dir,"REPARAR-FIREWALL.cmd"),
                            "@echo off\r\ncd /d \"%~dp0\"\r\n\"%~dp0LabComandosCliente.exe\" --repair-firewall\r\npause\r\n",
                            Encoding.ASCII);
                        UiMessage.Show(this,
                            "Kit inicial criado em:\n" + dir + "\n\n"+
                            "Instalação NOVA: execute INSTALAR-LABCOMANDOS.cmd (verifica e instala .NET 4.8 quando necessário).\n" +
                            "Cliente v1.10.7/1.10.8 já instalado: use REPARAR-ATUALIZADOR.cmd uma vez, como administrador.\n\n"+
                            "ATENÇÃO: client.labkey contém a chave de controle da sua rede. Distribua o kit " +
                            "somente por meio seguro, não publique e apague cópias após instalar.",
                            "Kit de instalação", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        Log("Kit inicial de instalação gerado (chave pública e instalador).");
                    }
                }
                catch (Exception ex) { UiMessage.Show(this, ex.Message, "Kit de instalação", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }
        void OpenClientUpdateDialog(PcInfo[] targets)
        {
            if (targets.Length == 0) { UiMessage.Show("Selecione os computadores que deseja atualizar.");return; }
            if (key.Text.Trim().Length < 20) { UiMessage.Show("Configure a chave do Master.");return; }
            using (var dlg = new Form {
                Text = "Atualizar Clientes — LabComandos", Size = new Size(870,605), MinimumSize = new Size(700,490),
                StartPosition = FormStartPosition.CenterParent, BackColor = Palette.Background,
                ForeColor = Palette.Text, Font = new Font("Segoe UI",9f), AutoScaleMode = AutoScaleMode.Dpi
            })
            {
                var outer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5,
                    Padding = new Padding(16) };
                outer.RowStyles.Add(new RowStyle(SizeType.Absolute,58));
                outer.RowStyles.Add(new RowStyle(SizeType.Absolute,53));
                outer.RowStyles.Add(new RowStyle(SizeType.Absolute,53));
                outer.RowStyles.Add(new RowStyle(SizeType.Percent,100));
                outer.RowStyles.Add(new RowStyle(SizeType.Absolute,39));
                dlg.Controls.Add(outer);
                outer.Controls.Add(new Label {
                    Text = "ATUALIZAÇÃO REMOTA    •    " + targets.Length + " computador(es)",
                    ForeColor = Palette.Text, Dock = DockStyle.Fill, Font = new Font("Segoe UI",13,FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleLeft
                },0,0);
                var line = new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=2};
                line.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
                line.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,145));
                var filename = new TextBox {Dock=DockStyle.Fill,BackColor=Palette.Raised,ForeColor=Palette.Text,
                    ReadOnly=true,BorderStyle=BorderStyle.FixedSingle,Margin=new Padding(0,7,8,7)};
                line.Controls.Add(filename,0,0);
                var pick = Button("Escolher .exe",null);pick.Dock=DockStyle.Fill;pick.Margin=new Padding(0,5,0,5);
                line.Controls.Add(pick,1,0);outer.Controls.Add(line,0,1);
                var progress = new ProgressBar {Dock=DockStyle.Top,Height=22,Margin=new Padding(0,10,0,4)};
                outer.Controls.Add(progress,0,2);
                var output = new TextBox {Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,
                    ScrollBars=ScrollBars.Vertical,Font=new Font("Consolas",9),BackColor=Palette.Surface,
                    ForeColor=Palette.Text,BorderStyle=BorderStyle.FixedSingle};
                outer.Controls.Add(output,0,3);
                var footer = new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft};
                var close = Button("Fechar",(s,e)=>dlg.Close());close.Width=110;
                var send = Button("Atualizar PCs",null,true);send.Width=154;
                var check = Button("Consultar versões",null);check.Width=157;
                footer.Controls.Add(close);footer.Controls.Add(send);footer.Controls.Add(check);
                outer.Controls.Add(footer,0,4);
                string exePath = null;
                pick.Click += (s,e) =>
                {
                    using(var f=new OpenFileDialog {Title="Cliente atualizado — compilado em Release",
                        Filter="Cliente (LabComandosCliente.exe)|LabComandosCliente.exe",CheckFileExists=true})
                        if(f.ShowDialog(dlg)==DialogResult.OK) {exePath=f.FileName;filename.Text=exePath;}
                };
                bool working = false;
                CancellationTokenSource cts = null;
                // Fechar a janela apenas desanexa a interface; não cancela envios já iniciados.
                // O processamento continua e os resultados seguem para o log principal.
                close.Click += (s,e) => dlg.Close();
                check.Click += async (s,e) =>
                {
                    check.Enabled=false;output.Clear();
                    string secret=key.Text.Trim();
                    foreach(var pc in targets)
                    {
                        try
                        {
                            Response reply = await Task.Run(()=>Protocol.Send(pc.IP,Protocol.Make("ping","",secret)));
                            if(dlg.IsDisposed || output.IsDisposed) return;
                            output.AppendText(pc.DisplayName+" ("+pc.IP+") — " +
                                (reply != null && reply.Ok ? ("versão " + (string.IsNullOrWhiteSpace(reply.ClientVersion)?"antiga / desconhecida":reply.ClientVersion) +
                                    " | atualizador " + (string.IsNullOrWhiteSpace(reply.UpdaterVersion)?"antigo / desconhecido":reply.UpdaterVersion))
                                    : "sem resposta")+Environment.NewLine);
                            if(reply!=null && !string.IsNullOrWhiteSpace(reply.UpdateStatus))
                                output.AppendText("   Última atualização: " + reply.UpdateStatus + Environment.NewLine);
                        }
                        catch(Exception ex) {if(!dlg.IsDisposed && !output.IsDisposed) output.AppendText(pc.IP+" — "+ex.Message+Environment.NewLine);}
                    }
                    check.Enabled=true;
                };
                send.Click += async (s,e) =>
                {
                    if(working)return;
                    if (string.IsNullOrWhiteSpace(exePath)||!File.Exists(exePath)) {UiMessage.Show("Selecione o Cliente compilado.");return;}
                    ClientUpdateManifest manifest;
                    try
                    {
                        var assembly=System.Reflection.AssemblyName.GetAssemblyName(exePath);
                        if(assembly.Name != "LabComandosCliente")throw new InvalidDataException("Executável incorreto.");
                        if(assembly.Version.CompareTo(new Version(1,10,9,0)) < 0)
                            throw new InvalidDataException("Utilize v1.10.9 ou posterior; o antigo atualizador foi descontinuado.");
                        manifest=new ClientUpdateManifest { Version=assembly.Version.ToString(),
                            Length=new FileInfo(exePath).Length,Sha256=Protocol.HashFile(exePath) };
                        if(manifest.Length > Protocol.MaxClientUpdateBytes)throw new IOException("Executável maior que 60 MB.");
                        Protocol.SignUpdate(manifest,ReadSignerPrivateXml());
                    }
                    catch(Exception ex){UiMessage.Show(ex.Message,"Atualização",MessageBoxButtons.OK,MessageBoxIcon.Error);return;}
                    if(UiMessage.Show(dlg,"Enviar o Cliente v"+manifest.Version+" para "+targets.Length+
                        " PCs?\n\nCada destino validará a assinatura e instalará automaticamente a versão nos próximos minutos. " +
                        "O Cliente será reiniciado por alguns segundos.","Confirmar atualização",MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question)!=DialogResult.Yes)return;
                    cts=new CancellationTokenSource();working=true;send.Enabled=false;pick.Enabled=false;
                    close.Text="Fechar";output.Clear();progress.Minimum=0;progress.Maximum=targets.Length;progress.Value=0;
                    string secret=key.Text.Trim();
                    try
                    {
                        // Lotes pequenos: a rede trabalha fora da thread da interface, sem
                        // sobrecarregar o Master nem enviar para todos os PCs simultaneamente.
                        const int updateParallelism=3;
                        for(int offset=0;offset<targets.Length;offset+=updateParallelism)
                        {
                            cts.Token.ThrowIfCancellationRequested();
                            var batch=targets.Skip(offset).Take(updateParallelism).ToArray();
                            var batchResults=await Task.WhenAll(batch.Select(async pc=>
                            {
                                try
                                {
                                    var status=await Task.Run(()=>Protocol.Send(pc.IP,Protocol.Make("ping","",secret)));
                                    Version helperVersion;
                                    if(status==null||!status.Ok||!Version.TryParse(status.UpdaterVersion,out helperVersion)||helperVersion.CompareTo(new Version(1,10,9,0))<0)
                                        return new {Pc=pc,Text=pc.DisplayName+" ("+pc.IP+") : BLOQUEADO — Atualizador antigo ou sem resposta. Execute REPARAR-ATUALIZADOR.cmd do kit v1.10.9 neste PC antes de atualizar remotamente.",Ok=false,Error=(string)null};
                                    var response=await Task.Run(()=>Protocol.SendClientUpdate(pc.IP,exePath,manifest,secret,cts.Token));
                                    return new {Pc=pc,Text=pc.DisplayName+" ("+pc.IP+") : "+((response!=null&&response.Ok)?"AGENDADO — ":"ERRO — ")+(response==null?"sem confirmação":response.Message),Ok=response!=null&&response.Ok,Error=(string)null};
                                }
                                catch(OperationCanceledException){throw;}
                                catch(Exception ex){return new {Pc=pc,Text=pc.IP+" : ERRO — "+ex.Message,Ok=false,Error=ex.Message};}
                            }));
                            foreach(var item in batchResults)
                            {
                                Log("update — "+item.Pc.IP+" — "+(item.Ok?"AGENDADO":"ERRO"));
                                if(!dlg.IsDisposed&&!output.IsDisposed)output.AppendText(item.Text+Environment.NewLine);
                                if(!dlg.IsDisposed&&!progress.IsDisposed&&progress.Value<progress.Maximum)progress.Value++;
                            }
                        }
                    }
                    catch(OperationCanceledException){if(!dlg.IsDisposed && !output.IsDisposed) output.AppendText("Operação interrompida pelo operador.\r\n");}
                    finally{working=false;if(!dlg.IsDisposed){send.Enabled=true;pick.Enabled=true;close.Text="Fechar";check.Enabled=true;} if(cts!=null){cts.Dispose();cts=null;}}
                };
                output.Text = "Selecione a versão compilada do Cliente.\r\n"+
                    "ATENÇÃO: Clientes com updater v1.10.8 ou antigo precisam de REPARAR-ATUALIZADOR.cmd (uma vez).\r\n"+
                    "Um envio aceito significa AGENDADO, não instalação concluída. Use 'Consultar versões' depois.";
                dlg.ShowDialog(this);
                // A janela pode ser fechada enquanto a operação continua; não aguardar a rede aqui.
                // O CancellationTokenSource é descartado pelo finally da tarefa quando ela terminar.
            }
        }
    }
}
