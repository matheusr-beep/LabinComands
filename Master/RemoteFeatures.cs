using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using LabComandos;

namespace LabMaster
{
    public partial class MainForm
    {
        // Temporizador global: continua ativo mesmo após fechar a janela de comando.
        System.Windows.Forms.Timer cmdRepeatTimer;
        PcInfo[] cmdRepeatTargets;
        string cmdRepeatText, cmdRepeatSecret;
        int cmdRepeatMinutes;
        bool cmdRepeatAdmin;
        bool cmdRepeatBusy;

        void StopCmdRepeatTimer(bool updateStatus=true)
        {
            if(cmdRepeatTimer!=null){cmdRepeatTimer.Stop();cmdRepeatTimer.Dispose();cmdRepeatTimer=null;}
            cmdRepeatTargets=null;cmdRepeatText=null;cmdRepeatSecret=null;cmdRepeatBusy=false;
            if(updateStatus&&!IsDisposed){if(timerStatus!=null)timerStatus.Text="Temporizador CMD: desligado";if(status!=null)status.Text="Temporizador de comandos desligado.";}
        }

        async Task RunCmdRepeatCycle()
        {
            if(cmdRepeatBusy||cmdRepeatTargets==null||IsDisposed)return;
            cmdRepeatBusy=true;
            try
            {
                var targets=cmdRepeatTargets; string cmd=cmdRepeatText; string secret=cmdRepeatSecret; bool runAsAdmin=cmdRepeatAdmin;
                var results=await Task.WhenAll(targets.Select(async pc=>
                {
                    try { var response=await Task.Run(()=>Protocol.Send(pc.IP,Protocol.Make(runAsAdmin?"cmdadmin":"cmd",cmd,secret))); return new {Pc=pc,Result=response,Error=(string)null}; }
                    catch(Exception ex){return new {Pc=pc,Result=(Response)null,Error=ex.Message};}
                }));
                int ok=0;
                foreach(var item in results)
                {
                    if(item.Result!=null){SetPcAuthenticationStatus(item.Pc,item.Result);item.Pc.Online=!item.Pc.ClockIssue&&!item.Pc.AuthenticationIssue;if(item.Result.Ok)ok++;if(!string.IsNullOrWhiteSpace(item.Result.Computer))item.Pc.Name=item.Result.Computer;}
                    else {item.Pc.Online=false;SetPcAuthenticationStatus(item.Pc,null);}
                    Log("CMD temporizado — "+item.Pc.IP+" — "+(item.Result!=null&&item.Result.Ok?"OK":"ERRO"));
                }
                SaveDevices();Render();
                if(!IsDisposed&&cmdRepeatTargets!=null)
                {
                    string msg="⏱ CMD ATIVO: a cada "+cmdRepeatMinutes+" min | Último ciclo "+DateTime.Now.ToString("HH:mm:ss")+" | "+ok+"/"+targets.Length+" PCs OK";
                    if(timerStatus!=null)timerStatus.Text=msg;
                    if(status!=null)status.Text=msg+" | use Temporizador OFF para parar.";
                }
            }
            finally {cmdRepeatBusy=false;}
        }

        void StartCmdRepeatTimer(PcInfo[] targets,string cmd,string secret,int minutes,bool runAsAdmin)
        {
            StopCmdRepeatTimer(false);
            cmdRepeatTargets=targets.ToArray();cmdRepeatText=cmd;cmdRepeatSecret=secret;cmdRepeatMinutes=minutes;cmdRepeatAdmin=runAsAdmin;
            cmdRepeatTimer=new System.Windows.Forms.Timer{Interval=(int)Math.Min(int.MaxValue,minutes*60000L)};
            cmdRepeatTimer.Tick+=async(s,e)=>await RunCmdRepeatCycle();
            cmdRepeatTimer.Start();
            string msg="⏱ CMD ATIVO: repetindo a cada "+minutes+" min | aguardando próximo ciclo";
            if(timerStatus!=null)timerStatus.Text=msg;
            if(status!=null)status.Text=msg+" | use Temporizador OFF para parar.";
        }

        sealed class RemoteInputRequest
        {
            public string Type {get;set;}
            public string Desktop {get;set;}
            public int X {get;set;}
            public int Y {get;set;}
            public string Button {get;set;}
            public int KeyCode {get;set;}
            public int[] Keys {get;set;}
            public bool Down {get;set;}
            public int Delta {get;set;}
            public string Text {get;set;}
            public bool TextEncrypted {get;set;}
        }

        void OpenRemoteControl(PcInfo pc,string secret)
        {
            if(pc==null||string.IsNullOrWhiteSpace(pc.IP))return;
            var dlg=RemoteDialog("Controle remoto — "+pc.DisplayName,1280,850);
            dlg.MinimumSize=new Size(Math.Min(800,dlg.Width),Math.Min(560,dlg.Height));dlg.KeyPreview=true;
            var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(10)};
            root.RowStyles.Add(new RowStyle(SizeType.Absolute,78));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,48));
            dlg.Controls.Add(root);

            // Estado compartilhado pelas ações da janela: declarar antes de criar os botões
            // evita erros de definite assignment do compilador C#.
            int sourceWidth=0,sourceHeight=0;bool busy=false;bool fullscreen=false;var inputDiagnostics=new StringBuilder();
            FormBorderStyle oldBorder=dlg.FormBorderStyle;FormWindowState oldState=dlg.WindowState;Rectangle oldBounds=dlg.Bounds;
            var inputGate=new SemaphoreSlim(1,1);MouseButtons heldButton=MouseButtons.None;DateTime lastMove=DateTime.MinValue;

            var timer=new System.Windows.Forms.Timer{Interval=2000};
            var header=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=2,Margin=Padding.Empty};
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.RowStyles.Add(new RowStyle(SizeType.Absolute,34));header.RowStyles.Add(new RowStyle(SizeType.Absolute,40));
            var title=new Label{Text="CONTROLE REMOTO  •  "+pc.DisplayName+"  •  "+pc.IP,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,ForeColor=Palette.Text,Font=new Font("Segoe UI Semibold",10f)};
            var status=new Label{Text="Conectando…",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleRight,ForeColor=Palette.Muted,AutoEllipsis=true};
            header.Controls.Add(title,0,0);header.Controls.Add(status,1,0);
            var toolbar=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.LeftToRight,WrapContents=false,AutoScroll=true,Margin=Padding.Empty};
            Button AddTool(string text,Action action,int width=88){var b=Button(text,(s,e)=>action());b.Width=width;b.Height=31;toolbar.Controls.Add(b);return b;}
            var refreshLabel=new Label{Text="Atualizar (s)",AutoSize=true,ForeColor=Palette.Muted,Padding=new Padding(5,9,0,0)};
            var refreshSeconds=new NumericUpDown{Minimum=1,Maximum=60,Value=2,Width=58,Height=29,Margin=new Padding(3,3,8,3),TextAlign=HorizontalAlignment.Center};
            refreshSeconds.ValueChanged+=(s,e)=>{timer.Interval=Decimal.ToInt32(refreshSeconds.Value)*1000;};
            toolbar.Controls.Add(refreshLabel);toolbar.Controls.Add(refreshSeconds);
            hints.SetToolTip(refreshSeconds,"Intervalo, em segundos, entre as capturas da tela remota (1 a 60 s).");
            header.Controls.Add(toolbar,0,1);header.SetColumnSpan(toolbar,2);root.Controls.Add(header,0,0);

            var screen=new PictureBox{Dock=DockStyle.Fill,BackColor=Color.Black,SizeMode=PictureBoxSizeMode.Zoom,TabStop=true,BorderStyle=BorderStyle.FixedSingle,Cursor=Cursors.Cross};
            root.Controls.Add(screen,0,1);
            var footer=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.LeftToRight,WrapContents=false,AutoScroll=true,Padding=new Padding(0,6,0,0)};
            var textBox=new TextBox{Width=310,Height=28};
            var sendText=Button("Enviar texto",null,true);sendText.Width=105;
            sendText.Click+=(s,e)=>{if(textBox.Text.Length>0){_ = SendOrdered(new RemoteInputRequest{Type="text",Text=textBox.Text},true);textBox.Clear();screen.Focus();}};
            var refreshNow=Button("Atualizar tela",async(s,e)=>await RefreshRemoteImage());refreshNow.Width=105;
            var close=Button("Fechar controle",(s,e)=>dlg.Close());close.Width=120;
            footer.Controls.Add(new Label{Text="Texto para colar/digitar:",AutoSize=true,Padding=new Padding(0,8,0,0)});footer.Controls.Add(textBox);footer.Controls.Add(sendText);footer.Controls.Add(refreshNow);footer.Controls.Add(close);root.Controls.Add(footer,0,2);

            AddTool("Ctrl+A",()=>SendCombo(0x11,0x41));
            AddTool("Ctrl+C",()=>SendCombo(0x11,0x43));
            AddTool("Ctrl+V",()=>SendCombo(0x11,0x56));
            AddTool("Alt+Tab",()=>SendCombo(0x12,0x09));
            AddTool("Win+R",()=>SendCombo(0x5B,0x52));
            AddTool("Tela cheia",()=>ToggleFullscreen(),105);
            AddTool("Liberar mouse",()=>ReleaseHeldMouse(),105);
            AddTool("Diagnóstico",()=>ShowInputDiagnostics(),105);

            void RecordInputDiagnostic(string message)
            {
                string line=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+" | "+message;
                inputDiagnostics.AppendLine(line);
                try{string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LabComandos","Logs");Directory.CreateDirectory(dir);File.AppendAllText(Path.Combine(dir,"Master-Entrada-UAC.log"),line+Environment.NewLine,Encoding.UTF8);}catch{}
            }
            void ShowInputDiagnostics()
            {
                var f=new Form{Text="Diagnóstico de entrada — "+pc.DisplayName,Size=new Size(900,560),StartPosition=FormStartPosition.CenterParent,BackColor=Palette.Background,ForeColor=Palette.Text};
                var t=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=true,Font=new Font("Consolas",9f),Text=inputDiagnostics.Length==0?"Nenhuma falha de entrada registrada nesta sessão.":inputDiagnostics.ToString()};
                var b=new Button{Text="Copiar detalhes",Dock=DockStyle.Bottom,Height=38};b.Click+=(a,e)=>{try{Clipboard.SetText(t.Text);}catch{}};f.Controls.Add(t);f.Controls.Add(b);f.ShowDialog(dlg);
            }

            async Task RefreshRemoteImage()
            {
                if(busy||dlg.IsDisposed)return;busy=true;
                try
                {
                    var response=await Task.Run(()=>SendScreenWithLogonFallback(pc.IP,secret));
                    if(dlg.IsDisposed)return;
                    if(response.Ok&&!string.IsNullOrEmpty(response.ScreenImageBase64))
                    {
                        byte[] bytes=Convert.FromBase64String(response.ScreenImageBase64);
                        using(var ms=new MemoryStream(bytes))using(var loaded=Image.FromStream(ms))
                        {
                            var copy=new Bitmap(loaded);var old=screen.Image;screen.Image=copy;if(old!=null)old.Dispose();
                        }
                        sourceWidth=response.ScreenWidth;sourceHeight=response.ScreenHeight;
                        status.Text="Conectado  •  tela atualizada às "+DateTime.Now.ToString("HH:mm:ss");status.ForeColor=Palette.Green;
                    }
                    else {status.Text="Sem conexão: "+response.Message;status.ForeColor=Palette.Warning;}
                }
                catch(Exception ex){if(!dlg.IsDisposed){status.Text="Falha de conexão: "+ex.Message;status.ForeColor=Palette.Red;}}
                finally{busy=false;}
            }
            async Task SendOrdered(RemoteInputRequest input,bool showError=false)
            {
                await inputGate.WaitAsync();
                try
                {
                    var response=await Task.Run(()=>SendInputWithLogonFallback(pc.IP,secret,input));
                    if(!response.Ok&&!dlg.IsDisposed)
                    {
                        status.Text="Entrada recusada: "+response.Message;status.AutoEllipsis=true;status.ForeColor=Palette.Warning;RecordInputDiagnostic("RECUSADA | tipo="+input.Type+" | "+response.Message);status.Tag=response.Message;
                        if(showError)UiMessage.Show(response.Message,"Controle remoto");
                    }
                }
                catch(Exception ex)
                {
                    if(!dlg.IsDisposed){status.Text="Falha ao enviar entrada: "+ex.Message;status.ForeColor=Palette.Red;RecordInputDiagnostic("EXCEÇÃO | tipo="+input.Type+" | "+ex);}
                    if(showError&&!dlg.IsDisposed)UiMessage.Show("Não foi possível enviar a entrada: "+ex.Message,"Controle remoto");
                }
                finally{inputGate.Release();}
            }
            async Task SendMove(Point pt)
            {
                // Descarta movimentos intermediários se a rede ainda estiver ocupada; nunca bloqueia a interface.
                if((DateTime.Now-lastMove).TotalMilliseconds<35||!inputGate.Wait(0))return;
                lastMove=DateTime.Now;
                try{await Task.Run(()=>Protocol.Send(pc.IP,Protocol.Make("remoteinput",Protocol.Json.Serialize(new RemoteInputRequest{Type="mouse",X=pt.X,Y=pt.Y,Button="move"}),secret)));}
                catch{}finally{inputGate.Release();}
            }
            void SendCombo(params int[] keys){_ = SendOrdered(new RemoteInputRequest{Type="combo",Keys=keys},true);screen.Focus();}
            void ToggleFullscreen()
            {
                if(!fullscreen){oldBorder=dlg.FormBorderStyle;oldState=dlg.WindowState;oldBounds=dlg.Bounds;dlg.FormBorderStyle=FormBorderStyle.None;dlg.WindowState=FormWindowState.Maximized;fullscreen=true;}
                else{dlg.FormBorderStyle=oldBorder;dlg.WindowState=oldState;dlg.Bounds=oldBounds;fullscreen=false;}
            }
            void ReleaseHeldMouse()
            {
                if(heldButton==MouseButtons.None)return;
                string name=heldButton==MouseButtons.Right?"right":heldButton==MouseButtons.Middle?"middle":"left";
                Point pt=Cursor.Position;Point local=screen.PointToClient(pt);
                if(screen.ClientRectangle.Contains(local)&&sourceWidth>0&&sourceHeight>0)pt=MapPicturePoint(screen,local,sourceWidth,sourceHeight);else pt=Point.Empty;
                _ = SendOrdered(new RemoteInputRequest{Type="mouse",X=pt.X,Y=pt.Y,Button=name,Down=false});
                heldButton=MouseButtons.None;screen.Capture=false;
            }
            screen.MouseDown+=(s,e)=>
            {
                screen.Focus();if(screen.Image==null||sourceWidth<=0||sourceHeight<=0)return;
                Point pt=MapPicturePoint(screen,e.Location,sourceWidth,sourceHeight);
                string button=e.Button==MouseButtons.Right?"right":e.Button==MouseButtons.Middle?"middle":"left";
                heldButton=e.Button;screen.Capture=true;
                _ = SendOrdered(new RemoteInputRequest{Type="mouse",X=pt.X,Y=pt.Y,Button=button,Down=true});
            };
            screen.MouseMove+=(s,e)=>
            {
                if(screen.Image==null||sourceWidth<=0||sourceHeight<=0)return;
                Point pt=MapPicturePoint(screen,e.Location,sourceWidth,sourceHeight);
                _ = SendMove(pt);
            };
            screen.MouseUp+=(s,e)=>
            {
                if(sourceWidth<=0||sourceHeight<=0)return;
                Point pt=MapPicturePoint(screen,e.Location,sourceWidth,sourceHeight);
                string button=e.Button==MouseButtons.Right?"right":e.Button==MouseButtons.Middle?"middle":"left";
                _ = SendOrdered(new RemoteInputRequest{Type="mouse",X=pt.X,Y=pt.Y,Button=button,Down=false});
                heldButton=MouseButtons.None;screen.Capture=false;
            };
            screen.MouseWheel+=(s,e)=>
            {
                screen.Focus();if(sourceWidth<=0||sourceHeight<=0)return;
                Point pt=MapPicturePoint(screen,screen.PointToClient(Cursor.Position),sourceWidth,sourceHeight);
                _ = SendOrdered(new RemoteInputRequest{Type="mouse",X=pt.X,Y=pt.Y,Button="move"});
                _ = SendOrdered(new RemoteInputRequest{Type="wheel",X=pt.X,Y=pt.Y,Delta=e.Delta});
            };
            screen.KeyDown+=(s,e)=>
            {
                var keys=new List<int>();
                if((e.Modifiers&Keys.Control)==Keys.Control)keys.Add(0x11);
                if((e.Modifiers&Keys.Alt)==Keys.Alt)keys.Add(0x12);
                if((e.Modifiers&Keys.Shift)==Keys.Shift)keys.Add(0x10);
                if(e.KeyCode!=Keys.ControlKey&&e.KeyCode!=Keys.Menu&&e.KeyCode!=Keys.ShiftKey)keys.Add((int)e.KeyCode);
                if(keys.Count>0)_ = SendOrdered(new RemoteInputRequest{Type="combo",Keys=keys.ToArray()});
                e.Handled=true;e.SuppressKeyPress=true;
            };
            textBox.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){if(textBox.Text.Length>0){_ = SendOrdered(new RemoteInputRequest{Type="text",Text=textBox.Text},true);textBox.Clear();}e.SuppressKeyPress=true;}};
            timer.Tick+=async(s,e)=>await RefreshRemoteImage();
            dlg.Deactivate+=(s,e)=>{if(heldButton!=MouseButtons.None)ReleaseHeldMouse();};
            dlg.FormClosed+=(s,e)=>{timer.Stop();timer.Dispose();if(screen.Image!=null){screen.Image.Dispose();screen.Image=null;}};
            dlg.Shown+=async(s,e)=>{await RefreshRemoteImage();if(!dlg.IsDisposed)timer.Start();screen.Focus();};
            dlg.ShowDialog(this);
        }

        Point MapPicturePoint(PictureBox picture,Point location,int sourceWidth,int sourceHeight)
        {
            if(picture.Image==null)return Point.Empty;
            double scale=Math.Min((double)picture.ClientSize.Width/picture.Image.Width,(double)picture.ClientSize.Height/picture.Image.Height);
            int shownW=(int)(picture.Image.Width*scale),shownH=(int)(picture.Image.Height*scale);
            int offsetX=(picture.ClientSize.Width-shownW)/2,offsetY=(picture.ClientSize.Height-shownH)/2;
            int imageX=(int)((location.X-offsetX)/Math.Max(scale,0.0001));int imageY=(int)((location.Y-offsetY)/Math.Max(scale,0.0001));
            int x=(int)((double)imageX*sourceWidth/Math.Max(1,picture.Image.Width));
            int y=(int)((double)imageY*sourceHeight/Math.Max(1,picture.Image.Height));
            x=Math.Max(0,Math.Min(sourceWidth-1,x));y=Math.Max(0,Math.Min(sourceHeight-1,y));
            return new Point(x,y);
        }

        Response SendScreenWithLogonFallback(string ip,string secret)
        {
            try
            {
                var normal=Protocol.Send(ip,Protocol.Make("screen","",secret));
                if(normal!=null && normal.Ok && !string.IsNullOrEmpty(normal.ScreenImageBase64))return normal;
            }
            catch { }
            try { return Protocol.SendAdmin(ip,Protocol.MakeAdmin("logoncapture","",secret)); }
            catch(Exception ex) { return new Response{Ok=false,Message="Cliente interativo indisponível e captura da tela de entrada não respondeu: "+ex.Message,DesktopName="Winlogon",SecureDesktopDetected=true}; }
        }
        Response SendInputWithLogonFallback(string ip,string secret,RemoteInputRequest input)
        {
            string json=SerializeRemoteInput(input,secret);
            try
            {
                var normal=Protocol.Send(ip,Protocol.Make("remoteinput",json,secret));
                if(normal!=null && normal.Ok)return normal;
            }
            catch { }
            try
            {
                input.Desktop="Winlogon";
                json=SerializeRemoteInput(input,secret);
                return Protocol.SendAdmin(ip,Protocol.MakeAdmin("logoninput",json,secret));
            }
            catch(Exception ex) { return new Response{Ok=false,Message="Entrada normal indisponível e serviço de logon não respondeu: "+ex.Message}; }
        }
        string SerializeRemoteInput(RemoteInputRequest input,string secret)
        {
            if(input!=null && input.Type=="text" && !string.IsNullOrEmpty(input.Text) && !input.TextEncrypted)
            {
                input.Text=Protocol.EncryptRemoteInputText(input.Text,secret);
                input.TextEncrypted=true;
            }
            return Protocol.Json.Serialize(input);
        }

        void SendRemoteInput(PcInfo pc,string secret,RemoteInputRequest input,bool showErrors)
        {
            try
            {
                var response=Protocol.Send(pc.IP,Protocol.Make("remoteinput",SerializeRemoteInput(input,secret),secret));
                if(showErrors&&!response.Ok)UiMessage.Show(response.Message,"Controle remoto");
            }
            catch(Exception ex){if(showErrors)UiMessage.Show("Não foi possível enviar a entrada: "+ex.Message,"Controle remoto");}
        }

        sealed class UploadItem
        {
            public string Source;
            public string Relative;
            public long Length;
        }
        Form RemoteDialog(string title,int width,int height)
        {
            Rectangle workArea=Screen.FromControl(this).WorkingArea;
            int availableWidth=Math.Max(640,workArea.Width-32);
            int availableHeight=Math.Max(420,workArea.Height-48);
            int dialogWidth=Math.Min(width,availableWidth);
            int dialogHeight=Math.Min(height,availableHeight);
            var dialog=new Form{Text=title,Size=new Size(dialogWidth,dialogHeight),
                MinimumSize=new Size(Math.Min(660,dialogWidth),Math.Min(430,dialogHeight)),
                MaximumSize=new Size(availableWidth,availableHeight),
                StartPosition=FormStartPosition.CenterParent,BackColor=Palette.Background,
                ForeColor=Palette.Text,Font=new Font("Segoe UI",9f),AutoScaleMode=AutoScaleMode.Dpi};
            ModernTitleBar.Attach(dialog);
            return dialog;
        }
        TextBox RemoteOutput()
        {
            return new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,
                WordWrap=false,Font=new Font("Consolas",9.5f),Dock=DockStyle.Fill,
                BackColor=Palette.Surface,ForeColor=Palette.Text,BorderStyle=BorderStyle.FixedSingle,
                MaxLength=1000000};
        }
        void OpenCmdDialog(PcInfo[] targets)
        {
            if(targets.Length==0){UiMessage.Show("Selecione um ou mais computadores.","Comando CMD");return;}
            if(key.Text.Trim().Length<20){UiMessage.Show("Configure a chave compartilhada antes de enviar comandos.");return;}
            using(var dlg=RemoteDialog("Comando CMD — LabComandos",1000,600))
            {
                var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=6,Padding=new Padding(15)};
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,39));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,48));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,30));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,41));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,31));
                dlg.Controls.Add(layout);
                var caption=new Label{Text="Executar em "+targets.Length+" computador(es) — como usuário conectado",
                    Dock=DockStyle.Fill,ForeColor=Palette.Text,TextAlign=ContentAlignment.MiddleLeft,
                    Font=new Font("Segoe UI",11f,FontStyle.Bold)};
                layout.Controls.Add(caption,0,0);
                var command=new TextBox{Dock=DockStyle.Fill,BackColor=Palette.Raised,ForeColor=Palette.Text,
                    BorderStyle=BorderStyle.FixedSingle,Font=new Font("Consolas",11),Text="ipconfig",Margin=new Padding(0,5,0,7)};
                layout.Controls.Add(command,0,1);
                var adminMode=new CheckBox{Text="Executar como administrador (serviço SYSTEM)",AutoSize=true,Checked=false,ForeColor=Palette.Text,Margin=new Padding(0,5,0,0)};
                layout.Controls.Add(adminMode,0,2);
                adminMode.CheckedChanged+=(s,e)=>caption.Text="Executar em "+targets.Length+" computador(es) — "+(adminMode.Checked?"modo administrador (SYSTEM)":"como usuário conectado");
                var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,AutoScroll=true};
                var run=Button("Executar CMD",null,true);run.Width=112;run.Height=28;
                var interval=new TextBox{Text="30",Width=42,Height=26,MaxLength=5,TextAlign=HorizontalAlignment.Center,Margin=new Padding(3,3,2,3),BackColor=Palette.Raised,ForeColor=Palette.Text};
                var minutesLabel=new Label{Text="min",AutoSize=true,ForeColor=Palette.Text,TextAlign=ContentAlignment.MiddleCenter,Margin=new Padding(0,12,4,0)};
                var timerOn=Button("Temporizador ON",null,false);timerOn.Width=112;timerOn.Height=28;
                // Declare o rótulo antes dos eventos que o utilizam.
                var timerState=new Label{Text="Estado: OFF",AutoSize=true,ForeColor=Palette.Muted,TextAlign=ContentAlignment.MiddleCenter,Margin=new Padding(3,9,3,0)};
                var timerOff=Button("Temporizador OFF",(s,e)=>{StopCmdRepeatTimer();timerState.Text="Estado: OFF";timerState.ForeColor=Palette.Muted;},false);timerOff.Width=116;timerOff.Height=28;
                var saveShortcut=Button("Salvar comando",(s,e)=>SaveCurrentCommand(command.Text));
                saveShortcut.Width=120;saveShortcut.Height=28;
                var savedShortcuts=Button("Meus comandos",(s,e)=>OpenSavedCommandsDialog(command));
                savedShortcuts.Width=112;savedShortcuts.Height=28;
                var close=Button("Fechar",(s,e)=>dlg.Close());close.Width=75;close.Height=28;
                actions.Controls.Add(run);actions.Controls.Add(interval);actions.Controls.Add(minutesLabel);
                actions.Controls.Add(timerOn);actions.Controls.Add(timerOff);actions.Controls.Add(timerState);actions.Controls.Add(saveShortcut);
                actions.Controls.Add(savedShortcuts);actions.Controls.Add(close);
                layout.Controls.Add(actions,0,3);
                var output=RemoteOutput();layout.Controls.Add(output,0,4);
                var tip=new Label{Text="Tempo máximo: 15 segundos por comando. Saída limitada a 24 KB por computador.",
                    Dock=DockStyle.Fill,ForeColor=Palette.Muted,TextAlign=ContentAlignment.MiddleLeft};
                layout.Controls.Add(tip,0,5);
                timerOn.Click+=(s,e)=>
                {
                    int mins;
                    if(!int.TryParse(interval.Text.Trim(),out mins)||mins<1||mins>1440){UiMessage.Show("Informe um intervalo entre 1 e 1440 minutos.","Temporizador");return;}
                    string cmd=command.Text.Trim();if(cmd.Length==0||cmd.Length>2000){UiMessage.Show("Informe um comando de até 2.000 caracteres.","Temporizador");return;}
                    if(cmdRepeatTargets!=null){UiMessage.Show("Já existe um temporizador ativo. Desative-o antes de iniciar outro.","Temporizador");return;}
                    StartCmdRepeatTimer(targets,cmd,key.Text.Trim(),mins,adminMode.Checked);
                    timerState.Text="Estado: ON";timerState.ForeColor=Palette.Muted;
                    UiMessage.Show(this,"Temporizador ativado. O comando será repetido a cada "+mins+" minuto(s), mesmo após fechar esta janela. Para parar, abra Comando CMD e clique em Temporizador OFF.","Temporizador ativado",MessageBoxButtons.OK,MessageBoxIcon.Information);
                };
                run.Click+=async(s,e)=>
                {
                    string cmd=command.Text.Trim();
                    if(cmd.Length==0||cmd.Length>2000){UiMessage.Show("Informe um comando de até 2.000 caracteres.");return;}
                    if(UiMessage.Show(dlg,"Executar este comando nos "+targets.Length+" PCs selecionados?\nModo: "+(adminMode.Checked?"ADMINISTRADOR (SYSTEM)":"USUÁRIO CONECTADO")+"\n\n"+cmd,
                        "Confirmar execução",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
                    run.Enabled=false;command.Enabled=false;adminMode.Enabled=false;timerOn.Enabled=false;saveShortcut.Enabled=false;savedShortcuts.Enabled=false;output.Clear();
                    string secret=key.Text.Trim();
                    try
                    {
                        // Envio em segundo plano com concorrência limitada: evita abrir dezenas de
                        // conexões simultâneas e mantém a interface do Master livre.
                        var gate=new SemaphoreSlim(6);
                        var results=await Task.WhenAll(targets.Select(async pc=>
                        {
                            await gate.WaitAsync();
                            try
                            {
                                var result=await Task.Run(()=>Protocol.Send(pc.IP,Protocol.Make(adminMode.Checked?"cmdadmin":"cmd",cmd,secret)));
                                return new {Pc=pc,Result=result,Error=(string)null};
                            }
                            catch(Exception ex){return new {Pc=pc,Result=(Response)null,Error=ex.Message};}
                            finally{gate.Release();}
                        }));
                        gate.Dispose();
                        foreach(var item in results)
                        {
                            if(item.Result!=null)
                            {
                                SetPcAuthenticationStatus(item.Pc,item.Result);
                                item.Pc.Online=!item.Pc.ClockIssue&&!item.Pc.AuthenticationIssue;
                                if(!string.IsNullOrWhiteSpace(item.Result.Computer))item.Pc.Name=item.Result.Computer;
                            }
                            else {item.Pc.Online=false;SetPcAuthenticationStatus(item.Pc,null);}
                            string msg=item.Result!=null?DescribeAuthenticationError(item.Result):item.Error;
                            if(item.Result!=null&&msg=="Comando desconhecido")msg="Cliente desatualizado. Instale o Cliente v1.9.9 para CMD.";
                            string line="===== "+item.Pc.DisplayName+" ("+item.Pc.IP+") "+
                                (item.Result!=null&&item.Result.Ok?"OK":"ERRO")+" =====\r\n"+msg+"\r\n\r\n";
                            if(!output.IsDisposed)output.AppendText(line);
                            Log("cmd — "+item.Pc.IP+" — "+(item.Result!=null&&item.Result.Ok?"OK":"ERRO"));
                        }
                        SaveDevices();Render();
                    }
                    finally {if(!dlg.IsDisposed){run.Enabled=true;command.Enabled=true;adminMode.Enabled=true;timerOn.Enabled=true;saveShortcut.Enabled=true;savedShortcuts.Enabled=true;}}
                };
                dlg.AcceptButton=run;
                dlg.ShowDialog(this);
            }
        }

        sealed class ProgramInventoryResult
        {
            public PcInfo Pc;
            public List<InstalledProgram> Programs=new List<InstalledProgram>();
            public string Error;
        }
        sealed class UninstallChoice
        {
            public string DisplayName,Version,Publisher;
            public Dictionary<string,List<InstalledProgram>> PerPc=new Dictionary<string,List<InstalledProgram>>(StringComparer.OrdinalIgnoreCase);
            public int QuietCount { get { return PerPc.Values.Count(list=>list.Any(x=>x.QuietAvailable)); } }
        }
        void OpenUninstallProgramsDialog(PcInfo[] targets)
        {
            if(targets==null||targets.Length==0){UiMessage.Show("Selecione um ou mais computadores para consultar os programas.","Desinstalar programas");return;}
            string secret=key.Text.Trim();if(secret.Length<20){UiMessage.Show("Configure a chave compartilhada antes de consultar os Clientes.","Desinstalar programas");return;}
            using(var dlg=RemoteDialog("Desinstalar programas — LabComandos",1040,690))
            {
                var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new Padding(12)};
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,52));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent,58));layout.RowStyles.Add(new RowStyle(SizeType.Percent,42));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,43));dlg.Controls.Add(layout);
                var heading=new Label{Dock=DockStyle.Fill,Text="Inventário de programas de "+targets.Length+" computador(es) selecionado(s). Consulta as entradas de desinstalação de 32 e 64 bits.",ForeColor=Palette.Muted,TextAlign=ContentAlignment.MiddleLeft};layout.Controls.Add(heading,0,0);
                var searchRow=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,100));searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
                searchRow.Controls.Add(new Label{Text="Filtrar:",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,ForeColor=Palette.Text},0,0);
                var search=new TextBox{Dock=DockStyle.Fill,BackColor=Palette.Raised,ForeColor=Palette.Text,BorderStyle=BorderStyle.FixedSingle};searchRow.Controls.Add(search,1,0);layout.Controls.Add(searchRow,0,1);
                var grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoGenerateColumns=false,BackgroundColor=Palette.Surface,BorderStyle=BorderStyle.FixedSingle,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
                grid.EnableHeadersVisualStyles=false;grid.ColumnHeadersDefaultCellStyle.BackColor=Palette.Raised;grid.ColumnHeadersDefaultCellStyle.ForeColor=Palette.Text;grid.DefaultCellStyle.BackColor=Palette.Surface;grid.DefaultCellStyle.ForeColor=Palette.Text;grid.DefaultCellStyle.SelectionBackColor=Palette.Selection;grid.DefaultCellStyle.SelectionForeColor=Palette.Text;grid.AlternatingRowsDefaultCellStyle.BackColor=Palette.Stripe;
                grid.Columns.Add(new DataGridViewTextBoxColumn{Name="name",HeaderText="Programa",FillWeight=34});grid.Columns.Add(new DataGridViewTextBoxColumn{Name="version",HeaderText="Versão",FillWeight=13});grid.Columns.Add(new DataGridViewTextBoxColumn{Name="publisher",HeaderText="Fabricante",FillWeight=23});grid.Columns.Add(new DataGridViewTextBoxColumn{Name="pcs",HeaderText="PCs onde existe",FillWeight=13});grid.Columns.Add(new DataGridViewTextBoxColumn{Name="quiet",HeaderText="Modo silencioso",FillWeight=15});layout.Controls.Add(grid,0,2);
                var output=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BackColor=Palette.Surface,ForeColor=Palette.Text,BorderStyle=BorderStyle.FixedSingle,Font=new Font("Consolas",9f),Text="Consultando inventário..."};layout.Controls.Add(output,0,3);
                // A execução remota continua mesmo se esta janela for fechada.
                Action<string> appendOutput = message =>
                {
                    if(dlg.IsDisposed || output.IsDisposed || !output.IsHandleCreated)return;
                    try
                    {
                        if(output.InvokeRequired)
                        {
                            output.BeginInvoke(new Action(() =>
                            {
                                if(!dlg.IsDisposed && !output.IsDisposed && output.IsHandleCreated)
                                    output.AppendText(message);
                            }));
                        }
                        else output.AppendText(message);
                    }
                    catch(ObjectDisposedException) { }
                    catch(InvalidOperationException) { }
                };
                Action clearOutput = () =>
                {
                    if(dlg.IsDisposed || output.IsDisposed || !output.IsHandleCreated)return;
                    try
                    {
                        if(output.InvokeRequired)output.BeginInvoke(new Action(()=>{if(!dlg.IsDisposed&&!output.IsDisposed)output.Clear();}));
                        else output.Clear();
                    }
                    catch(ObjectDisposedException) { }
                    catch(InvalidOperationException) { }
                };
                var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.LeftToRight,WrapContents=false};var uninstall=Button("Desinstalar nos PCs selecionados",null,true);uninstall.Width=250;var refresh=Button("Consultar novamente",null);refresh.Width=160;var close=Button("Fechar",(a,b)=>dlg.Close());close.Width=100;buttons.Controls.Add(uninstall);buttons.Controls.Add(refresh);buttons.Controls.Add(close);layout.Controls.Add(buttons,0,4);
                var inventories=new List<ProgramInventoryResult>();var choices=new List<UninstallChoice>();bool loading=false,working=false;
                Action renderGrid=()=> { };
                renderGrid=() =>
                {
                    if(dlg.IsDisposed || grid.IsDisposed || heading.IsDisposed)return;
                    string filter=(search.Text??"").Trim();grid.Rows.Clear();
                    foreach(var item in choices.Where(x=>filter.Length==0||x.DisplayName.IndexOf(filter,StringComparison.CurrentCultureIgnoreCase)>=0||x.Publisher.IndexOf(filter,StringComparison.CurrentCultureIgnoreCase)>=0||x.Version.IndexOf(filter,StringComparison.CurrentCultureIgnoreCase)>=0).OrderBy(x=>x.DisplayName,StringComparer.CurrentCultureIgnoreCase))
                    {
                        int row=grid.Rows.Add(item.DisplayName,item.Version,item.Publisher,item.PerPc.Count+"/"+targets.Length,item.QuietCount+"/"+item.PerPc.Count);
                        grid.Rows[row].Tag=item;
                    }
                    heading.Text="Inventário de "+targets.Length+" computador(es) selecionado(s) · "+choices.Count+" programa(s) distintos. A mesma seleção será aplicada a cada PC onde o programa estiver instalado.";
                };
                Func<Task> load=async () =>
                {
                    if(loading||working||dlg.IsDisposed)return;loading=true;refresh.Enabled=false;uninstall.Enabled=false;clearOutput();appendOutput("Consultando "+targets.Length+" computador(es)...\r\n");
                    try
                    {
                        var results=await Task.WhenAll(targets.Select(async pc=>
                        {
                            var result=new ProgramInventoryResult{Pc=pc};
                            try
                            {
                                var response=await Task.Run(()=>Protocol.Send(pc.IP,Protocol.Make("installedprograms","",secret)));
                                if(!response.Ok)result.Error=response.Message;
                                else if(!string.IsNullOrWhiteSpace(response.Data))result.Programs=Protocol.Json.Deserialize<List<InstalledProgram>>(response.Data)??new List<InstalledProgram>();
                                else result.Error="O Cliente não retornou o inventário. Atualize o Cliente.";
                            }
                            catch(Exception ex){result.Error=ex.Message;}
                            return result;
                        }));
                        inventories.Clear();inventories.AddRange(results);choices.Clear();
                        foreach(var inv in inventories)
                        {
                            if(inv.Error!=null){appendOutput(inv.Pc.DisplayName+" ("+inv.Pc.IP+"): FALHA — "+inv.Error+"\r\n");continue;}
                            appendOutput(inv.Pc.DisplayName+" ("+inv.Pc.IP+"): "+inv.Programs.Count+" entradas.\r\n");
                            foreach(var app in inv.Programs)
                            {
                                string name=(app.DisplayName??"").Trim(),version=(app.Version??"").Trim(),publisher=(app.Publisher??"").Trim();
                                string identity=name.ToUpperInvariant()+"\u001f"+version.ToUpperInvariant()+"\u001f"+publisher.ToUpperInvariant();
                                var choice=choices.FirstOrDefault(x=>String.Equals(x.DisplayName+"\u001f"+x.Version+"\u001f"+x.Publisher,identity,StringComparison.OrdinalIgnoreCase));
                                if(choice==null){choice=new UninstallChoice{DisplayName=name,Version=version,Publisher=publisher};choices.Add(choice);}
                                List<InstalledProgram> perPc;
                                if(!choice.PerPc.TryGetValue(inv.Pc.IP,out perPc)){perPc=new List<InstalledProgram>();choice.PerPc.Add(inv.Pc.IP,perPc);}
                                if(!perPc.Any(x=>x.Hive==app.Hive&&x.View==app.View&&x.SubKey==app.SubKey))perPc.Add(app);
                            }
                        }
                        renderGrid();
                    }
                    catch(Exception ex){appendOutput("Falha ao consultar inventário: "+ex.Message+"\r\n");}
                    finally{loading=false;if(!dlg.IsDisposed){refresh.Enabled=true;uninstall.Enabled=true;}}
                };
                search.TextChanged+=(a,b)=>renderGrid();refresh.Click+=async(a,b)=>await load();
                uninstall.Click+=async(a,b)=>
                {
                    if(grid.SelectedRows.Count==0||!(grid.SelectedRows[0].Tag is UninstallChoice)){UiMessage.Show("Selecione um programa na lista.","Desinstalar programas");return;}
                    var choice=(UninstallChoice)grid.SelectedRows[0].Tag;
                    var available=targets.Count(pc=>choice.PerPc.ContainsKey(pc.IP));
                    if(available==0){UiMessage.Show("Esse programa não foi encontrado nos computadores consultados.","Desinstalar programas");return;}
                    string prompt="Programa: "+choice.DisplayName+(choice.Version.Length>0?"\nVersão: "+choice.Version:"")+"\nFabricante: "+(choice.Publisher.Length>0?choice.Publisher:"não informado")+"\nEncontrado em "+available+" de "+targets.Length+" computador(es).\n\nO LabComandos executará desinstalações silenciosas conhecidas. Quando não houver método silencioso, o desinstalador normal será aberto na sessão do usuário e poderá solicitar confirmação UAC. Entradas de máquina (HKLM) serão validadas pelo Serviço Administrativo; a elevação será solicitada pelo Windows na área de trabalho do cliente. Entradas por usuário (HKCU) continuarão na sessão do usuário.\n\nDepois, consulte novamente o inventário para confirmar quais computadores ainda registram o programa. Nenhuma pasta, serviço, driver ou registro será apagado à força.\n\nDeseja continuar?";
                    var modeChoice=UiMessage.Show(dlg,prompt,"Confirmar desinstalação em vários computadores",MessageBoxButtons.YesNo,MessageBoxIcon.Warning);
                    if(modeChoice!=DialogResult.Yes)return;
                    working=true;uninstall.Enabled=false;refresh.Enabled=false;clearOutput();appendOutput("Desinstalação inteligente em lote: "+choice.DisplayName+"\r\nComputadores selecionados: "+targets.Length+"\r\nEncontrado em: "+available+"\r\n\r\n");
                    try
                    {
                        // Filtra ANTES de criar tarefas de rede: somente PCs cujo inventário
                        // contém esta entrada recebem o comando uninstallprogram.
                        var eligibleTargets=targets.Where(pc=>choice.PerPc.ContainsKey(pc.IP)).ToArray();
                        var skippedTargets=targets.Where(pc=>!choice.PerPc.ContainsKey(pc.IP)).ToArray();
                        foreach(var pc in skippedTargets)
                            appendOutput(pc.DisplayName+" ("+pc.IP+"): IGNORADO — programa não consta no inventário; nenhum comando enviado.\r\n");
                        appendOutput("Enviando comandos somente para "+eligibleTargets.Length+" computador(es) com o programa instalado.\r\n\r\n");
                        var results=await Task.WhenAll(eligibleTargets.Select(async pc=>
                        {
                            List<InstalledProgram> apps;
                            if(!choice.PerPc.TryGetValue(pc.IP,out apps)||apps==null||apps.Count==0)
                                return new {Pc=pc,Text=pc.DisplayName+" ("+pc.IP+"): IGNORADO — nenhuma entrada válida no inventário.",Ok=false};
                            var messages=new List<string>();bool allOk=true;
                            foreach(var app in apps)
                            {
                                try
                                {
                                    var req=new UninstallProgramRequest{Hive=app.Hive,View=app.View,SubKey=app.SubKey};
                                    var response=await Task.Run(()=>(app.Hive=="LocalMachine" ? Protocol.SendAdmin(pc.IP,Protocol.MakeAdmin("uninstallprogram",Protocol.Json.Serialize(req),secret)) : Protocol.Send(pc.IP,Protocol.Make("uninstallprogram",Protocol.Json.Serialize(req),secret))));
                                    messages.Add((response.Ok?"OK — ":"ERRO — ")+response.Message);if(!response.Ok)allOk=false;
                                }
                                catch(Exception ex){messages.Add("FALHA DE REDE — "+ex.Message);allOk=false;}
                            }
                            return new {Pc=pc,Text=pc.DisplayName+" ("+pc.IP+"): "+string.Join(" | ",messages),Ok=allOk};
                        }));
                        foreach(var result in results){appendOutput(result.Text+"\r\n");Log("uninstallprogram — "+result.Text);}
                        appendOutput("\r\nLote concluído. Um assistente aberto não significa que a desinstalação terminou: finalize eventuais etapas no próprio computador remoto. Em seguida, clique em Consultar novamente para verificar o inventário de cada PC. O serviço não executa comandos arbitrários, não contorna diretivas de grupo e não abre assistentes invisíveis na sessão SYSTEM.");
                    }
                    finally{working=false;if(!dlg.IsDisposed){uninstall.Enabled=true;refresh.Enabled=true;}}
                };
                dlg.Shown+=async(a,b)=>await load();dlg.ShowDialog(this);
            }
        }

        List<UploadItem> CollectUploads(string[] selectedFiles,string selectedFolder)
        {
            var files=new List<UploadItem>();
            if(selectedFiles!=null)
            {
                foreach(var path in selectedFiles)
                    files.Add(new UploadItem{Source=path,Relative=Protocol.SafeRelativePath(Path.GetFileName(path)),Length=new FileInfo(path).Length});
            }
            else if(!string.IsNullOrWhiteSpace(selectedFolder))
            {
                string parent=selectedFolder.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
                string baseName=Protocol.SafeRelativePath(Path.GetFileName(parent));
                foreach(var path in Directory.EnumerateFiles(parent,"*",SearchOption.AllDirectories))
                {
                    var rel=path.Substring(parent.Length).TrimStart(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
                    files.Add(new UploadItem{Source=path,Relative=Protocol.SafeRelativePath(Path.Combine(baseName,rel)),Length=new FileInfo(path).Length});
                    if(files.Count>Protocol.MaxBatchFiles)throw new IOException("Máximo de 500 arquivos por lote.");
                }
            }
            if(files.Count==0)throw new IOException("Nenhum arquivo foi selecionado.");
            if(files.Count>Protocol.MaxBatchFiles)throw new IOException("Máximo de 500 arquivos por lote.");
            long total=0;
            foreach(var file in files)
            {
                if(file.Length>Protocol.MaxFileBytes)throw new IOException("Arquivo acima de 200 MB: "+Path.GetFileName(file.Source));
                total=checked(total+file.Length);
                if(total>Protocol.MaxBatchBytes)throw new IOException("O lote excede o limite de 1 GB.");
            }
            return files;
        }
        void OpenSendDialog(PcInfo[] targets)
        {
            if(targets.Length==0){UiMessage.Show("Selecione os computadores que receberão os arquivos.");return;}
            if(key.Text.Trim().Length<20){UiMessage.Show("Configure a chave compartilhada.");return;}
            using(var dlg=RemoteDialog("Enviar arquivos — LabComandos",875,620))
            {
                var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=8,Padding=new Padding(15)};
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,42));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,37));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,29));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
                dlg.Controls.Add(layout);
                layout.Controls.Add(new Label{Text="Enviar para "+targets.Length+" computador(es)",Dock=DockStyle.Fill,
                    Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Palette.Text,
                    TextAlign=ContentAlignment.MiddleLeft},0,0);
                var modes=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};
                var filesMode=new RadioButton{Text="Arquivos deste PC",Checked=true,AutoSize=true,ForeColor=Palette.Text,Margin=new Padding(4,7,18,0)};
                var folderMode=new RadioButton{Text="Pasta deste PC",AutoSize=true,ForeColor=Palette.Text,Margin=new Padding(4,7,18,0)};
                var shareMode=new RadioButton{Text=@"Caminho de rede (\\servidor\ensino)",AutoSize=true,ForeColor=Palette.Text,Margin=new Padding(4,7,0,0)};
                modes.Controls.Add(filesMode);modes.Controls.Add(folderMode);modes.Controls.Add(shareMode);layout.Controls.Add(modes,0,1);
                var sourceLine=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};
                sourceLine.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
                sourceLine.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,134));
                var source=new TextBox{Dock=DockStyle.Fill,ReadOnly=true,BackColor=Palette.Raised,ForeColor=Palette.Text,
                    BorderStyle=BorderStyle.FixedSingle,Margin=new Padding(0,5,8,5)};
                var browse=Button("Procurar...",null);browse.Dock=DockStyle.Fill;
                sourceLine.Controls.Add(source,0,0);sourceLine.Controls.Add(browse,1,0);
                layout.Controls.Add(sourceLine,0,2);
                layout.Controls.Add(new Label{Text="Destino: Documentos\\LabComandos\\Recebidos do usuário conectado no Cliente",
                    ForeColor=Palette.Muted,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft},0,3);
                var operations=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};
                var send=Button("Enviar",null,true);send.Width=130;send.Height=32;
                var cancel=Button("Fechar",null);cancel.Width=125;cancel.Height=32;
                operations.Controls.Add(send);operations.Controls.Add(cancel);layout.Controls.Add(operations,0,4);
                var output=RemoteOutput();layout.Controls.Add(output,0,5);
                var progress=new ProgressBar{Dock=DockStyle.Fill,Minimum=0,Maximum=100,Style=ProgressBarStyle.Continuous};layout.Controls.Add(progress,0,6);
                var note=new Label{Text="Até 200 MB por arquivo, 500 arquivos / 1 GB por lote. Transferência pela rede local sem criptografia TLS.",
                    ForeColor=Palette.Muted,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};layout.Controls.Add(note,0,7);
                string[] localFiles=null;string localFolder=null;
                Action updateMode=()=>
                {
                    bool share=shareMode.Checked;
                    source.ReadOnly=!share;
                    browse.Enabled=!share;
                    localFiles=null;localFolder=null;
                    source.Text=share?@"\\servidor\ensino":"";
                };
                filesMode.CheckedChanged+=(s,e)=>{if(filesMode.Checked)updateMode();};
                folderMode.CheckedChanged+=(s,e)=>{if(folderMode.Checked)updateMode();};
                shareMode.CheckedChanged+=(s,e)=>{if(shareMode.Checked)updateMode();};
                browse.Click+=(s,e)=>
                {
                    if(filesMode.Checked)
                    {
                        using(var pick=new OpenFileDialog{Title="Escolher arquivos para enviar",Multiselect=true,CheckFileExists=true})
                            if(pick.ShowDialog(dlg)==DialogResult.OK)
                            {localFiles=pick.FileNames;localFolder=null;source.Text=localFiles.Length+" arquivo(s) — "+Path.GetDirectoryName(localFiles[0]);}
                    }
                    else if(folderMode.Checked)
                    {
                        using(var pick=new FolderBrowserDialog{Description="Escolha a pasta a transferir, incluindo subpastas"})
                            if(pick.ShowDialog(dlg)==DialogResult.OK)
                            {localFolder=pick.SelectedPath;localFiles=null;source.Text=localFolder;}
                    }
                };
                CancellationTokenSource cancellation=null;
                bool running=false;
                cancel.Click+=(s,e)=>
                {
                    if(running){if(cancellation!=null)cancellation.Cancel();cancel.Enabled=false;cancel.Text="Cancelando...";}
                    else dlg.Close();
                };
                // Fechar a janela apenas desanexa a interface. O cancelamento é explícito pelo botão.
                send.Click+=async(s,e)=>
                {
                    List<UploadItem> items=null;
                    string shareSource=null;
                    if(shareMode.Checked)
                    {
                        shareSource=source.Text.Trim();
                        if(!shareSource.StartsWith(@"\\",StringComparison.Ordinal))
                        {UiMessage.Show("Informe um caminho UNC, como \\\\servidor\\ensino\\atividade.");return;}
                    }
                    else
                    {
                        try{items=CollectUploads(localFiles,localFolder);}
                        catch(Exception ex){UiMessage.Show(ex.Message,"Arquivos",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
                    }
                    string about=shareMode.Checked?("Copiar da rede "+shareSource):
                        ("Enviar "+items.Count+" arquivo(s)");
                    if(UiMessage.Show(dlg,about+" para "+targets.Length+" PC(s)?\nDestino: Documentos\\LabComandos\\Recebidos. Arquivos com mesmo nome serão substituídos.",
                        "Confirmar transferência",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
                    if(cancellation!=null)cancellation.Dispose();
                    cancellation=new CancellationTokenSource();
                    running=true;send.Enabled=false;browse.Enabled=false;cancel.Text="Cancelar envio";
                    string secret=key.Text.Trim();output.Clear();
                    int done=0,total=shareMode.Checked?targets.Length:items.Count*targets.Length;
                    progress.Maximum=Math.Max(1,total);progress.Value=0;
                    try
                    {
                        foreach(var pc in targets)
                        {
                            cancellation.Token.ThrowIfCancellationRequested();
                            if(shareMode.Checked)
                            {
                                Response reply=null;string error=null;
                                try{reply=await Task.Run(()=>Protocol.Send(pc.IP,Protocol.Make("copyshare",Protocol.Json.Serialize(new ShareCopyRequest{Source=shareSource}),secret)));}
                                catch(Exception ex){error=ex.Message;}
                                if(reply!=null){pc.Online=true;if(!string.IsNullOrWhiteSpace(reply.Computer))pc.Name=reply.Computer;}
                                else pc.Online=false;
                                if(!dlg.IsDisposed && !output.IsDisposed && output.IsHandleCreated)output.AppendText(pc.IP+": "+(reply==null?"FALHA — "+error:(reply.Ok?"OK — ":"ERRO — ")+(reply.Message=="Comando desconhecido"?"Cliente desatualizado: atualize para v1.9.9.":reply.Message))+"\r\n");
                                Log("copyshare — "+pc.IP+" — "+(reply!=null&&reply.Ok?"OK":"ERRO"));
                                done++;if(!dlg.IsDisposed && !progress.IsDisposed)progress.Value=Math.Min(progress.Maximum,done);
                            }
                            else
                            {
                                foreach(var item in items)
                                {
                                    cancellation.Token.ThrowIfCancellationRequested();
                                    Response reply=null;string error=null;
                                    try{reply=await Task.Run(()=>Protocol.Upload(pc.IP,item.Source,item.Relative,secret,cancellation.Token));}
                                    catch(OperationCanceledException){throw;}
                                    catch(Exception ex){error=ex.Message;}
                                    if(reply!=null){pc.Online=true;if(!string.IsNullOrWhiteSpace(reply.Computer))pc.Name=reply.Computer;}
                                    else pc.Online=false;
                                    if(!dlg.IsDisposed && !output.IsDisposed && output.IsHandleCreated)output.AppendText(pc.IP+" / "+item.Relative+": "+
                                        (reply==null?"FALHA — "+error:(reply.Ok?"OK — ":"ERRO — ")+(reply.Message=="Comando desconhecido"?"Cliente desatualizado: atualize para v1.9.9.":reply.Message))+"\r\n");
                                    Log("upload — "+pc.IP+" — "+(reply!=null&&reply.Ok?"OK":"ERRO")+" — "+item.Relative);
                                    done++;if(!dlg.IsDisposed && !progress.IsDisposed)progress.Value=Math.Min(progress.Maximum,done);
                                }
                            }
                        }
                    }
                    catch(OperationCanceledException){if(!dlg.IsDisposed && !output.IsDisposed && output.IsHandleCreated)output.AppendText("Transferência cancelada.\r\n");}
                    catch(Exception ex){if(!dlg.IsDisposed && !output.IsDisposed && output.IsHandleCreated)output.AppendText("Erro inesperado: "+ex.Message+"\r\n");}
                    finally
                    {
                        running=false;
                        if(!dlg.IsDisposed){send.Enabled=true;browse.Enabled=!shareMode.Checked;cancel.Enabled=true;cancel.Text="Fechar";}
                        SaveDevices();Render();
                    }
                };
                dlg.ShowDialog(this);
            }
        }
    }
}
