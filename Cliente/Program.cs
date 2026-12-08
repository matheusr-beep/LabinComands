using System.Linq;
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using LabComandos;
namespace LabCliente {
 static class Program { [STAThread] static void Main(string[] args){if(args!=null && args.Length>1 && string.Equals(args[0],"--shell-print",StringComparison.OrdinalIgnoreCase)){Environment.ExitCode=ShellPrintIntegration.Run(args[1]);return;}if(args!=null && args.Length>0 && string.Equals(args[0],"--admin-service",StringComparison.OrdinalIgnoreCase)){AdminService.Run();return;}if(args!=null && args.Length>1 && string.Equals(args[0],"--secure-desktop-capture",StringComparison.OrdinalIgnoreCase)){Environment.ExitCode=RunSecureDesktopCaptureHelper(args[1]);return;}if(args!=null && args.Length>1 && string.Equals(args[0],"--secure-desktop-input",StringComparison.OrdinalIgnoreCase)){Environment.ExitCode=RunSecureDesktopInputHelper(args[1]);return;}if(args!=null && args.Length>1 && string.Equals(args[0],"--interactive-uninstall",StringComparison.OrdinalIgnoreCase)){RunInteractiveUninstallHelper(args[1]);return;}Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);if(ClientDeployment.HandleStartup(args))return;
   using(var instance=new Mutex(false,@"Local\LabComandos_Client_45980")){
    bool acquired=false;
    try{acquired=instance.WaitOne(0,false);}catch(AbandonedMutexException){acquired=true;}
    if(!acquired)return; // Segunda instância: não mostrar erro de porta.
    try{Application.Run(new ClientContext());}finally{instance.ReleaseMutex();}
   }}
  static void RunInteractiveUninstallHelper(string encodedRequest)
  {
   try
   {
    var req=Protocol.Json.Deserialize<UninstallProgramRequest>(Encoding.UTF8.GetString(Convert.FromBase64String(encodedRequest??"")));
    if(req==null||req.Hive!="LocalMachine"||(req.View!="Registry32"&&req.View!="Registry64")||string.IsNullOrWhiteSpace(req.SubKey)||req.SubKey.Length>255||req.SubKey.Contains("\\")||req.SubKey.Contains(".."))
     throw new InvalidOperationException("Identificação do programa inválida.");
    string normal;
    RegistryView view=req.View=="Registry64"?RegistryView.Registry64:RegistryView.Registry32;
    using(var baseKey=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,view))
    using(var uninstall=baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",false))
    using(var app=uninstall==null?null:uninstall.OpenSubKey(req.SubKey,false))
    {
     if(app==null)throw new InvalidOperationException("A entrada de desinstalação não existe mais.");
     normal=Convert.ToString(app.GetValue("UninstallString"));
     if(!string.IsNullOrWhiteSpace(Convert.ToString(app.GetValue("QuietUninstallString"))))
      throw new InvalidOperationException("O programa passou a possuir um método silencioso. Atualize o inventário e tente novamente.");
    }
    string executable,arguments;ClientContext.SplitUninstallCommand(normal,out executable,out arguments);
    executable=Environment.ExpandEnvironmentVariables((executable??"").Trim().Trim('"'));
    if(string.IsNullOrWhiteSpace(executable)||!File.Exists(executable))throw new InvalidOperationException("Executável do desinstalador não encontrado.");
    string full=Path.GetFullPath(executable);
    if(!AdminService.IsTrustedUninstallerPath(full)||AdminService.IsDangerousCommandHost(full))
     throw new InvalidOperationException("O caminho do desinstalador não passou na validação de segurança.");
    var psi=new ProcessStartInfo{FileName=full,Arguments=Environment.ExpandEnvironmentVariables(arguments??""),UseShellExecute=true,Verb="runas",WorkingDirectory=Path.GetDirectoryName(full),WindowStyle=ProcessWindowStyle.Normal};
    using(Process process=Process.Start(psi))
    {
     if(process==null)throw new InvalidOperationException("O Windows não iniciou o desinstalador.");
     MessageBox.Show("O desinstalador foi aberto. Conclua o assistente nesta tela. Se o Windows solicitar autorização, confirme a janela do UAC.","LabComandos — desinstalação",MessageBoxButtons.OK,MessageBoxIcon.Information);
    }
   }
   catch(System.ComponentModel.Win32Exception ex)
   {
    string message=ex.NativeErrorCode==1223?"A solicitação de elevação foi cancelada no UAC.":"O Windows não permitiu abrir o desinstalador: "+ex.Message;
    try{MessageBox.Show(message,"LabComandos — desinstalação",MessageBoxButtons.OK,MessageBoxIcon.Warning);}catch{}
   }
   catch(Exception ex){try{MessageBox.Show("Não foi possível abrir o desinstalador: "+ex.Message,"LabComandos — desinstalação",MessageBoxButtons.OK,MessageBoxIcon.Error);}catch{}}
  }

  const uint CAPTURE_DESKTOP_READOBJECTS=0x0001;
  const int CAPTURE_UOI_NAME=2;
  [DllImport("user32.dll",SetLastError=true)] static extern IntPtr OpenInputDesktop(uint flags,bool inherit,uint desiredAccess);
  [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool GetUserObjectInformation(IntPtr hObj,int index,StringBuilder info,uint length,out uint needed);
  [DllImport("user32.dll",SetLastError=true)] static extern bool CloseDesktop(IntPtr hDesktop);
  // Executado exclusivamente pelo Serviço Administrativo como LocalSystem,
  // em WinSta0\Winlogon. O JPEG temporário é apagado pelo serviço após a leitura.
  sealed class SecureInputCommand { public string Type {get;set;} public string Desktop {get;set;} public int X {get;set;} public int Y {get;set;} public string Button {get;set;} public int KeyCode {get;set;} public int[] Keys {get;set;} public bool Down {get;set;} public int Delta {get;set;} public string Text {get;set;} }
  [DllImport("user32.dll",EntryPoint="SetCursorPos",SetLastError=true)] static extern bool SecureSetCursorPos(int x,int y);
  [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
  [DllImport("user32.dll")] static extern void SecureMouseEvent(uint flags,uint dx,uint dy,uint data,UIntPtr extra);
  [StructLayout(LayoutKind.Sequential)] struct SecureMouseInput { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public UIntPtr dwExtraInfo; }
  [StructLayout(LayoutKind.Sequential)] struct SecureInputUnion { public SecureMouseInput mi; }
  [StructLayout(LayoutKind.Sequential)] struct SecureInputNative { public uint type; public SecureInputUnion data; }
  [DllImport("user32.dll", SetLastError=true)] static extern uint SendInput(uint count, ref SecureInputNative inputs, int size);
  static bool SendSecureMouseEvent(uint flags,uint data)
  {
   var native=new SecureInputNative();native.type=0;native.data.mi.mouseData=data;native.data.mi.dwFlags=flags;native.data.mi.dwExtraInfo=UIntPtr.Zero;
   return SendInput(1,ref native,Marshal.SizeOf(typeof(SecureInputNative)))==1;
  }
  [DllImport("user32.dll",EntryPoint="keybd_event")] static extern void SecureKeybdEvent(byte vk,ushort scan,uint flags,UIntPtr extra);
  static void LogSecureInputHelperDefault(string message)
  {
   try{string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"LabComandos","Logs");Directory.CreateDirectory(dir);File.AppendAllText(Path.Combine(dir,"Cliente-Servico-Entrada-UAC.log"),DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+" | "+message+Environment.NewLine,Encoding.UTF8);}catch{}
  }
  static void LogSecureInputHelperFailure(string stage,Exception ex,int win32)
  {
   try
   {
    string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"LabComandos","Logs");
    Directory.CreateDirectory(dir);
    File.AppendAllText(Path.Combine(dir,"Cliente-Servico-Entrada-UAC.log"),DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+" | AUXILIAR EXCEÇÃO | etapa="+stage+" | win32="+win32+" | "+ex+Environment.NewLine,Encoding.UTF8);
   }
   catch{}
  }
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct HelperOsVersionInfo
  {
   public uint Size; public uint Major; public uint Minor; public uint Build; public uint Platform;
   [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string CsdVersion;
   public ushort ServicePackMajor; public ushort ServicePackMinor; public ushort SuiteMask; public byte ProductType; public byte Reserved;
  }
  [DllImport("ntdll.dll",CharSet=CharSet.Unicode)] static extern int RtlGetVersion(ref HelperOsVersionInfo version);
  internal static bool IsSupportedWindows10()
  {
   try{HelperOsVersionInfo v=new HelperOsVersionInfo();v.Size=(uint)Marshal.SizeOf(typeof(HelperOsVersionInfo));v.CsdVersion=String.Empty;return RtlGetVersion(ref v)==0&&v.Major==10&&v.Build<22000;}catch{return false;}
  }
  const uint PROCESS_QUERY_LIMITED_INFORMATION=0x1000;
  const uint TOKEN_QUERY_HELPER=0x0008;
  const int TOKEN_ELEVATION_CLASS=20;
  [StructLayout(LayoutKind.Sequential)] struct HelperTokenElevation { public uint TokenIsElevated; }
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll",SetLastError=true)] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint processId);
  [DllImport("kernel32.dll",SetLastError=true)] static extern IntPtr OpenProcess(uint access,bool inherit,uint processId);
  [DllImport("advapi32.dll",SetLastError=true)] static extern bool OpenProcessToken(IntPtr process,uint access,out IntPtr token);
  [DllImport("advapi32.dll",SetLastError=true)] static extern bool GetTokenInformation(IntPtr token,int infoClass,out HelperTokenElevation elevation,int length,out int returned);
  internal static bool IsForegroundProcessElevated(out uint foregroundPid)
  {
   foregroundPid=0; IntPtr process=IntPtr.Zero,token=IntPtr.Zero;
   try
   {
    IntPtr hwnd=GetForegroundWindow(); if(hwnd==IntPtr.Zero)return false;
    if(GetWindowThreadProcessId(hwnd,out foregroundPid)==0||foregroundPid==0)return false;
    process=OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION,false,foregroundPid); if(process==IntPtr.Zero)return false;
    if(!OpenProcessToken(process,TOKEN_QUERY_HELPER,out token))return false;
    HelperTokenElevation elevation; int returned;
    return GetTokenInformation(token,TOKEN_ELEVATION_CLASS,out elevation,Marshal.SizeOf(typeof(HelperTokenElevation)),out returned)&&elevation.TokenIsElevated!=0;
   }
   catch{return false;}
   finally{if(token!=IntPtr.Zero)CloseHandle(token);if(process!=IntPtr.Zero)CloseHandle(process);}
  }
  [DllImport("kernel32.dll",SetLastError=true)] static extern bool CloseHandle(IntPtr handle);
  static int RunSecureDesktopInputHelper(string encoded)
  {
   string stage="inicialização";
   try
   {
    stage="validar identidade SYSTEM";
    if(!string.Equals(System.Security.Principal.WindowsIdentity.GetCurrent().User.Value,"S-1-5-18",StringComparison.Ordinal))return 30;
    stage="decodificar comando";
    string json=Encoding.UTF8.GetString(Convert.FromBase64String(encoded??""));
    if(json.Length>2048)return 31;
    stage="interpretar comando";
    var input=Protocol.Json.Deserialize<SecureInputCommand>(json);if(input==null)return 32;
    IntPtr desktop=IntPtr.Zero;
    try
    {
     stage="abrir desktop de entrada";
     desktop=OpenInputDesktop(0,false,CAPTURE_DESKTOP_READOBJECTS);if(desktop==IntPtr.Zero)return 33;
     stage="identificar desktop de entrada";
     uint needed;var name=new StringBuilder(128);
     if(!GetUserObjectInformation(desktop,CAPTURE_UOI_NAME,name,(uint)(name.Capacity*2),out needed))return 34;
     string actualDesktop=name.ToString();
     string expectedDesktop=string.IsNullOrWhiteSpace(input.Desktop)?"Winlogon":input.Desktop;
     if(!string.Equals(actualDesktop,expectedDesktop,StringComparison.OrdinalIgnoreCase))return 34;
     if(string.Equals(expectedDesktop,"Default",StringComparison.OrdinalIgnoreCase))
     {
      stage="validar elevação do processo em primeiro plano no desktop Default";
      uint foregroundPid;
      if(!IsForegroundProcessElevated(out foregroundPid))
      {
       LogSecureInputHelperDefault("RECUSADO NO DEFAULT | processo em primeiro plano não confirmado como elevado; PID="+foregroundPid+".");
       return 42;
      }
      LogSecureInputHelperDefault("DESKTOP DEFAULT ELEVADO | processo em primeiro plano PID="+foregroundPid+"; entrada privilegiada autorizada.");
     }
     else if(!string.Equals(expectedDesktop,"Winlogon",StringComparison.OrdinalIgnoreCase))return 43;
    }
    finally{if(desktop!=IntPtr.Zero)CloseDesktop(desktop);}
    const uint KEYUP=0x0002,UNICODE=0x0004,LEFTDOWN=0x0002,LEFTUP=0x0004,RIGHTDOWN=0x0008,RIGHTUP=0x0010,MIDDLEDOWN=0x0020,MIDDLEUP=0x0040,WHEEL=0x0800;
    if(input.Type=="mouse"||input.Type=="wheel")
    {
     stage="consultar resolução pelo Windows";
     int screenWidth=GetSystemMetrics(0),screenHeight=GetSystemMetrics(1);if(screenWidth<=0||screenHeight<=0)return 35;
     int x=Math.Max(0,Math.Min(screenWidth-1,input.X)),y=Math.Max(0,Math.Min(screenHeight-1,input.Y));
     // Reutiliza a sequência de mouse do protótipo que já havia permitido
     // posicionar o ponteiro no desktop Winlogon: primeiro posiciona, depois
     // envia o evento de botão/roda. Não combina MOVE absoluto com DOWN/UP,
     // pois essa combinação estava sendo recusada pelo desktop seguro em alguns PCs.
     stage="posicionar ponteiro no desktop "+(string.IsNullOrWhiteSpace(input.Desktop)?"Winlogon":input.Desktop);
     if(!SecureSetCursorPos(x,y))return 3600+Math.Min(999,Marshal.GetLastWin32Error());
     if(input.Type=="wheel")
     {
      stage="enviar roda do mouse com SendInput";
      if(!SendSecureMouseEvent(WHEEL,unchecked((uint)input.Delta)))return 50+Math.Min(200,Marshal.GetLastWin32Error());
     }
     else
     {
      string btn=(input.Button??"move").ToLowerInvariant();
      if(btn!="move")
      {
       uint down=btn=="right"?RIGHTDOWN:btn=="middle"?MIDDLEDOWN:LEFTDOWN;
       uint up=btn=="right"?RIGHTUP:btn=="middle"?MIDDLEUP:LEFTUP;
       stage="enviar botão do mouse com SendInput";
       if(!SendSecureMouseEvent(input.Down?down:up,0))return 50+Math.Min(200,Marshal.GetLastWin32Error());
      }
     }
     return 0;
    }
    if(input.Type=="key")
    {stage="enviar tecla no desktop "+(string.IsNullOrWhiteSpace(input.Desktop)?"Winlogon":input.Desktop);if(input.KeyCode<1||input.KeyCode>255)return 37;SecureKeybdEvent((byte)input.KeyCode,0,input.Down?0:KEYUP,UIntPtr.Zero);return 0;}
    if(input.Type=="combo")
    {stage="enviar combinação no desktop "+(string.IsNullOrWhiteSpace(input.Desktop)?"Winlogon":input.Desktop);int[] keys=input.Keys??new int[0];if(keys.Length<1||keys.Length>6||keys.Any(k=>k<1||k>255))return 38;foreach(int k in keys)SecureKeybdEvent((byte)k,0,0,UIntPtr.Zero);for(int i=keys.Length-1;i>=0;i--)SecureKeybdEvent((byte)keys[i],0,KEYUP,UIntPtr.Zero);return 0;}
    if(input.Type=="text")
    {stage="enviar texto no desktop "+(string.IsNullOrWhiteSpace(input.Desktop)?"Winlogon":input.Desktop);string value=input.Text??"";if(value.Length>200)return 39;foreach(char ch in value){SecureKeybdEvent(0,(ushort)ch,UNICODE,UIntPtr.Zero);SecureKeybdEvent(0,(ushort)ch,UNICODE|KEYUP,UIntPtr.Zero);}return 0;}
    return 40;
   }
   catch(Exception ex){int error=Marshal.GetLastWin32Error();LogSecureInputHelperFailure(stage,ex,error);return 41;}
  }

  static int RunSecureDesktopCaptureHelper(string outputPath)
  {
   try
   {
    if(!string.Equals(System.Security.Principal.WindowsIdentity.GetCurrent().User.Value,"S-1-5-18",StringComparison.Ordinal)) return 10;
    string root=Path.GetFullPath(ClientDeployment.AdminRoot)+Path.DirectorySeparatorChar;
    string full=Path.GetFullPath(outputPath??"");
    if(!full.StartsWith(root,StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(full).StartsWith("secure-capture-",StringComparison.OrdinalIgnoreCase) || !full.EndsWith(".jpg",StringComparison.OrdinalIgnoreCase)) return 11;
    IntPtr input=IntPtr.Zero;
    try
    {
     input=OpenInputDesktop(0,false,CAPTURE_DESKTOP_READOBJECTS);
     if(input==IntPtr.Zero)return 12;
     uint needed;var desktopName=new StringBuilder(128);
     if(!GetUserObjectInformation(input,CAPTURE_UOI_NAME,desktopName,(uint)(desktopName.Capacity*2),out needed) || !string.Equals(desktopName.ToString(),"Winlogon",StringComparison.OrdinalIgnoreCase)) return 13;
    }
    finally { if(input!=IntPtr.Zero)CloseDesktop(input); }
    Rectangle bounds=Screen.PrimaryScreen==null?Rectangle.Empty:Screen.PrimaryScreen.Bounds;
    if(bounds.Width<=0||bounds.Height<=0)return 14;
    int maxWidth=1600; double scale=Math.Min(1.0,(double)maxWidth/bounds.Width);
    int width=Math.Max(1,(int)(bounds.Width*scale)),height=Math.Max(1,(int)(bounds.Height*scale));
    using(var bitmap=new Bitmap(bounds.Width,bounds.Height))
    {
     using(var graphics=Graphics.FromImage(bitmap)) graphics.CopyFromScreen(bounds.Left,bounds.Top,0,0,bounds.Size,CopyPixelOperation.SourceCopy);
     using(var resized=new Bitmap(width,height)) using(var memory=new MemoryStream())
     {
      using(var graphics=Graphics.FromImage(resized)) graphics.DrawImage(bitmap,0,0,width,height);
      ImageCodecInfo jpeg=ImageCodecInfo.GetImageEncoders().FirstOrDefault(c=>c.MimeType=="image/jpeg"); if(jpeg==null)return 15;
      using(var parameters=new EncoderParameters(1)){parameters.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,78L);resized.Save(memory,jpeg,parameters);}
      Directory.CreateDirectory(Path.GetDirectoryName(full)); File.WriteAllBytes(full,memory.ToArray());
     }
    }
    return 0;
   }
   catch { return 20; }
  }
 }
 partial class ClientContext:ApplicationContext {
  static readonly object masterDiscoveryLogLock=new object();
  static string MasterDiscoveryLogPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LabComandos","master-discovery.log"); } }
  static void LogMasterDiscovery(string message)
  {
   try
   {
    lock(masterDiscoveryLogLock)
    {
     string path=MasterDiscoveryLogPath;string dir=Path.GetDirectoryName(path);if(!Directory.Exists(dir))Directory.CreateDirectory(dir);
     var info=new FileInfo(path);if(info.Exists&&info.Length>262144)File.Delete(path);
     File.AppendAllText(path,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+"  "+(message??"")+Environment.NewLine,Encoding.UTF8);
    }
   }
   catch{}
  }
  NotifyIcon tray;TcpListener server;CancellationTokenSource stop=new CancellationTokenSource();CancellationTokenSource masterDiscoveryStop=new CancellationTokenSource();string key;string clientId;ConcurrentDictionary<string,long> used=new ConcurrentDictionary<string,long>();
  Control uiDispatcher;Form lockOverlay;System.Windows.Forms.Timer lockFailsafe;volatile bool screenLocked;bool blockInputApiActive;
  const int WH_KEYBOARD_LL=13,WH_MOUSE_LL=14;
  delegate IntPtr LowLevelHookProc(int nCode,IntPtr wParam,IntPtr lParam);
  static LowLevelHookProc keyboardLockHookProc=KeyboardLockHook;
  static LowLevelHookProc mouseLockHookProc=MouseLockHook;
  static LowLevelHookProc activityMouseHookProc=ActivityMouseHook;
  static IntPtr activityMouseHook=IntPtr.Zero;
  static long lastMouseActivityUtcTicks=DateTime.UtcNow.Ticks;
  static long lastSnapshotCheckUtcTicks=DateTime.UtcNow.Ticks;
  const int WM_MOUSEMOVE_ACTIVITY=0x0200;
  static volatile bool lockHooksActive;
  IntPtr keyboardLockHook=IntPtr.Zero,mouseLockHook=IntPtr.Zero;
  [DllImport("user32.dll",SetLastError=true)] static extern bool BlockInput(bool block);
  [DllImport("user32.dll",SetLastError=true)] static extern IntPtr SetWindowsHookEx(int idHook,LowLevelHookProc callback,IntPtr module,uint threadId);
  [DllImport("user32.dll",SetLastError=true)] static extern bool UnhookWindowsHookEx(IntPtr hook);
  [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr wParam,IntPtr lParam);
  static IntPtr KeyboardLockHook(int code,IntPtr wParam,IntPtr lParam){if(code>=0&&lockHooksActive)return new IntPtr(1);return CallNextHookEx(IntPtr.Zero,code,wParam,lParam);}
  static IntPtr MouseLockHook(int code,IntPtr wParam,IntPtr lParam){if(code>=0&&lockHooksActive)return new IntPtr(1);return CallNextHookEx(IntPtr.Zero,code,wParam,lParam);}
  static IntPtr ActivityMouseHook(int code,IntPtr wParam,IntPtr lParam)
  {
   if(code>=0&&wParam.ToInt32()==WM_MOUSEMOVE_ACTIVITY)Interlocked.Exchange(ref lastMouseActivityUtcTicks,DateTime.UtcNow.Ticks);
   return CallNextHookEx(IntPtr.Zero,code,wParam,lParam);
  }
  bool InstallInputHooks(){
   keyboardLockHook=SetWindowsHookEx(WH_KEYBOARD_LL,keyboardLockHookProc,IntPtr.Zero,0);
   if(keyboardLockHook==IntPtr.Zero)return false;
   mouseLockHook=SetWindowsHookEx(WH_MOUSE_LL,mouseLockHookProc,IntPtr.Zero,0);
   if(mouseLockHook==IntPtr.Zero){UnhookWindowsHookEx(keyboardLockHook);keyboardLockHook=IntPtr.Zero;return false;}
   lockHooksActive=true;return true;
  }
  void RemoveInputHooks(){lockHooksActive=false;if(keyboardLockHook!=IntPtr.Zero){UnhookWindowsHookEx(keyboardLockHook);keyboardLockHook=IntPtr.Zero;}if(mouseLockHook!=IntPtr.Zero){UnhookWindowsHookEx(mouseLockHook);mouseLockHook=IntPtr.Zero;}}
  string keyPath;
  public ClientContext(){uiDispatcher=new Control();IntPtr dispatcherHandle=uiDispatcher.Handle;clientId=ClientDeployment.GetOrCreateClientIdentity();
   lastMouseActivityUtcTicks=DateTime.UtcNow.Ticks;lastSnapshotCheckUtcTicks=lastMouseActivityUtcTicks;
   activityMouseHook=SetWindowsHookEx(WH_MOUSE_LL,activityMouseHookProc,IntPtr.Zero,0);
   var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"LabComandos");Directory.CreateDirectory(dir);keyPath=ClientDeployment.IsInstalledProcess && File.Exists(ClientDeployment.CommonKey)
    ?ClientDeployment.CommonKey:Path.Combine(dir,"client-key.txt");
   if(!File.Exists(keyPath) || File.ReadAllText(keyPath).Trim().Length<20){
    if(MessageBox.Show("Chave ausente ou inválida. Deseja importar um arquivo .labkey agora?","Configurar Cliente",MessageBoxButtons.YesNo)!=DialogResult.Yes || !ImportKey()){ExitThread();return;}
   }
   key=File.ReadAllText(keyPath).Trim();
   ShellPrintIntegration.Register();
   // Aprende o endereço atual do Master por anúncio UDP autenticado.
   // O diagnóstico é gravado localmente, sem registrar a chave nem o conteúdo do anúncio.
   LogMasterDiscovery("Cliente iniciado. Versão="+ClientDeployment.VersionString+"; computador="+Environment.MachineName+".");
   Task.Run(()=>MasterDiscovery.ListenLoopAsync(key, address=>{
    LogMasterDiscovery("Salvando endereço anunciado pelo Master: "+address+".");
    bool saved = ClientDeployment.SaveMasterAddress(address);
    string currentAddress = ClientDeployment.GetLastMasterAddress();
    LogMasterDiscovery("Persistência do endereço do Master: resultado="+(saved?"OK":"FALHOU")+"; anunciado="+address+"; valor lido="+(string.IsNullOrWhiteSpace(currentAddress)?"(vazio)":currentAddress)+"; arquivo de usuário="+ClientDeployment.UserMasterAddressPath+".");
   }, masterDiscoveryStop.Token, LogMasterDiscovery));
   tray=new NotifyIcon{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application,Text="LabComandos - Cliente",Visible=true};var menu=new ContextMenuStrip();menu.Items.Add("LabComandos Cliente").Enabled=false;menu.Items.Add("Computador: "+Environment.MachineName).Enabled=false;menu.Items.Add("Monitoramento: captura a cada 30 s quando o mouse é movimentado").Enabled=false;menu.Items.Add("IP: "+GetLocalIPs()).Enabled=false;menu.Items.Add("Ver Master detectado...",null,(s,e)=>{string found=ClientDeployment.GetLastMasterAddress();MessageBox.Show(string.IsNullOrWhiteSpace(found)?"Nenhum Master detectado ainda. Verifique se o Master está aberto na mesma rede local.":"Endereço atual do Master: "+found,"LabComandos — Descoberta automática",MessageBoxButtons.OK,MessageBoxIcon.Information);});menu.Items.Add("Abrir diagnóstico de descoberta...",null,(s,e)=>{try{string path=MasterDiscoveryLogPath;if(!File.Exists(path))LogMasterDiscovery("Arquivo de diagnóstico aberto pelo usuário.");Process.Start(new ProcessStartInfo("notepad.exe","\""+path+"\""){UseShellExecute=true});}catch(Exception ex){MessageBox.Show("Não foi possível abrir o diagnóstico: "+ex.Message);}});menu.Items.Add("Portas TCP: "+Protocol.Port+" / "+Protocol.AdminPort).Enabled=false;menu.Items.Add("Versão: "+ClientDeployment.VersionString).Enabled=false;menu.Items.Add(new ToolStripSeparator());
   menu.Items.Add("Solicitar impressão...",null,async(s,e)=>await RequestPrint());
   if(ClientDeployment.IsInstalledProcess){menu.Items.Add("Chave gerenciada pelo administrador").Enabled=false;
   menu.Items.Add("Diagnosticar / reparar Firewall...",null,(s,e)=>{
    try{Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--repair-firewall") {UseShellExecute=true,Verb="runas"});}
    catch(System.ComponentModel.Win32Exception){MessageBox.Show("Reparo cancelado ou sem permissão de administrador.");}
   });}
   else menu.Items.Add("Importar chave...",null,(s,e)=>{if(ImportKey()){key=File.ReadAllText(keyPath).Trim();MessageBox.Show("Chave importada. Cliente pronto para receber comandos.");}});menu.Items.Add("Data e hora do Windows...",null,(s,e)=>{
    try{Process.Start(new ProcessStartInfo("timedate.cpl"){UseShellExecute=true});}
    catch(Exception ex){MessageBox.Show("Não foi possível abrir Data e Hora: "+ex.Message);}
   });
   menu.Items.Add("Sincronizar horário (Administrador)...",null,(s,e)=>{
    if(MessageBox.Show("Solicitar sincronização com a fonte NTP configurada no Windows?\n\nÉ necessária autorização administrativa.",
       "Sincronização de horário",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
    try{
     // Execução local, visível, mediada pelo UAC; não depende de comandos remotos.
     Process.Start(new ProcessStartInfo("cmd.exe","/k net start w32time & w32tm /resync /force & w32tm /query /status")
      {UseShellExecute=true,Verb="runas"});
    }
    catch(System.ComponentModel.Win32Exception){MessageBox.Show("Operação cancelada ou sem autorização administrativa.");}
    catch(Exception ex){MessageBox.Show("Erro ao abrir ferramenta de horário: "+ex.Message);}
   });
   menu.Items.Add("Sair",null,(s,e)=>{stop.Cancel();masterDiscoveryStop.Cancel();try{server.Stop();}catch{}tray.Visible=false;ExitThread();});tray.ContextMenuStrip=menu;
   if(!ClientDeployment.IsInstalledProcess)
    try{using(var reg=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",true)){reg.SetValue("LabComandosCliente","\""+Application.ExecutablePath+"\"");}}catch(Exception ex){MessageBox.Show("Não foi possível configurar inicialização automática: "+ex.Message);}
   try{server=new TcpListener(IPAddress.Any,Protocol.Port);server.Start();Task.Run(()=>Listen());StartUpdateMonitor();}catch(Exception ex){MessageBox.Show("Erro ao abrir porta "+Protocol.Port+": "+ex.Message);tray.Visible=false;ExitThread();}
   ThreadExit+= (sender,e)=>{try{masterDiscoveryStop.Cancel();}catch{}try{if(activityMouseHook!=IntPtr.Zero){UnhookWindowsHookEx(activityMouseHook);activityMouseHook=IntPtr.Zero;}}catch{}try{SetScreenLockOnUi(false);}catch{}try{if(uiDispatcher!=null)uiDispatcher.Dispose();}catch{}};
  }
  static string GetLocalIPs(){try{return string.Join(", ",System.Net.Dns.GetHostAddresses(System.Net.Dns.GetHostName()).Where(a=>a.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork).Select(a=>a.ToString()).ToArray());}catch{return "Indisponível";}}
  async Task RequestPrint()
  {
   using(var dialog=new OpenFileDialog{Title="Escolher documento para impressão",Filter="Documentos suportados|*.pdf;*.doc;*.docx;*.xls;*.xlsx;*.ppt;*.pptx;*.txt;*.rtf;*.jpg;*.jpeg;*.png|Todos os arquivos|*.*",CheckFileExists=true,Multiselect=false})
   {
    if(dialog.ShowDialog()!=DialogResult.OK)return;
    try
    {
     var info=new PrintRequestMetadata{FileName=Path.GetFileName(dialog.FileName),Computer=Environment.MachineName,ClientId=clientId,UserName=CurrentSessionUserName(),Length=new FileInfo(dialog.FileName).Length,Sha256=Protocol.HashFile(dialog.FileName)};
     if(info.Length<=0||info.Length>50L*1024*1024)throw new IOException("O documento deve ter até 50 MB.");
     string master=ClientDeployment.GetLastMasterAddress();
     if(string.IsNullOrWhiteSpace(master))throw new IOException("Nenhum Master foi detectado na rede. Verifique se o Master está aberto.");
     await Task.Run(() =>
     {
      using(var tcp=new TcpClient())
      {
       var ar=tcp.BeginConnect(master,45983,null,null);
       try{if(!ar.AsyncWaitHandle.WaitOne(5000))throw new IOException("Tempo esgotado ao conectar com a central de impressão.");tcp.EndConnect(ar);}finally{ar.AsyncWaitHandle.Close();}
       tcp.SendTimeout=30000;tcp.ReceiveTimeout=120000;
       using(var stream=tcp.GetStream())
       {
        var packet=Protocol.MakeUsingClientKey("printrequest",Protocol.Json.Serialize(info),key);
        Protocol.WriteFrameLine(stream,Protocol.Json.Serialize(packet));
        using(var file=File.OpenRead(dialog.FileName)){byte[] buffer=new byte[65536];int n;while((n=file.Read(buffer,0,buffer.Length))>0)stream.Write(buffer,0,n);}
        stream.Flush();string response=Protocol.ReadFrameLine(stream,4096);
        if(response!="OK")throw new IOException(string.IsNullOrWhiteSpace(response)?"O Master não confirmou o recebimento.":response);
       }
      }
     });
     MessageBox.Show("Documento enviado à fila de impressão do professor.","LabComandos — Impressão",MessageBoxButtons.OK,MessageBoxIcon.Information);
    }
    catch(Exception ex){MessageBox.Show("Não foi possível solicitar a impressão: "+ex.Message,"LabComandos — Impressão",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
   }
  }

  bool ImportKey(){
   using(var dlg=new OpenFileDialog{Title="Importar chave LabComandos",Filter="Chave LabComandos (*.labkey)|*.labkey",CheckFileExists=true}){
    if(dlg.ShowDialog()!=DialogResult.OK)return false;
    try{var content=File.ReadAllText(dlg.FileName,new UTF8Encoding(false)).Trim();
     if(content.Length<20 || content.IndexOf('\n')>=0 || content.IndexOf('\r')>=0 || content.Length>4096){MessageBox.Show("Arquivo de chave inválido.");return false;}
     File.WriteAllText(keyPath,Protocol.DeriveClientKey(content),new UTF8Encoding(false));return true;
    }catch(Exception ex){MessageBox.Show("Falha ao importar: "+ex.Message);return false;}
   }
  }
  async Task Listen(){while(!stop.IsCancellationRequested){try{var c=await server.AcceptTcpClientAsync();ThreadPool.QueueUserWorkItem(state=>Handle((TcpClient)state),c);}catch{if(!stop.IsCancellationRequested)await Task.Delay(1000);}}}
  void Handle(TcpClient c)
  {
   using(c)
   {
    try
    {
     c.ReceiveTimeout=30000;c.SendTimeout=30000;
     using(var stream=c.GetStream())
     {
      string line=Protocol.ReadFrameLine(stream,1024*1024);
      if(line==null)return;
      Packet p=Protocol.Json.Deserialize<Packet>(line);
      Response result;
      AuthenticationResult authentication=Protocol.VerifyAuthentication(p,key);
      if(authentication==AuthenticationResult.Invalid)result=Fail("Autenticação inválida");
      else if(authentication==AuthenticationResult.ClockSkew)
      {
       // Nunca devolva informação de horário a uma assinatura/HMAC inválida.
       long clientUtc=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
       long seconds=clientUtc>=p.Timestamp?clientUtc-p.Timestamp:p.Timestamp-clientUtc;
       result=Fail("Diferença de horário entre Master e Cliente (aprox. "+seconds+
        " segundos). Sincronize data, hora e fuso horário dos dois PCs pelo Windows.");
       result.ErrorCode="CLOCK_SKEW";
       result.ClientUtcSeconds=clientUtc;
       result.ClockDifferenceSeconds=seconds;
      }
      else if(!used.TryAdd(p.Nonce,p.Timestamp))result=Fail("Comando repetido");
      else
      {
       foreach(var pair in used)if(pair.Value<DateTimeOffset.UtcNow.ToUnixTimeSeconds()-120)
       {long discard;used.TryRemove(pair.Key,out discard);}
       if(p.Action=="clientupdate")
       {
        c.ReceiveTimeout=120000; c.SendTimeout=120000;
        ReceiveClientUpdate(stream,p);
        return;
       }
       if(p.Action=="upload")
       {
        ReceiveUpload(stream,p);
        return;
       }
       if(p.Action=="cmd"||p.Action=="cmdadmin")c.ReceiveTimeout=30000;
       if(p.Action=="copyshare"||p.Action=="uninstallprogram")c.ReceiveTimeout=180000;
       if(p.Action=="activitysnapshot")c.ReceiveTimeout=20000;
       result=Run(p);
      }
      result.Computer=Environment.MachineName;
      result.ClientId=clientId;
      result.ClientVersion=ClientDeployment.VersionString;
      Protocol.WriteResponse(stream,result);
     }
    }
    catch(Exception) { /* Cliente desconectado ou transferência interrompida. */ }
   }
  }
  Response SetScreenLock(bool locked)
  {
   if(uiDispatcher==null||uiDispatcher.IsDisposed||!uiDispatcher.IsHandleCreated)return Fail("A interface interativa do Cliente não está disponível.");
   Response response=null;var completed=new ManualResetEventSlim(false);
   {
    try
    {
     uiDispatcher.BeginInvoke((Action)(()=>
     {
      try
      {
       if(locked)
       {
        if(screenLocked){response=Good("Tela já está bloqueada.");return;}
        lockOverlay=new Form{FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,
         Bounds=SystemInformation.VirtualScreen,BackColor=Color.Black,TopMost=true,ShowInTaskbar=false,
         KeyPreview=true,Text="LabComandos - Tela bloqueada"};
        var message=new Label{Dock=DockStyle.Fill,Text="COMPUTADOR BLOQUEADO PELO PROFESSOR\r\n\r\nAguarde a liberação.",
         ForeColor=Color.White,BackColor=Color.Black,TextAlign=ContentAlignment.MiddleCenter,
         Font=new Font("Segoe UI",22f,FontStyle.Bold)};
        lockOverlay.Controls.Add(message);
        lockOverlay.KeyDown+=(sender,e)=>{e.Handled=true;e.SuppressKeyPress=true;};
        lockOverlay.KeyPress+=(sender,e)=>e.Handled=true;
        lockOverlay.Show();lockOverlay.BringToFront();lockOverlay.Activate();
        // Bloqueia entrada física no Windows; Ctrl+Alt+Del continua sob controle seguro do sistema.
        screenLocked=true;
        blockInputApiActive=BlockInput(true);
        int blockInputError=blockInputApiActive?0:Marshal.GetLastWin32Error();
        if(!blockInputApiActive&&!InstallInputHooks())
        {
         int hookError=Marshal.GetLastWin32Error();screenLocked=false;lockOverlay.Close();lockOverlay.Dispose();lockOverlay=null;
         response=Fail("O Windows recusou o bloqueio físico (erro Win32 "+blockInputError+") e o bloqueio alternativo também falhou (erro Win32 "+hookError+").");return;
        }
        lockFailsafe=new System.Windows.Forms.Timer{Interval=60*60*1000};
        lockFailsafe.Tick+=(sender,e)=>SetScreenLockOnUi(false);lockFailsafe.Start();
        response=Good(blockInputApiActive?"Tela, teclado e mouse bloqueados pelo Windows. Liberação automática em 60 minutos.":"Tela bloqueada; teclado e mouse protegidos pelo bloqueio alternativo do Windows. Ctrl+Alt+Del continua reservado ao sistema. Liberação automática em 60 minutos.");
       }
       else
       {
        if(!screenLocked){response=Good("Tela já está liberada.");return;}
        SetScreenLockOnUi(false);response=Good("Tela, teclado e mouse liberados.");
       }
      }
      catch(Exception ex){if(screenLocked)SetScreenLockOnUi(false);response=Fail("Falha ao alterar bloqueio: "+ex.Message);}
      finally{completed.Set();}
     }));
     if(!completed.Wait(8000))return Fail("Tempo esgotado ao aplicar o bloqueio na sessão do usuário.");
     completed.Dispose();return response??Fail("Não foi possível confirmar o estado do bloqueio.");
    }
    catch(Exception ex){return Fail("Não foi possível comunicar com a sessão interativa: "+ex.Message);}
   }
  }
  void SetScreenLockOnUi(bool locked)
  {
   if(locked)return;
   // Desbloqueia primeiro a entrada física para que a interface continue utilizável
   // mesmo se houver falha ao fechar a sobreposição visual.
   try{if(blockInputApiActive)BlockInput(false);}catch{}
   blockInputApiActive=false;RemoveInputHooks();
   screenLocked=false;
   if(lockFailsafe!=null){lockFailsafe.Stop();lockFailsafe.Dispose();lockFailsafe=null;}
   if(lockOverlay!=null){var old=lockOverlay;lockOverlay=null;try{old.Close();old.Dispose();}catch{}}
  }
  // Consulta a conta associada à sessão de desktop deste Cliente (inclusive quando
  // o executável foi iniciado com credenciais administrativas diferentes).
  // Em serviços na sessão 0 não existe um usuário interativo para relatar.
  [DllImport("wtsapi32.dll",EntryPoint="WTSQuerySessionInformationW",CharSet=CharSet.Unicode,SetLastError=true)]
  static extern bool WtsQuerySessionInformation(IntPtr server,int sessionId,int infoClass,out IntPtr buffer,out int bytes);
  [DllImport("wtsapi32.dll")]
  static extern void WTSFreeMemory(IntPtr buffer);
  static string CurrentSessionUserName()
  {
   try
   {
    using(var process=Process.GetCurrentProcess())
    {
     int sessionId=process.SessionId;
     if(sessionId==0)return ""; // Serviço/Session 0: usuário de desktop desconhecido.
     IntPtr buffer=IntPtr.Zero;int bytes=0;
     if(WtsQuerySessionInformation(IntPtr.Zero,sessionId,5,out buffer,out bytes)) // WTSUserName = 5
     {
      try
      {
       string name=buffer!=IntPtr.Zero&&bytes>0?Marshal.PtrToStringUni(buffer):"";
       if(!string.IsNullOrWhiteSpace(name))return name.Trim();
      }
      finally{if(buffer!=IntPtr.Zero)WTSFreeMemory(buffer);}
     }
     // Fallback para instalações do Cliente executadas na sessão do próprio usuário.
     return (Environment.UserName??"").Trim();
    }
   }
   catch{return (Environment.UserName??"").Trim();}
  }
  static Response Fail(string msg){return new Response{Ok=false,Message=msg};}static Response Good(string msg){return new Response{Ok=true,Message=msg};}
  Response Run(Packet p){try{switch(p.Action){case "cmd":return ExecuteCmd(p.Argument);case "cmdadmin":return ExecuteCmdAsAdmin(p.Argument);case "hardware":return HardwareInventory();case "installedprograms":return ListInstalledPrograms();case "uninstallprogram":return UninstallRegisteredProgram(p.Argument);case "screen":return CaptureScreen();case "activitysnapshot":return CaptureActivitySnapshotIfMouseMoved();case "remoteinput":return RemoteInput(p.Argument);case "lockscreen":return SetScreenLock(true);case "unlockscreen":return SetScreenLock(false);case "copyshare":return CopyShare(p.Argument);case "printfile":return PrintReceivedFile(p.Argument);case "ping":return new Response{Ok=true,Message="Conectado: "+Environment.MachineName,UserName=CurrentSessionUserName(),UpdateStatus=ClientDeployment.LastUpdateStatus(),UpdaterVersion=ClientDeployment.UpdaterVersionString,ScreenLocked=screenLocked};case "browserchrome":return LaunchConfiguredChrome(p.Argument,false);case "browserurl":return LaunchConfiguredChrome(p.Argument,true);case "chrome":return LaunchChrome(null);case "url":Uri uri;if(!Uri.TryCreate(p.Argument,UriKind.Absolute,out uri)||(uri.Scheme!="https"&&uri.Scheme!="http"))return Fail("URL inválida");return LaunchChrome(uri.AbsoluteUri);case "program":string app=(p.Argument??"").ToLowerInvariant();if(app!="notepad.exe"&&app!="calc.exe"&&app!="mspaint.exe"&&app!="winword.exe"&&app!="excel.exe")return Fail("Programa não permitido");return Launch(app,"");case "closeapps":return CloseUserApps();case "shutdown":Process.Start(new ProcessStartInfo("shutdown.exe","/s /t 15"){UseShellExecute=false,CreateNoWindow=true});return Good("Desligamento em 15 segundos");case "restart":Process.Start(new ProcessStartInfo("shutdown.exe","/r /t 15"){UseShellExecute=false,CreateNoWindow=true});return Good("Reinicialização em 15 segundos");default:return Fail("Comando desconhecido");}}catch(Exception ex){return Fail(ex.Message);}}

  // Entrada remota limitada a mouse/teclado, somente após autenticação HMAC do protocolo.
  [DllImport("user32.dll", SetLastError=true)] static extern bool SetCursorPos(int X, int Y);
  [DllImport("user32.dll")] static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extraInfo);
  [DllImport("user32.dll", EntryPoint="keybd_event")] static extern void keybd_event(byte vk, ushort scan, uint flags, UIntPtr extraInfo);
  const uint MOUSEEVENTF_LEFTDOWN=0x0002, MOUSEEVENTF_LEFTUP=0x0004,
             MOUSEEVENTF_RIGHTDOWN=0x0008, MOUSEEVENTF_RIGHTUP=0x0010,
             MOUSEEVENTF_MIDDLEDOWN=0x0020, MOUSEEVENTF_MIDDLEUP=0x0040,
             MOUSEEVENTF_MOVE=0x0001, MOUSEEVENTF_WHEEL=0x0800;
  const uint KEYEVENTF_KEYUP=0x0002, KEYEVENTF_UNICODE=0x0004;
  sealed class RemoteInputCommand { public string Type {get;set;} public string Desktop {get;set;} public int X {get;set;} public int Y {get;set;} public string Button {get;set;} public int KeyCode {get;set;} public int[] Keys {get;set;} public bool Down {get;set;} public int Delta {get;set;} public string Text {get;set;} public bool TextEncrypted {get;set;} }
  bool IsUacConsentActive()
  {
   int session=Process.GetCurrentProcess().SessionId;Process[] items=Process.GetProcessesByName("consent");
   try{foreach(Process item in items)try{if(item.SessionId==session)return true;}catch{}}finally{foreach(Process item in items)try{item.Dispose();}catch{}}
   return false;
  }
  bool IsLogonUiActive()
  {
   int session=Process.GetCurrentProcess().SessionId;Process[] items=Process.GetProcessesByName("LogonUI");
   try{foreach(Process item in items)try{if(item.SessionId==session)return true;}catch{}}finally{foreach(Process item in items)try{item.Dispose();}catch{}}
   return false;
  }
  static void LogRemoteInput(string message)
  {
   try{string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"LabComandos","Logs");Directory.CreateDirectory(dir);File.AppendAllText(Path.Combine(dir,"Cliente-Servico-Entrada-UAC.log"),DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+" | CLIENTE | "+message+Environment.NewLine,Encoding.UTF8);}catch{}
  }
  Response RemoteInput(string json)
  {
   try
   {
    if(screenLocked)return Fail("Controle remoto de teclado e mouse suspenso enquanto a tela estiver bloqueada.");
    if(string.IsNullOrWhiteSpace(json)||json.Length>4096)return Fail("Comando de controle inválido.");
    var input=Protocol.Json.Deserialize<RemoteInputCommand>(json);
    if(input==null)return Fail("Comando de controle inválido.");
    if(input.TextEncrypted)
    {
     input.Text=Protocol.DecryptRemoteInputText(input.Text,key);
     input.TextEncrypted=false;
     json=Protocol.Json.Serialize(input);
    }
    // Seleciona a rota pelo desktop real e pelo nível de elevação da janela ativa.
    // Winlogon mantém o caminho UAC já funcional; Default só usa SYSTEM quando
    // o processo em primeiro plano está efetivamente elevado.
    Tuple<string,string,bool> detectedForRouting=DetectInputDesktop();
    bool desktopIsDefault=detectedForRouting!=null && string.Equals(detectedForRouting.Item1,"Default",StringComparison.OrdinalIgnoreCase);
    uint foregroundPid=0;
    bool foregroundElevated=desktopIsDefault && Program.IsSupportedWindows10() && Program.IsForegroundProcessElevated(out foregroundPid);
    bool consentActive=IsUacConsentActive();
    bool logonUiActive=IsLogonUiActive();
    if((consentActive && !desktopIsDefault) || (logonUiActive && !desktopIsDefault) || foregroundElevated)
    {
     input.Desktop=desktopIsDefault?"Default":"Winlogon";
     json=Protocol.Json.Serialize(input);
     bool logonRoute=logonUiActive && !consentActive && !desktopIsDefault;
     string adminAction=logonRoute?"logoninput":"secureinput";
     LogRemoteInput("ROTA PRIVILEGIADA solicitada | ação="+adminAction+"; desktop="+input.Desktop+"; consent.exe="+consentActive+"; LogonUI.exe="+logonUiActive+"; processo elevado="+foregroundElevated+"; PID="+foregroundPid+".");
     Response secure=Protocol.SendAdmin("127.0.0.1",Protocol.MakeUsingClientKey(adminAction,json,key));
     if(secure==null)return Fail("O Serviço Administrativo não retornou confirmação da entrada privilegiada.");
     if(secure.Ok)return secure;
     // Se a rota escolhida já era Default/elevada, não tentar injetar novamente
     // com o processo de integridade média: isso repetiria a falha de UIPI.
     if(input.Desktop=="Default")
     {
      LogRemoteInput("RECUSADA na rota SYSTEM/Default: "+(secure.Message??"sem mensagem"));
      return secure;
     }
     // O UAC pode ter acabado entre a detecção e a execução do auxiliar Winlogon.
     Tuple<string,string,bool> currentDesktop=DetectInputDesktop();
     bool returnedToDefault=currentDesktop!=null && string.Equals(currentDesktop.Item1,"Default",StringComparison.OrdinalIgnoreCase);
     bool helperDesktopUnavailable=returnedToDefault || (!string.IsNullOrEmpty(secure.Message) &&
      (secure.Message.IndexOf("código 33",StringComparison.OrdinalIgnoreCase)>=0 ||
       secure.Message.IndexOf("código 34",StringComparison.OrdinalIgnoreCase)>=0 ||
       secure.Message.IndexOf("código 36",StringComparison.OrdinalIgnoreCase)>=0));
     if(!helperDesktopUnavailable){LogRemoteInput("RECUSADA pelo serviço: "+(secure.Message??"sem mensagem"));return secure;}
     LogRemoteInput("Transição UAC concluída; retomando entrada normal no desktop Default. "+(secure.Message??""));
    }
    if(input.Type=="mouse")
    {
     Rectangle bounds=Screen.PrimaryScreen==null?Rectangle.Empty:Screen.PrimaryScreen.Bounds;
     if(bounds.Width<=0||bounds.Height<=0)return Fail("Nenhuma tela disponível.");
     int x=Math.Max(0,Math.Min(bounds.Width-1,input.X));
     int y=Math.Max(0,Math.Min(bounds.Height-1,input.Y));
     if(!SetCursorPos(bounds.Left+x,bounds.Top+y)){int error=Marshal.GetLastWin32Error();var desktopState=DetectInputDesktop();string name=desktopState==null?"desconhecido":desktopState.Item1;LogRemoteInput("SetCursorPos recusado no caminho normal; Win32="+error+"; desktop="+name+"; sessão="+Process.GetCurrentProcess().SessionId);return Fail("Não foi possível mover o ponteiro. Erro Win32 "+error+"; desktop detectado: "+name+".");}
     string button=(input.Button??"move").ToLowerInvariant();
     if(button=="move")return Good("Ponteiro movido.");
     uint down=button=="right"?MOUSEEVENTF_RIGHTDOWN:button=="middle"?MOUSEEVENTF_MIDDLEDOWN:MOUSEEVENTF_LEFTDOWN;
     uint up=button=="right"?MOUSEEVENTF_RIGHTUP:button=="middle"?MOUSEEVENTF_MIDDLEUP:MOUSEEVENTF_LEFTUP;
     mouse_event(input.Down?down:up,0,0,0,UIntPtr.Zero);
     return Good(input.Down?"Botão pressionado.":"Botão liberado.");
    }
    if(input.Type=="wheel")
    {
     Rectangle bounds=Screen.PrimaryScreen==null?Rectangle.Empty:Screen.PrimaryScreen.Bounds;
     if(bounds.Width<=0||bounds.Height<=0)return Fail("Nenhuma tela disponível.");
     int x=Math.Max(0,Math.Min(bounds.Width-1,input.X));
     int y=Math.Max(0,Math.Min(bounds.Height-1,input.Y));
     if(!SetCursorPos(bounds.Left+x,bounds.Top+y)){int error=Marshal.GetLastWin32Error();var desktopState=DetectInputDesktop();string name=desktopState==null?"desconhecido":desktopState.Item1;LogRemoteInput("SetCursorPos da roda recusado; Win32="+error+"; desktop="+name);return Fail("Não foi possível posicionar o ponteiro para rolagem. Erro Win32 "+error+"; desktop detectado: "+name+".");}
     mouse_event(MOUSEEVENTF_WHEEL,0,0,unchecked((uint)input.Delta),UIntPtr.Zero);
     return Good("Roda do mouse enviada.");
    }
    if(input.Type=="key")
    {
     if(input.KeyCode<1||input.KeyCode>255)return Fail("Tecla inválida.");
     keybd_event((byte)input.KeyCode,0,input.Down?0:KEYEVENTF_KEYUP,UIntPtr.Zero);
     return Good("Tecla enviada.");
    }
    if(input.Type=="combo")
    {
     int[] keys=input.Keys??new int[0];
     if(keys.Length<1||keys.Length>6||keys.Any(k=>k<1||k>255))return Fail("Atalho inválido.");
     foreach(int k in keys)keybd_event((byte)k,0,0,UIntPtr.Zero);
     for(int i=keys.Length-1;i>=0;i--)keybd_event((byte)keys[i],0,KEYEVENTF_KEYUP,UIntPtr.Zero);
     return Good("Atalho enviado.");
    }
    if(input.Type=="text")
    {
     string value=input.Text??"";
     if(value.Length>200)return Fail("Texto muito longo (máximo 200 caracteres por envio).");
     foreach(char ch in value)
     {
      keybd_event(0,(ushort)ch,KEYEVENTF_UNICODE,UIntPtr.Zero);
      keybd_event(0,(ushort)ch,KEYEVENTF_UNICODE|KEYEVENTF_KEYUP,UIntPtr.Zero);
     }
     return Good("Texto enviado.");
    }
    return Fail("Tipo de entrada não permitido.");
   }
   catch(Exception ex){LogRemoteInput("EXCEÇÃO no processamento de entrada: "+ex);return Fail("Falha no controle remoto: "+ex.Message);}
  }

  const uint DESKTOP_READOBJECTS=0x0001;
  const int UOI_NAME=2;
  [DllImport("user32.dll",SetLastError=true)] static extern IntPtr OpenInputDesktop(uint flags,bool inherit,uint desiredAccess);
  [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool GetUserObjectInformation(IntPtr hObj,int index,StringBuilder info,uint length,out uint needed);
  [DllImport("user32.dll",SetLastError=true)] static extern bool CloseDesktop(IntPtr hDesktop);

  // Identifica o desktop de entrada sem tentar contornar ACLs ou trocar a estação segura.
  // A detecção é apenas diagnóstica; a captura normal continua no desktop da sessão do Cliente.
  static Tuple<string,string,bool> DetectInputDesktop()
  {
   IntPtr desktop=IntPtr.Zero;
   try
   {
    desktop=OpenInputDesktop(0,false,DESKTOP_READOBJECTS);
    if(desktop==IntPtr.Zero)return Tuple.Create("Indisponível","Não foi possível consultar o desktop de entrada (acesso negado ou desktop em transição).",false);
    uint needed;var name=new StringBuilder(256);
    if(!GetUserObjectInformation(desktop,UOI_NAME,name,(uint)(name.Capacity*2),out needed))
     return Tuple.Create("Desconhecido","O Windows não forneceu o nome do desktop de entrada.",false);
    string value=name.ToString();
    if(string.Equals(value,"Winlogon",StringComparison.OrdinalIgnoreCase))
     return Tuple.Create(value,"Área de Trabalho Segura detectada (UAC/tela de logon); solicitando captura privilegiada ao serviço.",true);
    if(string.Equals(value,"Default",StringComparison.OrdinalIgnoreCase))
     return Tuple.Create(value,"Área de trabalho normal.",false);
    return Tuple.Create(value,"Desktop de entrada: "+value,false);
   }
   catch(Exception ex){return Tuple.Create("Indisponível","Falha ao consultar desktop: "+ex.Message,false);}
   finally{if(desktop!=IntPtr.Zero)CloseDesktop(desktop);}
  }

  Response CaptureActivitySnapshotIfMouseMoved()
  {
   long now=DateTime.UtcNow.Ticks;
   long previous=Interlocked.Exchange(ref lastSnapshotCheckUtcTicks,now);
   long activity=Interlocked.Read(ref lastMouseActivityUtcTicks);
   string user=CurrentSessionUserName();
   if(activity<=previous)return new Response{Ok=true,Message="Sem movimentação do mouse no intervalo.",UserName=user,Computer=Environment.MachineName};
   if(activityMouseHook==IntPtr.Zero)return new Response{Ok=false,Message="Monitoramento de movimento do mouse indisponível neste Cliente.",UserName=user};
   // Pequena espera após detectar atividade para evitar capturar a tela no exato
   // instante do movimento; executa no worker de rede, não na interface do Cliente.
   Thread.Sleep(1000);
   Response captured=CaptureScreen();
   if(captured==null||!captured.Ok||string.IsNullOrWhiteSpace(captured.ScreenImageBase64))
   {if(captured!=null)captured.UserName=user;return captured??new Response{Ok=false,Message="Captura indisponível.",UserName=user};}
   try
   {
    byte[] source=Convert.FromBase64String(captured.ScreenImageBase64);
    using(var input=new MemoryStream(source))using(var image=Image.FromStream(input))
    {
     double scale=Math.Min(1.0,480.0/Math.Max(1,image.Width));
     int width=Math.Max(1,(int)Math.Round(image.Width*scale));int height=Math.Max(1,(int)Math.Round(image.Height*scale));
     using(var resized=new Bitmap(width,height))using(var graphics=Graphics.FromImage(resized))using(var output=new MemoryStream())
     {
      graphics.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.Low;
      graphics.DrawImage(image,0,0,width,height);
      ImageCodecInfo jpeg=ImageCodecInfo.GetImageEncoders().FirstOrDefault(c=>c.MimeType=="image/jpeg");
      if(jpeg==null)return new Response{Ok=false,Message="Codificador JPEG não disponível.",UserName=user};
      using(var parameters=new EncoderParameters(1)){parameters.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,30L);resized.Save(output,jpeg,parameters);}
      captured.ScreenImageBase64=Convert.ToBase64String(output.ToArray());captured.UserName=user;
      captured.Message="Captura de atividade do mouse.";return captured;
     }
    }
   }
   catch(Exception ex){return new Response{Ok=false,Message="Falha ao reduzir a captura: "+ex.Message,UserName=user};}
  }

  Response CaptureScreen()
  {
   var desktop=DetectInputDesktop();
   // O consent.exe é um segundo indício de UAC: em algumas configurações o
   // processo comum continua vendo "Default" mesmo durante a transição segura.
   bool consentRunning=false;
   try
   {
    int session=Process.GetCurrentProcess().SessionId;
    foreach(Process consent in Process.GetProcessesByName("consent"))
    {
     try { if(consent.SessionId==session) consentRunning=true; }
     catch { }
     finally { try{consent.Dispose();}catch{} }
     if(consentRunning) break;
    }
   }
   catch { }
   bool logonUiRunning=IsLogonUiActive();
   bool secureLikely=desktop.Item3 || consentRunning || logonUiRunning || string.Equals(desktop.Item1,"Indisponível",StringComparison.OrdinalIgnoreCase);
   // Quando houver indício de UAC/logon, não retorna uma captura normal/congelada:
   // exige a imagem produzida pelo auxiliar SYSTEM ou exibe o diagnóstico real.
   if(secureLikely)
   {
    string secureDiagnostic="O Serviço Administrativo não respondeu.";
    try
    {
     string captureAction=logonUiRunning && !consentRunning?"logoncapture":"securecapture";
     Response secure=Protocol.SendAdmin("127.0.0.1",Protocol.MakeUsingClientKey(captureAction,"",key));
     if(secure!=null && secure.Ok && !string.IsNullOrEmpty(secure.ScreenImageBase64)) return secure;
     if(secure!=null && !string.IsNullOrWhiteSpace(secure.Message)) secureDiagnostic=secure.Message;
    }
    catch(Exception ex) { secureDiagnostic=ex.Message; }
    return new Response{Ok=false,Message="Possível UAC / desktop seguro — captura privilegiada indisponível.",Computer=Environment.MachineName,
     DesktopName=desktop.Item1,DesktopStatus="Captura SYSTEM: "+secureDiagnostic,SecureDesktopDetected=true};
   }
   try
   {
    // Captura somente a tela principal da sessão interativa em que o Cliente está executando.
    Rectangle bounds=Screen.PrimaryScreen==null?Rectangle.Empty:Screen.PrimaryScreen.Bounds;
    if(bounds.Width<=0||bounds.Height<=0)return new Response{Ok=false,Message="Nenhuma tela disponível nesta sessão.",DesktopName=desktop.Item1,DesktopStatus=desktop.Item2,SecureDesktopDetected=desktop.Item3,Computer=Environment.MachineName};
    int maxWidth=1600;
    double scale=Math.Min(1.0,(double)maxWidth/bounds.Width);
    int width=Math.Max(1,(int)(bounds.Width*scale));
    int height=Math.Max(1,(int)(bounds.Height*scale));
    using(var original=new Bitmap(bounds.Width,bounds.Height))
    {
     using(var graphics=Graphics.FromImage(original))
      graphics.CopyFromScreen(bounds.Left,bounds.Top,0,0,bounds.Size,CopyPixelOperation.SourceCopy);
     using(var resized=new Bitmap(width,height))
     {
      using(var graphics=Graphics.FromImage(resized))
      {
       graphics.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
       graphics.DrawImage(original,0,0,width,height);
      }
      using(var memory=new MemoryStream())
      {
       ImageCodecInfo jpeg=ImageCodecInfo.GetImageEncoders().FirstOrDefault(c=>c.MimeType=="image/jpeg");
       if(jpeg==null)return new Response{Ok=false,Message="Codificador JPEG não disponível.",DesktopName=desktop.Item1,DesktopStatus=desktop.Item2,SecureDesktopDetected=desktop.Item3,Computer=Environment.MachineName};
       using(var parameters=new EncoderParameters(1))
       {
        parameters.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,85L);
        resized.Save(memory,jpeg,parameters);
       }
       return new Response{Ok=true,Message=desktop.Item2,Computer=Environment.MachineName,
        ScreenImageBase64=Convert.ToBase64String(memory.ToArray()),ScreenWidth=bounds.Width,ScreenHeight=bounds.Height,
        DesktopName=desktop.Item1,DesktopStatus=desktop.Item2,SecureDesktopDetected=desktop.Item3};
      }
     }
    }
   }
   catch(Exception ex){return new Response{Ok=false,Message="Não foi possível capturar a tela: "+ex.Message,DesktopName=desktop.Item1,DesktopStatus=desktop.Item2,SecureDesktopDetected=desktop.Item3};}
  }

  const string UninstallRegistryPath=@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
  Response ListInstalledPrograms()
  {
   var items=new System.Collections.Generic.List<InstalledProgram>();
   foreach(var hive in new[]{RegistryHive.LocalMachine,RegistryHive.CurrentUser})
   foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32})
   {
    try
    {
     using(var baseKey=RegistryKey.OpenBaseKey(hive,view))
     using(var uninstall=baseKey.OpenSubKey(UninstallRegistryPath,false))
     {
      if(uninstall==null)continue;
      foreach(string subKeyName in uninstall.GetSubKeyNames())
      {
       try
       {
        using(var app=uninstall.OpenSubKey(subKeyName,false))
        {
         if(app==null)continue;
         string name=Convert.ToString(app.GetValue("DisplayName"));
         string uninstallString=Convert.ToString(app.GetValue("UninstallString"));
         string quiet=Convert.ToString(app.GetValue("QuietUninstallString"));
         if(string.IsNullOrWhiteSpace(name)||string.IsNullOrWhiteSpace(uninstallString))continue;
         items.Add(new InstalledProgram{
          DisplayName=name.Trim(),Version=(Convert.ToString(app.GetValue("DisplayVersion"))??"").Trim(),
          Publisher=(Convert.ToString(app.GetValue("Publisher"))??"").Trim(),
          Hive=hive==RegistryHive.LocalMachine?"LocalMachine":"CurrentUser",
          View=view==RegistryView.Registry64?"Registry64":"Registry32",SubKey=subKeyName,
          QuietAvailable=!string.IsNullOrWhiteSpace(quiet)});
         if(items.Count>=1200)break;
        }
       }catch{}
       if(items.Count>=1200)break;
      }
     }
    }
    catch(ArgumentException){} // Registry64 não existe em Windows de 32 bits.
    catch(System.Security.SecurityException){}
    catch(UnauthorizedAccessException){}
    if(items.Count>=1200)break;
   }
   items=items.OrderBy(x=>x.DisplayName,StringComparer.CurrentCultureIgnoreCase).ToList();
   return new Response{Ok=true,Message="Inventário coletado: "+items.Count+" entrada(s).",Data=Protocol.Json.Serialize(items)};
  }
  Response UninstallRegisteredProgram(string json)
  {
   try
   {
    if(string.IsNullOrWhiteSpace(json)||json.Length>4096)return Fail("Solicitação de desinstalação inválida.");
    var request=Protocol.Json.Deserialize<UninstallProgramRequest>(json);
    if(request==null||string.IsNullOrWhiteSpace(request.Hive)||string.IsNullOrWhiteSpace(request.View)||string.IsNullOrWhiteSpace(request.SubKey))return Fail("Identificação do programa incompleta.");
    if(request.Hive!="LocalMachine"&&request.Hive!="CurrentUser")return Fail("Origem do registro inválida.");
    if(request.View!="Registry32"&&request.View!="Registry64")return Fail("Visão do registro inválida.");
    if(request.SubKey.Length>255||request.SubKey.Contains("\\")||request.SubKey.Contains("/")||request.SubKey.Contains(".."))return Fail("Chave de desinstalação inválida.");
    RegistryHive hive=request.Hive=="LocalMachine"?RegistryHive.LocalMachine:RegistryHive.CurrentUser;
    RegistryView view=request.View=="Registry64"?RegistryView.Registry64:RegistryView.Registry32;
    string normal=null,quiet=null,name=null;
    using(var baseKey=RegistryKey.OpenBaseKey(hive,view))
    using(var uninstall=baseKey.OpenSubKey(UninstallRegistryPath,false))
    using(var app=uninstall==null?null:uninstall.OpenSubKey(request.SubKey,false))
    {
     if(app==null)return Fail("O programa não está mais registrado neste computador.");
     name=Convert.ToString(app.GetValue("DisplayName"));
     normal=Convert.ToString(app.GetValue("UninstallString"));
     quiet=Convert.ToString(app.GetValue("QuietUninstallString"));
    }
    bool hasQuietCommand=!string.IsNullOrWhiteSpace(quiet);
    string command=hasQuietCommand?quiet:normal;
    if(string.IsNullOrWhiteSpace(command))return Fail("O registro não contém um comando de desinstalação.");
    string executable,args;ClientContext.SplitUninstallCommand(command,out executable,out args);
    if(string.IsNullOrWhiteSpace(executable))return Fail("Não foi possível interpretar o desinstalador registrado.");
    // Estratégias silenciosas genéricas e conservadoras: MSI, Inno Setup e comando silencioso
    // explicitamente registrado pelo fabricante. Não injeta /S indiscriminadamente em qualquer EXE.
    bool isQuiet=hasQuietCommand;
    string strategy=hasQuietCommand?"QuietUninstallString do fabricante":"";
    if(!hasQuietCommand && TryBuildSilentUninstall(executable,ref args,out strategy))isQuiet=true;
    var psi=new ProcessStartInfo{FileName=Environment.ExpandEnvironmentVariables(executable),Arguments=Environment.ExpandEnvironmentVariables(args??""),UseShellExecute=true,WorkingDirectory=Environment.GetFolderPath(Environment.SpecialFolder.System),WindowStyle=ProcessWindowStyle.Normal};
    Process process=Process.Start(psi);
    if(process==null)return Fail("O Windows não iniciou o desinstalador.");
    int pid=process.Id;
    if(!isQuiet)
    {
     process.Dispose();
     return Good("Desinstalador original aberto para "+(name??"programa")+" (PID "+pid+"). Conclua o assistente no computador remoto; esta mensagem confirma apenas a abertura, não a remoção.");
    }
    if(isQuiet)
    {
     bool exited=false;try{exited=process.WaitForExit(120000);}catch{}
     if(exited)
     {
      int code=process.ExitCode;process.Dispose();
      if(code==0)return Good("Desinstalação silenciosa concluída pelo método "+strategy+": "+name+" (código 0).");
      if(code==3010||code==1641)return Good("Desinstalador terminou; reinicialização necessária para concluir: "+name+" (código "+code+"). Método: "+strategy+".");
      return Fail("Desinstalador terminou com código "+code+": "+name+". Método: "+strategy+". Consulte o log do fabricante.");
     }
     process.Dispose();return Good("Desinstalador silencioso iniciado pelo método "+strategy+", mas excedeu 120 s de espera. Programa: "+name+" (PID "+pid+"). Verifique o estado no PC.");
    }
    return Fail("Não foi possível determinar o resultado da desinstalação de "+(name??"programa")+".");
   }
   catch(System.ComponentModel.Win32Exception ex){return Fail("Windows não permitiu iniciar o desinstalador. Pode ser necessária autorização administrativa/UAC: "+ex.Message);}
   catch(Exception ex){return Fail("Falha ao desinstalar: "+ex.Message);}
   // Retorno de segurança explícito fora do try/catch para compiladores C# antigos.
   return Fail("A desinstalação terminou sem produzir um resultado.");
  }
  static bool TryBuildSilentUninstall(string executable,ref string arguments,out string strategy)
  {
   strategy="";
   string exe=Path.GetFileNameWithoutExtension(Environment.ExpandEnvironmentVariables(executable??""));
   string lower=(arguments??"").ToLowerInvariant();
   // Windows Installer: converte /I ou /i em remoção /x e usa modo quieto.
   if(string.Equals(exe,"msiexec",StringComparison.OrdinalIgnoreCase))
   {
    string a=arguments??"";
    a=System.Text.RegularExpressions.Regex.Replace(a,@"(?i)(^|\s)/(i|package)(?=\s|\{|[0-9a-f])",m=>m.Groups[1].Value+"/x");
    if(!HasSwitch(a,"/x")&&!HasSwitch(a,"/uninstall"))return false;
    if(!HasSwitch(a,"/qn")&&!HasSwitch(a,"/quiet")&&!HasSwitch(a,"/q"))a+=" /qn";
    if(!HasSwitch(a,"/norestart"))a+=" /norestart";
    arguments=a.Trim();strategy="Windows Installer (MSI /qn)";return true;
   }
   // Inno Setup usa normalmente unins*.exe e documenta /VERYSILENT.
   if(exe.StartsWith("unins",StringComparison.OrdinalIgnoreCase))
   {
    if(!HasSwitch(arguments,"/VERYSILENT"))arguments=(arguments+" /VERYSILENT").Trim();
    if(!HasSwitch(arguments,"/SUPPRESSMSGBOXES"))arguments+=" /SUPPRESSMSGBOXES";
    if(!HasSwitch(arguments,"/NORESTART"))arguments+=" /NORESTART";
    if(!HasSwitch(arguments,"/SP-"))arguments+=" /SP-";
    strategy="Inno Setup (/VERYSILENT)";return true;
   }
   return false;
  }
  static bool HasSwitch(string arguments,string value)
  {
   if(string.IsNullOrWhiteSpace(arguments))return false;
   return arguments.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries).Any(x=>string.Equals(x,value,StringComparison.OrdinalIgnoreCase));
  }
  internal static void SplitUninstallCommand(string command,out string executable,out string arguments)
  {
   executable="";arguments="";command=(command??"").Trim();if(command.Length==0)return;
   if(command[0]=='"')
   {
    int end=command.IndexOf('"',1);if(end<0)return;
    executable=command.Substring(1,end-1).Trim();arguments=command.Substring(end+1).Trim();return;
   }
   int exeEnd=command.IndexOf(".exe",StringComparison.OrdinalIgnoreCase);
   if(exeEnd>=0){exeEnd+=4;executable=command.Substring(0,exeEnd).Trim().Trim('"');arguments=command.Substring(exeEnd).Trim();return;}
   int space=command.IndexOf(' ');if(space<0)executable=command;else{executable=command.Substring(0,space).Trim().Trim('"');arguments=command.Substring(space+1).Trim();}
  }
  // Fecha janelas visíveis da sessão interativa com WM_CLOSE (fechamento normal).
  // No Explorer, limita-se às janelas de pastas; desktop e barra de tarefas são preservados.
  delegate bool EnumWindowsProc(IntPtr hwnd,IntPtr lParam);
  [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc callback,IntPtr lParam);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,StringBuilder className,int max);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint processId);
  [DllImport("user32.dll",SetLastError=true)] static extern bool PostMessage(IntPtr hwnd,uint message,IntPtr wParam,IntPtr lParam);
  const uint WM_CLOSE=0x0010;
  static readonly System.Collections.Generic.HashSet<string> protectedCloseProcesses=new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase){
   "LabComandosCliente","LabComandosMaster","System","Idle","Registry","smss","csrss","wininit","winlogon","services","lsass","svchost","fontdrvhost","dwm","sihost","taskhostw","ctfmon","StartMenuExperienceHost","ShellExperienceHost","SearchHost","SearchIndexer","RuntimeBroker","SecurityHealthService","MsMpEng","spoolsv","audiodg","conhost"
  };
  static int closeRequested,closeFailed,closeSkipped;
  static uint interactiveSession;
  static bool CloseVisibleWindow(IntPtr hwnd,IntPtr lParam){
   try{
    if(!IsWindowVisible(hwnd))return true;
    uint pid;GetWindowThreadProcessId(hwnd,out pid);if(pid==0)return true;
    using(Process proc=Process.GetProcessById((int)pid)){
     if(proc.Id==Process.GetCurrentProcess().Id||proc.SessionId!=(int)interactiveSession||protectedCloseProcesses.Contains(proc.ProcessName)){closeSkipped++;return true;}
     var cls=new StringBuilder(128);GetClassName(hwnd,cls,cls.Capacity);string className=cls.ToString();
     if(string.Equals(proc.ProcessName,"explorer",StringComparison.OrdinalIgnoreCase)){
      if(!string.Equals(className,"CabinetWClass",StringComparison.OrdinalIgnoreCase)&&!string.Equals(className,"ExploreWClass",StringComparison.OrdinalIgnoreCase)){closeSkipped++;return true;}
     }
     // Evita fechar desktop, barra de tarefas, menus e superfícies centrais do Windows.
     if(className=="Shell_TrayWnd"||className=="Shell_SecondaryTrayWnd"||className=="Progman"||className=="WorkerW"||className=="Windows.UI.Core.CoreWindow"){closeSkipped++;return true;}
     if(PostMessage(hwnd,WM_CLOSE,IntPtr.Zero,IntPtr.Zero))closeRequested++;else closeFailed++;
    }
   }catch{closeFailed++;}
   return true;
  }
  Response CloseUserApps(){
   closeRequested=0;closeFailed=0;closeSkipped=0;interactiveSession=(uint)Process.GetCurrentProcess().SessionId;
   try{EnumWindows(CloseVisibleWindow,IntPtr.Zero);}
   catch(Exception ex){return Fail("Falha ao enumerar janelas dos aplicativos: "+ex.Message);}
   return Good("Solicitado fechamento normal de "+closeRequested+" janela(s), incluindo jogos e pastas abertas; "+closeFailed+" falha(s). "+closeSkipped+" janela(s) protegida(s)/ignoradas. Documentos não salvos podem solicitar confirmação; nenhum processo foi encerrado à força.");
  }
  Response LaunchConfiguredChrome(string json,bool requireUrl){
   try{
    var opt=Protocol.Json.Deserialize<BrowserRequest>(json??"");if(opt==null)return Fail("Opções do navegador inválidas.");
    string target=opt.Url??"";Uri uri;
    if(requireUrl){if(!Uri.TryCreate(target,UriKind.Absolute,out uri)||(uri.Scheme!="http"&&uri.Scheme!="https"))return Fail("URL inválida (use http ou https).");target=uri.AbsoluteUri;}
    else target="";
    string path=FindChrome();if(path==null)return Fail("Google Chrome não encontrado.");
    var args=new System.Collections.Generic.List<string>();
    if(opt.Incognito)args.Add("--incognito");
    if(opt.NewWindow)args.Add("--new-window");
    if(opt.Maximized)args.Add("--start-maximized");
    if(opt.SeparateProfile){string profile=Path.Combine(Path.GetTempPath(),"ChromeTempProfile");args.Add("--no-first-run");args.Add("--no-default-browser-check");args.Add("--user-data-dir=\""+profile.Replace("\"","")+"\"");}
    if(requireUrl)args.Add("\""+target.Replace("\"","")+"\"");
    Process.Start(new ProcessStartInfo(path,string.Join(" ",args.ToArray())){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path)});
    return Good(requireUrl?"Site solicitado: "+target:"Chrome solicitado com opções do Master.");
   }catch(Exception ex){return Fail("Falha ao abrir Chrome: "+ex.Message);}
  }
  Response LaunchChrome(string url){
   try{
    // O Cliente roda na sessão interativa do usuário (HKCU\Run).
    // Perfil dedicado evita o seletor de perfis do Chrome habitual.
    string chrome=FindChrome();
    if(chrome==null)return Fail("Google Chrome não encontrado neste computador.");
    string profile=Path.Combine(Path.GetTempPath(),"ChromeTempProfile");
    string args="--incognito --new-window --start-maximized --no-first-run --no-default-browser-check --user-data-dir=\""+profile+"\"";
    if(!string.IsNullOrEmpty(url))args+=" \""+url.Replace("\"","")+"\"";
    Process.Start(new ProcessStartInfo(chrome,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(chrome)});
    return Good(string.IsNullOrEmpty(url)?"Chrome anônimo solicitado.":"Site solicitado: "+url);
   }catch(Exception ex){return Fail("Falha ao abrir Chrome: "+ex.Message);}
  }
  static string FindChrome(){
   // A versão x86 do Cliente pode enxergar ProgramFiles como Program Files (x86).
   // ProgramW6432 aponta para a pasta real de aplicativos 64 bits.
   var paths=new System.Collections.Generic.List<string>();
   string drive=Environment.GetEnvironmentVariable("SystemDrive")??"C:";
   string native64=Environment.GetEnvironmentVariable("ProgramW6432");
   if(!string.IsNullOrWhiteSpace(native64))paths.Add(Path.Combine(native64,@"Google\Chrome\Application\chrome.exe"));
   paths.Add(Path.Combine(drive+@"\Program Files",@"Google\Chrome\Application\chrome.exe"));
   paths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"Google\Chrome\Application\chrome.exe"));
   paths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Google\Chrome\Application\chrome.exe"));
   paths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Google\Chrome\Application\chrome.exe"));
   // Registro de instalação: localização efetiva do executável.
   try{
    foreach(var hive in new[]{Registry.CurrentUser,Registry.LocalMachine}){
     foreach(var keyName in new[]{@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe",@"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe"}){
      using(var key=hive.OpenSubKey(keyName)){
       var path=key==null?null:key.GetValue(null) as string;
       if(!string.IsNullOrWhiteSpace(path))paths.Add(path.Trim().Trim('"'));
      }
     }
    }
   }catch(System.Security.SecurityException){}catch(UnauthorizedAccessException){}
   foreach(string path in paths)if(!string.IsNullOrWhiteSpace(path)&&File.Exists(path))return path;
   return null;
  }
  Response Launch(string file,string args){try{Process.Start(new ProcessStartInfo(file,args){UseShellExecute=true});return Good("Solicitação enviada: "+file);}catch(Exception ex){return Fail("Falha ao abrir "+file+": "+ex.Message);}}
 }
}
