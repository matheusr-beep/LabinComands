using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;
using LabComandos;

namespace LabCliente
{
    // Serviço restrito: desinstala somente entradas HKLM registradas e caminhos locais protegidos.
    // Quando não há modo silencioso conhecido, pode abrir o desinstalador normal na sessão interativa.
    // Não aceita shell, caminho ou argumentos arbitrários enviados pela rede.
    internal sealed class AdminService : ServiceBase
    {
        const int Port = Protocol.AdminPort;
        TcpListener listener; Thread worker; volatile bool stopping;
        readonly ConcurrentDictionary<string,long> nonces = new ConcurrentDictionary<string,long>();
        readonly object nonceLock = new object();
        readonly object secureCaptureLock = new object();
        readonly object secureInputLock = new object();
        string key;
        string clientKey;
        string nonceFile = Path.Combine(ClientDeployment.AdminRoot, "used-nonces.log");
        AdminService() { ServiceName = "LabComandosAdmin"; CanStop = true; AutoLog = true; }
        internal static void Run() { ServiceBase.Run(new AdminService()); }
        protected override void OnStart(string[] args)
        {
            ClientDeployment.GetOrCreateClientIdentity();
            key = File.ReadAllText(ClientDeployment.AdminKey, Encoding.UTF8).Trim();
            clientKey = File.ReadAllText(ClientDeployment.CommonKey, Encoding.UTF8).Trim();
            if (key.Length < 20 || clientKey.Length < 20) throw new InvalidOperationException("Chaves do Serviço Administrativo ausentes ou inválidas.");
            // O serviço executa como SYSTEM: atualiza a regra UDP de descoberta também
            // em Clientes já instalados que recebem a atualização sem reparo manual.
            try { FirewallConfiguration.Configure(false); } catch { }
            LoadNonces();
            listener = new TcpListener(IPAddress.Any, Port); listener.Start(32);
            stopping = false; worker = new Thread(AcceptLoop); worker.IsBackground = true; worker.Start();
        }
        protected override void OnStop() { stopping = true; try { listener.Stop(); } catch { } if (worker != null) worker.Join(3000); }
        void AcceptLoop()
        {
            while (!stopping) { try { TcpClient c=listener.AcceptTcpClient(); ThreadPool.QueueUserWorkItem(_=>Handle(c)); } catch { if(!stopping) Thread.Sleep(500); } }
        }
        void Handle(TcpClient c)
        {
            using(c) try {
                c.ReceiveTimeout=15000; c.SendTimeout=15000;
                using(NetworkStream stream=c.GetStream()) using(StreamReader rd=new StreamReader(stream,Encoding.UTF8,false,4096,true)) using(StreamWriter wr=new StreamWriter(stream,new UTF8Encoding(false),4096,true){AutoFlush=true}) {
                    string line=rd.ReadLine(); if(string.IsNullOrEmpty(line)||line.Length>65536) return;
                    Packet packet=Protocol.Json.Deserialize<Packet>(line);
                    Response result;
                    bool secureRequest=packet!=null && (packet.Action=="securecapture" || packet.Action=="secureinput" || packet.Action=="cmdadmin");
                    bool logonRequest=packet!=null && (packet.Action=="logoncapture" || packet.Action=="logoninput");
                    bool loopback=false;
                    try { loopback=IPAddress.IsLoopback(((IPEndPoint)c.Client.RemoteEndPoint).Address); } catch { }
                    AuthenticationResult auth=secureRequest
                        ? (loopback?Protocol.VerifyAuthentication(packet,clientKey):AuthenticationResult.Invalid)
                        : logonRequest
                            ? (loopback?Protocol.VerifyAuthentication(packet,clientKey):Protocol.VerifyAuthentication(packet,key))
                            : Protocol.VerifyAuthentication(packet,key);
                    if(auth!=AuthenticationResult.Valid) result=Fail("Autenticação administrativa inválida, expirada ou origem não local.");
                    else if(packet.Action!="uninstallprogram" && packet.Action!="securecapture" && packet.Action!="secureinput" && packet.Action!="logoncapture" && packet.Action!="logoninput" && packet.Action!="cmdadmin") result=Fail("Operação não autorizada pelo Serviço Administrativo.");
                    else if(!ConsumeNonce(packet)) result=Fail("Solicitação repetida.");
                    else if(packet.Action=="cmdadmin") result=ExecuteAdminCmd(packet.Argument);
                    else if(packet.Action=="securecapture") result=CaptureSecureDesktop(false);
                    else if(packet.Action=="secureinput") result=SendSecureDesktopInput(packet.Argument,false);
                    else if(packet.Action=="logoncapture") result=CaptureSecureDesktop(true);
                    else if(packet.Action=="logoninput") result=SendSecureDesktopInput(packet.Argument,true);
                    else result=UninstallMachineProgram(packet.Argument);
                    result.Computer=Environment.MachineName; wr.WriteLine(Protocol.Json.Serialize(result));
                }
            } catch { }
        }

        Response ExecuteAdminCmd(string command)
        {
            if(string.IsNullOrWhiteSpace(command) || command.Length>2000 || command.IndexOf('\0')>=0)
                return Fail("Comando CMD inválido (máximo de 2.000 caracteres).");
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
                        if(output.Length+line.Length+prefix.Length+2>24576){truncated=true;return;}
                        output.Append(prefix).AppendLine(line);
                    }
                };
                using(var process=new Process())
                {
                    process.StartInfo=new ProcessStartInfo("cmd.exe","/d /c "+command)
                    {
                        UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,
                        RedirectStandardError=true,WorkingDirectory=Environment.SystemDirectory,
                        StandardOutputEncoding=Encoding.Default,StandardErrorEncoding=Encoding.Default
                    };
                    process.OutputDataReceived+=(s,e)=>append("",e.Data);
                    process.ErrorDataReceived+=(s,e)=>append("ERRO: ",e.Data);
                    process.Start();process.BeginOutputReadLine();process.BeginErrorReadLine();
                    if(!process.WaitForExit(15000))
                    {
                        try{process.Kill();process.WaitForExit(2000);}catch{}
                        return Fail("CMD administrativo excedeu 15 segundos; processo encerrado.\r\n"+output.ToString());
                    }
                    process.WaitForExit();
                    string result=output.ToString();
                    if(truncated)result+="\r\n[Saída truncada em 24 KB]";
                    if(result.Length==0)result="(sem saída)";
                    return new Response{Ok=process.ExitCode==0,Message="Executado pelo Serviço Administrativo (SYSTEM). Código de saída: "+process.ExitCode+"\r\n"+result};
                }
            }
            catch(Exception ex){return Fail("Falha ao executar CMD como administrador: "+ex.Message);}
        }

        void LoadNonces()
        {
            try { if(!File.Exists(nonceFile)) return; foreach(string line in File.ReadAllLines(nonceFile)) { string[] parts=line.Split('|'); long ts; if(parts.Length==2 && long.TryParse(parts[1],out ts) && parts[0].Length<=128) nonces.TryAdd(parts[0],ts); } }
            catch { throw new InvalidOperationException("Não foi possível carregar o registro antirrepetição do Serviço Administrativo."); }
        }
        bool ConsumeNonce(Packet packet)
        {
            lock(nonceLock)
            {
                if(nonces.ContainsKey(packet.Nonce)) return false;
                nonces[packet.Nonce]=packet.Timestamp;
                try { File.AppendAllText(nonceFile,packet.Nonce+"|"+packet.Timestamp.ToString(System.Globalization.CultureInfo.InvariantCulture)+Environment.NewLine,new UTF8Encoding(false)); }
                catch { long ignored; nonces.TryRemove(packet.Nonce,out ignored); return false; }
                if(nonces.Count>12000)
                {
                    long cutoff=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-600;
                    foreach(var item in nonces.ToArray()) if(item.Value<cutoff){long ignored;nonces.TryRemove(item.Key,out ignored);}
                    try { File.WriteAllLines(nonceFile,nonces.Select(x=>x.Key+"|"+x.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray(),new UTF8Encoding(false)); } catch { }
                }
                return true;
            }
        }
        static Response Fail(string s){return new Response{Ok=false,Message=s};}
        static Response Ok(string s){return new Response{Ok=true,Message=s};}

        // Captura pontual do desktop seguro no Windows 10. O serviço SYSTEM cria
        // um processo auxiliar SYSTEM na sessão do console, associado a WinSta0\Winlogon.
        // O auxiliar só grava um JPEG temporário se OpenInputDesktop confirmar Winlogon.
        Response CaptureSecureDesktop(bool requireLogonUi)
        {
            if(!Monitor.TryEnter(secureCaptureLock)) return Fail("Já existe uma captura do desktop seguro em andamento.");
            string temp = null;
            IntPtr sourceToken=IntPtr.Zero, primaryToken=IntPtr.Zero, environment=IntPtr.Zero;
            PROCESS_INFORMATION pi=new PROCESS_INFORMATION();
            try
            {
                Version windowsVersion = GetRealWindowsVersion();
                if(windowsVersion == null)
                    return Fail("Não foi possível identificar a versão real do Windows pelo RtlGetVersion.");
                if(windowsVersion.Major != 10 || windowsVersion.Build >= 22000)
                    return Fail("Esta etapa exige Windows 10 (build 10240 a 19045). Versão detectada pelo sistema: " + windowsVersion.ToString() + ".");
                uint session=WTSGetActiveConsoleSessionId();
                if(session==0xFFFFFFFF) return Fail("Nenhuma sessão de console ativa para captura UAC.");
                bool consentFound=IsSessionProcessRunning("consent",session);
                bool logonUiFound=IsSessionProcessRunning("LogonUI",session);
                if(requireLogonUi && !logonUiFound)
                    return Fail("A tela de entrada do Windows não foi detectada (LogonUI.exe ausente na sessão ativa); captura recusada.");
                if(!requireLogonUi && !consentFound)
                    return Fail("Nenhum processo consent.exe foi encontrado na sessão ativa; captura UAC recusada.");
                if(!OpenProcessToken(GetCurrentProcess(),TOKEN_QUERY|TOKEN_DUPLICATE|TOKEN_ASSIGN_PRIMARY|TOKEN_ADJUST_SESSIONID|TOKEN_ADJUST_PRIVILEGES,out sourceToken))
                    return Fail("Não foi possível abrir o token SYSTEM do serviço (erro "+Marshal.GetLastWin32Error()+").");
                if(!EnablePrivilege(sourceToken,"SeTcbPrivilege"))
                    return Fail("O Serviço Administrativo não conseguiu habilitar SeTcbPrivilege para associar o auxiliar à sessão (erro "+Marshal.GetLastWin32Error()+").");
                if(!EnablePrivilege(sourceToken,"SeAssignPrimaryTokenPrivilege") || !EnablePrivilege(sourceToken,"SeIncreaseQuotaPrivilege"))
                    return Fail("O Serviço Administrativo não conseguiu habilitar os privilégios de criação do processo (erro "+Marshal.GetLastWin32Error()+").");
                if(!DuplicateTokenEx(sourceToken,TOKEN_ALL_ACCESS,IntPtr.Zero,2,1,out primaryToken))
                    return Fail("Não foi possível duplicar o token SYSTEM (erro "+Marshal.GetLastWin32Error()+").");
                if(!SetTokenInformation(primaryToken,TokenSessionId,ref session,4))
                    return Fail("Não foi possível associar o auxiliar à sessão ativa (erro "+Marshal.GetLastWin32Error()+").");
                CreateEnvironmentBlock(out environment,primaryToken,false);

                string exe=Process.GetCurrentProcess().MainModule.FileName;
                temp=Path.Combine(ClientDeployment.AdminRoot,"secure-capture-"+Guid.NewGuid().ToString("N")+".jpg");
                string command="\""+exe+"\" --secure-desktop-capture \""+temp+"\"";
                StringBuilder mutable=new StringBuilder(command);
                STARTUPINFO si=new STARTUPINFO(); si.cb=Marshal.SizeOf(typeof(STARTUPINFO)); si.lpDesktop=@"winsta0\Winlogon";
                uint flags=environment!=IntPtr.Zero?CREATE_UNICODE_ENVIRONMENT:0;
                if(!CreateProcessAsUser(primaryToken,exe,mutable,IntPtr.Zero,IntPtr.Zero,false,flags,environment,
                    Path.GetDirectoryName(exe),ref si,out pi))
                    return Fail("O Windows não iniciou o auxiliar SYSTEM na área segura (erro "+Marshal.GetLastWin32Error()+").");
                uint wait=WaitForSingleObject(pi.hProcess,5000);
                if(wait!=WAIT_OBJECT_0)
                {
                    try{TerminateProcess(pi.hProcess,1);}catch{}
                    return Fail("O auxiliar de captura não respondeu em 5 segundos; a captura segura foi cancelada.");
                }
                uint exitCode;
                if(!GetExitCodeProcess(pi.hProcess,out exitCode) || exitCode!=0)
                    return Fail("O auxiliar não confirmou o desktop Winlogon (código "+exitCode+").");
                if(!File.Exists(temp)) return Fail("O auxiliar confirmou a sessão, mas não produziu uma imagem.");
                byte[] bytes=File.ReadAllBytes(temp);
                if(bytes.Length<128 || bytes.Length>8*1024*1024) return Fail("Imagem do desktop seguro inválida ou acima do limite.");
                int width=0,height=0;
                using(var image=System.Drawing.Image.FromFile(temp)){width=image.Width;height=image.Height;}
                return new Response{Ok=true,Message=requireLogonUi?"Tela de entrada do Windows capturada pelo auxiliar SYSTEM.":"UAC ativo — imagem capturada pelo auxiliar SYSTEM no Windows 10.",
                    Computer=Environment.MachineName,DesktopName="Winlogon",DesktopStatus=requireLogonUi?"Tela de login/bloqueio capturada (Windows 10).":"Desktop seguro capturado (Windows 10).",
                    SecureDesktopDetected=true,ScreenImageBase64=Convert.ToBase64String(bytes),ScreenWidth=width,ScreenHeight=height};
            }
            catch(Exception ex){return Fail("Falha na captura privilegiada do UAC: "+ex.Message);}
            finally
            {
                if(pi.hThread!=IntPtr.Zero)CloseHandle(pi.hThread);
                if(pi.hProcess!=IntPtr.Zero)CloseHandle(pi.hProcess);
                if(environment!=IntPtr.Zero)DestroyEnvironmentBlock(environment);
                if(primaryToken!=IntPtr.Zero)CloseHandle(primaryToken);
                if(sourceToken!=IntPtr.Zero)CloseHandle(sourceToken);
                if(!String.IsNullOrEmpty(temp))try{if(File.Exists(temp))File.Delete(temp);}catch{}
                Monitor.Exit(secureCaptureLock);
            }
        }

        // Encaminha somente eventos de entrada tipados para um auxiliar SYSTEM efêmero,
        // criado na sessão ativa e associado a WinSta0\Winlogon. Não aceita shell/comandos.
        static void LogSecureInput(string message)
        {
            try{string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"LabComandos","Logs");Directory.CreateDirectory(dir);File.AppendAllText(Path.Combine(dir,"Cliente-Servico-Entrada-UAC.log"),DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+" | "+message+Environment.NewLine,Encoding.UTF8);}catch{}
        }

        sealed class SecureInputRequest { public string Type {get;set;} public string Desktop {get;set;} public int X {get;set;} public int Y {get;set;} public string Button {get;set;} public int KeyCode {get;set;} public int[] Keys {get;set;} public bool Down {get;set;} public int Delta {get;set;} public string Text {get;set;} public bool TextEncrypted {get;set;} }
        Response SendSecureDesktopInput(string json,bool requireLogonUi)
        {
            if(string.IsNullOrWhiteSpace(json)||json.Length>2048){LogSecureInput("RECUSADO: comando vazio ou acima de 2048 bytes.");return Fail("Comando de entrada UAC inválido.");}
            if(!Monitor.TryEnter(secureInputLock)){LogSecureInput("RECUSADO: bloqueio secureInputLock ocupado.");return Fail("Entrada UAC ocupada; tente novamente.");}
            LogSecureInput("INÍCIO: solicitação de entrada segura recebida.");
            IntPtr sourceToken=IntPtr.Zero,primaryToken=IntPtr.Zero,environment=IntPtr.Zero;
            PROCESS_INFORMATION pi=new PROCESS_INFORMATION();
            try
            {
                Version v=GetRealWindowsVersion();
                if(v==null||v.Major!=10||v.Build>=22000)return Fail("Entrada no desktop seguro habilitada somente para Windows 10 (build 10240–19045). Versão: "+(v==null?"indisponível":v.ToString()));
                uint session=WTSGetActiveConsoleSessionId();if(session==0xFFFFFFFF)return Fail("Nenhuma sessão de console ativa.");
                var request=Protocol.Json.Deserialize<SecureInputRequest>(json);
                if(request==null)return Fail("Comando de entrada privilegiada inválido.");
                string targetDesktop=string.IsNullOrWhiteSpace(request.Desktop)?"Winlogon":request.Desktop;
                if(!string.Equals(targetDesktop,"Winlogon",StringComparison.OrdinalIgnoreCase)&&!string.Equals(targetDesktop,"Default",StringComparison.OrdinalIgnoreCase))return Fail("Desktop de destino não permitido.");
                bool consent=IsSessionProcessRunning("consent",session);
                bool logonUi=IsSessionProcessRunning("LogonUI",session);
                if(string.Equals(targetDesktop,"Winlogon",StringComparison.OrdinalIgnoreCase))
                {
                    if(requireLogonUi && !logonUi)return Fail("LogonUI.exe não está ativo na sessão; entrada na tela de login recusada.");
                    if(!requireLogonUi && !consent)return Fail("O processo consent.exe não está ativo; entrada UAC recusada.");
                }
                if(requireLogonUi && !string.Equals(targetDesktop,"Winlogon",StringComparison.OrdinalIgnoreCase))return Fail("A rota de logon só aceita o desktop Winlogon.");
                if(requireLogonUi && request.TextEncrypted)
                {
                    request.Text=Protocol.DecryptRemoteInputText(request.Text,clientKey);
                    request.TextEncrypted=false;
                    json=Protocol.Json.Serialize(request);
                }
                LogSecureInput("ROTA SOLICITADA | desktop="+targetDesktop+"; sessão="+session+"; consent.exe="+consent+"; LogonUI.exe="+logonUi+"; rotaLogon="+requireLogonUi+".");
                if(!OpenProcessToken(GetCurrentProcess(),TOKEN_QUERY|TOKEN_DUPLICATE|TOKEN_ASSIGN_PRIMARY|TOKEN_ADJUST_SESSIONID|TOKEN_ADJUST_PRIVILEGES,out sourceToken))return Fail("Falha ao abrir token SYSTEM ("+Marshal.GetLastWin32Error()+").");
                if(!EnablePrivilege(sourceToken,"SeTcbPrivilege")||!EnablePrivilege(sourceToken,"SeAssignPrimaryTokenPrivilege")||!EnablePrivilege(sourceToken,"SeIncreaseQuotaPrivilege"))return Fail("Não foi possível habilitar privilégios para o auxiliar UAC ("+Marshal.GetLastWin32Error()+").");
                if(!DuplicateTokenEx(sourceToken,TOKEN_ALL_ACCESS,IntPtr.Zero,2,1,out primaryToken))return Fail("Falha ao duplicar token SYSTEM ("+Marshal.GetLastWin32Error()+").");
                if(!SetTokenInformation(primaryToken,TokenSessionId,ref session,4))return Fail("Falha ao associar auxiliar à sessão ("+Marshal.GetLastWin32Error()+").");
                CreateEnvironmentBlock(out environment,primaryToken,false);
                string exe=Process.GetCurrentProcess().MainModule.FileName;
                string encoded=Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
                string cmd="\""+exe+"\" --secure-desktop-input "+encoded;StringBuilder mutable=new StringBuilder(cmd);
                STARTUPINFO si=new STARTUPINFO();si.cb=Marshal.SizeOf(typeof(STARTUPINFO));si.lpDesktop=string.Equals(targetDesktop,"Default",StringComparison.OrdinalIgnoreCase)?@"winsta0\Default":@"winsta0\Winlogon";
                uint flags=environment!=IntPtr.Zero?CREATE_UNICODE_ENVIRONMENT:0;
                if(!CreateProcessAsUser(primaryToken,exe,mutable,IntPtr.Zero,IntPtr.Zero,false,flags,environment,Path.GetDirectoryName(exe),ref si,out pi))return Fail("Falha ao iniciar auxiliar de entrada UAC ("+Marshal.GetLastWin32Error()+").");
                uint wait=WaitForSingleObject(pi.hProcess,2500);if(wait!=WAIT_OBJECT_0){try{TerminateProcess(pi.hProcess,1);}catch{}return Fail("Tempo esgotado ao encaminhar entrada para o desktop UAC.");}
                uint code;if(!GetExitCodeProcess(pi.hProcess,out code))return Fail("Não foi possível obter resultado do auxiliar UAC.");
                if(code==0){LogSecureInput("SUCESSO: auxiliar finalizou com código 0 | desktop="+targetDesktop+".");return Ok("Entrada enviada ao desktop "+targetDesktop+".");}
                LogSecureInput("AUXILIAR RECUSOU: exitCode="+code+"; conteúdo do comando omitido do log por segurança.");
                string detail;
                switch(code)
                {
                    case 30: detail="identidade do auxiliar não é SYSTEM"; break;
                    case 31: detail="requisição excedeu o tamanho permitido"; break;
                    case 32: detail="comando não pôde ser interpretado"; break;
                    case 33: detail="OpenInputDesktop não conseguiu abrir o desktop de entrada"; break;
                    case 34: detail="desktop de entrada não é Winlogon (possível retorno ao desktop normal)"; break;
                    case 35: detail="dimensões da tela indisponíveis"; break;
                    case 36: detail="SetCursorPos falhou"; break;
                    case 37: detail="código de tecla inválido"; break;
                    case 38: detail="combinação de teclas inválida"; break;
                    case 39: detail="texto excedeu 200 caracteres"; break;
                    case 40: detail="tipo de entrada não permitido"; break;
                    case 41: detail="exceção interna no auxiliar; consulte Cliente-Servico-Entrada-UAC.log para ver a etapa e a exceção completa"; break;
                    case 42: detail="o processo em primeiro plano no desktop Default não foi confirmado como elevado; entrada SYSTEM recusada por segurança"; break;
                    case 43: detail="desktop de destino não permitido"; break;
                    default: detail=code>=3600&&code<4600?"SetCursorPos falhou; erro Win32 "+(code-3600):(code>=50&&code<251?"SendInput recusou o evento de mouse; erro Win32 "+(code-50):"falha não mapeada"); break;
                }
                return Fail("Auxiliar UAC recusou a entrada. Código "+code+": "+detail+".");
            }
            catch(Exception ex){LogSecureInput("EXCEÇÃO: "+ex);return Fail("Falha na entrada do desktop UAC: "+ex.Message);}
            finally
            {
                if(pi.hThread!=IntPtr.Zero)CloseHandle(pi.hThread);if(pi.hProcess!=IntPtr.Zero)CloseHandle(pi.hProcess);
                if(environment!=IntPtr.Zero)DestroyEnvironmentBlock(environment);if(primaryToken!=IntPtr.Zero)CloseHandle(primaryToken);if(sourceToken!=IntPtr.Zero)CloseHandle(sourceToken);
                Monitor.Exit(secureInputLock);
            }
        }

        const uint TOKEN_ASSIGN_PRIMARY=0x0001, TOKEN_DUPLICATE=0x0002, TOKEN_QUERY=0x0008, TOKEN_ADJUST_PRIVILEGES=0x0020, TOKEN_ADJUST_SESSIONID=0x0100, TOKEN_ALL_ACCESS=0x000F01FF;
        const int TokenSessionId=12;
        const uint SE_PRIVILEGE_ENABLED=0x00000002, ERROR_NOT_ALL_ASSIGNED=1300;
        // Environment.OSVersion pode retornar uma versão mascarada quando o executável
        // não declara suporte à versão do Windows no manifesto. RtlGetVersion retorna
        // a versão real do sistema, independentemente desse mecanismo de compatibilidade.
        [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
        struct RTL_OSVERSIONINFOEX
        {
            public uint dwOSVersionInfoSize;
            public uint dwMajorVersion;
            public uint dwMinorVersion;
            public uint dwBuildNumber;
            public uint dwPlatformId;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst=128)] public string szCSDVersion;
            public ushort wServicePackMajor;
            public ushort wServicePackMinor;
            public ushort wSuiteMask;
            public byte wProductType;
            public byte wReserved;
        }
        [DllImport("ntdll.dll", CharSet=CharSet.Unicode)] static extern int RtlGetVersion(ref RTL_OSVERSIONINFOEX versionInfo);
        static bool IsSessionProcessRunning(string processName,uint session)
        {
            Process[] processes=null;
            try
            {
                processes=Process.GetProcessesByName(processName);
                foreach(Process process in processes)
                {
                    try { if((uint)process.SessionId==session)return true; }
                    catch { }
                }
            }
            catch { }
            finally { if(processes!=null)foreach(Process process in processes)try{process.Dispose();}catch{} }
            return false;
        }
        static Version GetRealWindowsVersion()
        {
            RTL_OSVERSIONINFOEX info = new RTL_OSVERSIONINFOEX();
            info.dwOSVersionInfoSize = (uint)Marshal.SizeOf(typeof(RTL_OSVERSIONINFOEX));
            info.szCSDVersion = String.Empty;
            int status = RtlGetVersion(ref info);
            if(status != 0) return null;
            return new Version((int)info.dwMajorVersion, (int)info.dwMinorVersion, (int)info.dwBuildNumber);
        }

        [StructLayout(LayoutKind.Sequential)] struct LUID { public uint LowPart; public int HighPart; }
        [StructLayout(LayoutKind.Sequential)] struct LUID_AND_ATTRIBUTES { public LUID Luid; public uint Attributes; }
        [StructLayout(LayoutKind.Sequential)] struct TOKEN_PRIVILEGES { public uint PrivilegeCount; public LUID_AND_ATTRIBUTES Privileges; }
        static bool EnablePrivilege(IntPtr token,string privilege)
        {
            LUID luid;
            if(!LookupPrivilegeValue(null,privilege,out luid)) return false;
            TOKEN_PRIVILEGES tp=new TOKEN_PRIVILEGES{PrivilegeCount=1,Privileges=new LUID_AND_ATTRIBUTES{Luid=luid,Attributes=SE_PRIVILEGE_ENABLED}};
            SetLastError(0);
            if(!AdjustTokenPrivileges(token,false,ref tp,0,IntPtr.Zero,IntPtr.Zero)) return false;
            return Marshal.GetLastWin32Error()!=ERROR_NOT_ALL_ASSIGNED;
        }
        [DllImport("kernel32.dll")] static extern void SetLastError(uint error);
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool LookupPrivilegeValue(string systemName,string name,out LUID luid);
        [DllImport("advapi32.dll",SetLastError=true)] static extern bool AdjustTokenPrivileges(IntPtr token,bool disableAll,ref TOKEN_PRIVILEGES newState,uint bufferLength,IntPtr previousState,IntPtr returnLength);
        const uint WAIT_OBJECT_0=0;
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("advapi32.dll",SetLastError=true)] static extern bool OpenProcessToken(IntPtr process,uint access,out IntPtr token);
        [DllImport("advapi32.dll",SetLastError=true)] static extern bool DuplicateTokenEx(IntPtr existing,uint access,IntPtr attributes,int impersonationLevel,int tokenType,out IntPtr token);
        [DllImport("advapi32.dll",SetLastError=true)] static extern bool SetTokenInformation(IntPtr token,int informationClass,ref uint information,uint informationLength);
        [DllImport("kernel32.dll",SetLastError=true)] static extern uint WaitForSingleObject(IntPtr handle,uint milliseconds);
        [DllImport("kernel32.dll",SetLastError=true)] static extern bool GetExitCodeProcess(IntPtr process,out uint exitCode);
        [DllImport("kernel32.dll",SetLastError=true)] static extern bool TerminateProcess(IntPtr process,uint exitCode);
        Response UninstallMachineProgram(string json)
        {
            try {
                if(string.IsNullOrWhiteSpace(json)||json.Length>4096) return Fail("Solicitação inválida.");
                var req=Protocol.Json.Deserialize<UninstallProgramRequest>(json);
                if(req==null||req.Hive!="LocalMachine"||(req.View!="Registry32"&&req.View!="Registry64")||string.IsNullOrWhiteSpace(req.SubKey)||req.SubKey.Length>255||req.SubKey.Contains("\\")||req.SubKey.Contains("..")) return Fail("Somente entradas HKLM válidas podem ser processadas pelo serviço.");
                RegistryView view=req.View=="Registry64"?RegistryView.Registry64:RegistryView.Registry32;
                string name,normal,quiet;
                using(var baseKey=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,view)) using(var root=baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",false)) using(var app=root==null?null:root.OpenSubKey(req.SubKey,false)) {
                    if(app==null)return Fail("O programa não está mais registrado.");
                    name=Convert.ToString(app.GetValue("DisplayName")); normal=Convert.ToString(app.GetValue("UninstallString")); quiet=Convert.ToString(app.GetValue("QuietUninstallString"));
                }
                string exe,args; bool msi=false, inno=false, interactiveFallback=false;
                if(!string.IsNullOrWhiteSpace(quiet)) Split(quiet,out exe,out args);
                else Split(normal,out exe,out args);
                if(Path.GetFileNameWithoutExtension(exe).Equals("msiexec",StringComparison.OrdinalIgnoreCase)) {
                    Match g=Regex.Match(args??"",@"\{[0-9A-Fa-f-]{36}\}"); if(!g.Success)return Fail("MSI sem identificador de produto válido.");
                    exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"msiexec.exe"); args="/x "+g.Value+" /qn /norestart"; msi=true;
                } else if(string.IsNullOrWhiteSpace(quiet) && Regex.IsMatch(Path.GetFileName(exe)??"", @"^unins\d*\.exe$", RegexOptions.IgnoreCase)) { inno=true; args=(args+" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-").Trim(); }
                else if(string.IsNullOrWhiteSpace(quiet)) { interactiveFallback=true; }
                exe=Environment.ExpandEnvironmentVariables((exe??"").Trim().Trim('"'));
                if(!File.Exists(exe))return Fail("Executável do desinstalador não encontrado.");
                string full=Path.GetFullPath(exe);
                // Não restringir a Program Files: muitos fabricantes instalam em ProgramData,
                // diretórios próprios ou volumes secundários. A confiança vem do registro HKLM,
                // da execução local e da ACL segura de TODO o caminho, não do nome da pasta.
                if(!IsTrustedUninstallerPath(full)) return Fail("O executável registrado não está em um caminho local protegido contra gravação por usuários comuns; operação recusada.");
                if(!msi && IsDangerousCommandHost(full)) return Fail("O registro aponta para um interpretador ou utilitário genérico do Windows, não para um desinstalador confiável.");
                if(interactiveFallback)
                {
                    int pid;
                    var interactiveRequest=new UninstallProgramRequest{Hive=req.Hive,View=req.View,SubKey=req.SubKey};
                    if(!StartInteractiveUserHelper(interactiveRequest,out pid))
                        return Fail("Não foi possível iniciar o assistente de desinstalação na sessão do usuário. Verifique se há uma sessão de usuário ativa e se o Cliente está instalado corretamente.");
                    return Ok("Assistente de desinstalação solicitado na sessão do usuário (PID do auxiliar "+pid+"). O Windows poderá solicitar confirmação UAC. Conclua as etapas na tela do computador cliente e atualize o inventário depois.");
                }
                using(var proc=Process.Start(new ProcessStartInfo{FileName=full,Arguments=args??"",UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,WorkingDirectory=Path.GetDirectoryName(full)})) {
                    if(proc==null)return Fail("Windows não iniciou o desinstalador.");
                    if(!proc.WaitForExit(120000))return Ok("Desinstalador silencioso iniciado; excedeu 120 segundos. PID "+proc.Id+". Consulte novamente o inventário.");
                    int code=proc.ExitCode;
                    if(code==0)
                    {
                        // Código 0 informa apenas que o processo terminou sem erro.
                        // Confirma também que a entrada HKLM e o executável registrado sumiram.
                        System.Threading.Thread.Sleep(2000);
                        bool registryRemains=false;
                        using(var verifyBase=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,view))
                        using(var verifyRoot=verifyBase.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",false))
                        using(var verifyApp=verifyRoot==null?null:verifyRoot.OpenSubKey(req.SubKey,false))
                            registryRemains=verifyApp!=null;
                        bool executableRemains=File.Exists(full);
                        if(!registryRemains && !executableRemains)
                            return Ok("Remoção confirmada: "+name+" (código 0; registro e executável não encontrados).");
                        string pending=registryRemains && executableRemains?"registro e executável ainda presentes":(registryRemains?"entrada de registro ainda presente":"executável ainda presente");
                        return Fail("O desinstalador terminou com código 0, mas a remoção NÃO foi confirmada: "+name+"; "+pending+". Nenhum sucesso foi registrado.");
                    }
                    if(code==3010||code==1641)return Ok("Desinstalador terminou; reinicialização necessária para concluir: "+name+" (código "+code+").");
                    return Fail("Desinstalador terminou com código "+code+": "+name+".");
                }
            } catch(Exception ex){return Fail("Falha no Serviço Administrativo: "+ex.Message);}
        }

        // Inicia um auxiliar na sessão do usuário, nunca um desinstalador gráfico como SYSTEM.
        // O auxiliar relê a entrada HKLM e usa ShellExecute(Verb=runas), permitindo que o UAC
        // apresente a confirmação/credenciais de administrador na área de trabalho do cliente.
        static bool StartInteractiveUserHelper(UninstallProgramRequest request, out int processId)
        {
            processId = 0;
            IntPtr userToken = IntPtr.Zero, environment = IntPtr.Zero;
            PROCESS_INFORMATION pi = new PROCESS_INFORMATION();
            try
            {
                uint sessionId = WTSGetActiveConsoleSessionId();
                if (sessionId == 0xFFFFFFFF || !WTSQueryUserToken(sessionId, out userToken)) return false;
                if (!CreateEnvironmentBlock(out environment, userToken, false)) environment = IntPtr.Zero;

                string payload = Convert.ToBase64String(Encoding.UTF8.GetBytes(Protocol.Json.Serialize(request)));
                string exe = Process.GetCurrentProcess().MainModule.FileName;
                string commandLine = "\"" + exe + "\" --interactive-uninstall " + payload;
                StringBuilder mutableCommandLine = new StringBuilder(commandLine);
                STARTUPINFO si = new STARTUPINFO();
                si.cb = Marshal.SizeOf(typeof(STARTUPINFO));
                si.lpDesktop = @"winsta0\default";
                uint flags = environment != IntPtr.Zero ? CREATE_UNICODE_ENVIRONMENT : 0;
                bool created = CreateProcessAsUser(userToken, exe, mutableCommandLine, IntPtr.Zero, IntPtr.Zero,
                    false, flags, environment, Path.GetDirectoryName(exe), ref si, out pi);
                if (!created) return false;
                processId = unchecked((int)pi.dwProcessId);
                return processId > 0;
            }
            finally
            {
                if (pi.hThread != IntPtr.Zero) CloseHandle(pi.hThread);
                if (pi.hProcess != IntPtr.Zero) CloseHandle(pi.hProcess);
                if (environment != IntPtr.Zero) DestroyEnvironmentBlock(environment);
                if (userToken != IntPtr.Zero) CloseHandle(userToken);
            }
        }

        const uint CREATE_UNICODE_ENVIRONMENT = 0x00000400;
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct STARTUPINFO
        {
            public int cb; public string lpReserved; public string lpDesktop; public string lpTitle;
            public uint dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
            public short wShowWindow, cbReserved2; public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct PROCESS_INFORMATION { public IntPtr hProcess, hThread; public uint dwProcessId, dwThreadId; }

        [DllImport("kernel32.dll", SetLastError=true)] static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll")] static extern uint WTSGetActiveConsoleSessionId();
        [DllImport("wtsapi32.dll", SetLastError=true)] static extern bool WTSQueryUserToken(uint sessionId, out IntPtr token);
        [DllImport("userenv.dll", SetLastError=true)] static extern bool CreateEnvironmentBlock(out IntPtr environment, IntPtr token, bool inherit);
        [DllImport("userenv.dll", SetLastError=true)] static extern bool DestroyEnvironmentBlock(IntPtr environment);
        [DllImport("advapi32.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern bool CreateProcessAsUser(IntPtr token, string applicationName, StringBuilder commandLine, IntPtr processAttributes, IntPtr threadAttributes, bool inheritHandles, uint creationFlags, IntPtr environment, string currentDirectory, ref STARTUPINFO startupInfo, out PROCESS_INFORMATION processInformation);

        internal static bool IsTrustedUninstallerPath(string file)
        {
            try
            {
                // Somente caminhos locais absolutos. Não seguir UNC, unidades de rede,
                // caminhos de dispositivo nem junctions/symlinks que possam ser trocados.
                if(String.IsNullOrWhiteSpace(file) || file.StartsWith("\\",StringComparison.Ordinal) || !Path.IsPathRooted(file)) return false;
                string full=Path.GetFullPath(file);
                string root=Path.GetPathRoot(full);
                if(String.IsNullOrEmpty(root) || !File.Exists(full)) return false;
                FileAttributes fileAttrs=File.GetAttributes(full);
                if((fileAttrs & FileAttributes.Directory)!=0 || (fileAttrs & FileAttributes.ReparsePoint)!=0) return false;
                if(IsWritableByStandardUsers(full, false)) return false;

                // Audita cada diretório ancestral até a raiz. Isso fecha a brecha de um
                // executável protegido dentro de uma pasta pai gravável (ou vice-versa).
                string dir=Path.GetDirectoryName(full);
                while(!String.IsNullOrEmpty(dir))
                {
                    if(!Directory.Exists(dir)) return false;
                    FileAttributes attrs=File.GetAttributes(dir);
                    if((attrs & FileAttributes.ReparsePoint)!=0) return false;
                    if(IsWritableByStandardUsers(dir, true)) return false;
                    string parent=Path.GetDirectoryName(dir);
                    if(String.IsNullOrEmpty(parent) || String.Equals(parent,dir,StringComparison.OrdinalIgnoreCase)) break;
                    dir=parent;
                }
                return true;
            }
            catch { return false; } // Falha ao verificar caminho/ACL => negar execução privilegiada.
        }
        static bool IsWritableByStandardUsers(string path, bool isDirectory)
        {
            try
            {
                FileSystemSecurity security = isDirectory
                    ? (FileSystemSecurity)Directory.GetAccessControl(path)
                    : File.GetAccessControl(path);

                // Não basta procurar apenas BUILTIN\Users / Authenticated Users /
                // Everyone: uma ACL pode conceder escrita a grupos locais ou de domínio
                // específicos. Para uma operação como SYSTEM, tratamos como não confiável
                // qualquer principal que não seja uma identidade administrativa do SO.
                // Isso é deliberadamente conservador: pode recusar ACLs personalizadas,
                // mas nunca amplia privilégios por confiar em um grupo desconhecido.
                SecurityIdentifier owner = security.GetOwner(typeof(SecurityIdentifier)) as SecurityIdentifier;
                if (owner == null || !IsTrustedAdministrativeSid(owner)) return true;

                // Usar somente bits elementares. Modify, Write e FullControl são
                // máscaras compostas que também contêm direitos de leitura/execução;
                // testar interseção com elas fazia uma ACE RX parecer gravável.
                // Em diretórios, WriteData equivale a criar arquivos e
                // AppendData equivale a criar subdiretórios. Criar um subdiretório
                // irmão em um ancestral (por exemplo, C:\) não permite substituir
                // o caminho protegido; por isso AppendData só é considerado em arquivos,
                // onde significa anexar conteúdo. Para diretórios verificamos criação
                // de arquivos, exclusão de filhos e alteração de ACL/proprietário.
                FileSystemRights writeRights = FileSystemRights.WriteData |
                    FileSystemRights.WriteAttributes |
                    FileSystemRights.WriteExtendedAttributes |
                    FileSystemRights.Delete |
                    FileSystemRights.ChangePermissions |
                    FileSystemRights.TakeOwnership;

                if (isDirectory)
                    writeRights |= FileSystemRights.DeleteSubdirectoriesAndFiles;
                else
                    writeRights |= FileSystemRights.AppendData;

                foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
                {
                    if (rule.AccessControlType != AccessControlType.Allow) continue;

                    // IO = InheritOnly: esta ACE não se aplica ao objeto que estamos auditando.
                    if ((rule.PropagationFlags & PropagationFlags.InheritOnly) != 0) continue;

                    SecurityIdentifier sid = rule.IdentityReference as SecurityIdentifier;
                    if (sid == null || IsTrustedAdministrativeSid(sid)) continue;

                    // Inclui grupos conhecidos, grupos de domínio e grupos locais
                    // personalizados. Qualquer permissão efetiva de escrita concedida
                    // a um principal não confiável torna o caminho inadequado para SYSTEM.
                    if ((rule.FileSystemRights & writeRights) != 0) return true;
                }
                return false;
            }
            catch { return true; } // Falha ao auditar ACL => negar execução privilegiada.
        }

        static bool IsTrustedAdministrativeSid(SecurityIdentifier sid)
        {
            if (sid == null) return false;
            // SYSTEM, Administradores locais e Windows Modules Installer (TrustedInstaller).
            // TrustedInstaller SID é constante para evitar dependência de versões do enum .NET.
            return sid.Equals(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null)) ||
                   sid.Equals(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null)) ||
                   sid.Value == "S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464";
        }
        internal static bool IsDangerousCommandHost(string file)
        {
            string n=Path.GetFileName(file);
            string[] blocked={"cmd.exe","powershell.exe","powershell_ise.exe","pwsh.exe","wscript.exe","cscript.exe","rundll32.exe","regsvr32.exe","mshta.exe","schtasks.exe","sc.exe","wmic.exe","installutil.exe","forfiles.exe","bash.exe"};
            return blocked.Contains(n,StringComparer.OrdinalIgnoreCase);
        }
        static void Split(string command,out string exe,out string args)
        {
            // UninstallString pode conter caminho sem aspas com espaços, por exemplo:
            // C:\Program Files\Fabricante\uninstall.exe /remove.
            // Separar no primeiro espaço transforma incorretamente o executável em
            // "C:\Program". Quando não há aspas, localizar o fim do nome .exe.
            exe=""; args=""; command=(command??"").Trim();
            if(command.Length==0) return;
            if(command[0]=='"')
            {
                int end=command.IndexOf('"',1);
                if(end<0) return;
                exe=command.Substring(1,end-1).Trim();
                args=command.Substring(end+1).Trim();
                return;
            }
            int exeEnd=command.IndexOf(".exe",StringComparison.OrdinalIgnoreCase);
            if(exeEnd>=0)
            {
                exeEnd+=4;
                exe=command.Substring(0,exeEnd).Trim().Trim('"');
                args=command.Substring(exeEnd).Trim();
                return;
            }
            int space=command.IndexOfAny(new[]{' ','\t'});
            if(space<0) exe=command;
            else { exe=command.Substring(0,space).Trim().Trim('"'); args=command.Substring(space+1).Trim(); }
        }
    }
}
