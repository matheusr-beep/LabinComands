using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.ServiceProcess;
using System.Threading;
using LabComandos;

namespace LabCliente
{
    // O agendador roda como SYSTEM. Este mecanismo NÃO repete indefinidamente
    // atualizações que falharam e não inicia dois Clientes ao mesmo tempo.
    internal static class SafeUpdater
    {
        const string UpdateMutex = @"Global\LabComandos_Update_45980";
        const string RelaunchMutex = @"Local\LabComandos_Relaunch_45980";

        internal static void ApplyPending()
        {
            using (var single = new Mutex(false, UpdateMutex))
            {
                bool acquired = false;
                try { acquired = single.WaitOne(0, false); }
                catch (AbandonedMutexException) { acquired = true; }
                if (!acquired) return;
                try { ApplySingleTransaction(); }
                finally { single.ReleaseMutex(); }
            }
        }

        static void ApplySingleTransaction()
        {
            if (!File.Exists(ClientDeployment.PendingPath)) return;
            bool paused = false, replaced = false, verified = false, rollbackFailed = false, adminServiceStopped = false;
            Version previous = null, incoming = null;
            string failure = "";
            try
            {
                if (!File.Exists(ClientDeployment.StagedExe) || !File.Exists(ClientDeployment.PublicKey))
                    throw new InvalidDataException("Arquivo ou chave da atualização ausente.");
                var manifest = Protocol.Json.Deserialize<ClientUpdateManifest>(
                    File.ReadAllText(ClientDeployment.PendingPath));
                string reason;
                if (!ClientDeployment.ValidateBinary(ClientDeployment.StagedExe, manifest,
                    File.ReadAllText(ClientDeployment.PublicKey), false, out reason))
                    throw new InvalidDataException(reason);
                incoming = new Version(manifest.Version);
                previous = AssemblyName.GetAssemblyName(ClientDeployment.InstalledExe).Version;
                if (incoming.CompareTo(previous) <= 0)
                {
                    // Retomada de uma tarefa que foi interrompida DEPOIS da troca:
                    // não repetir instalação nem iniciar um segundo processo.
                    if (incoming.Equals(previous))
                    {
                        if (WaitForVersion(incoming, 6500) ||
                            !InteractiveClientStarter.ActiveConsoleUserPresent())
                        {
                            WriteStatus("OK_RECONCILIADO", incoming.ToString(),
                                "Binário já instalado; transação anterior recuperada sem nova troca.");
                            return;
                        }
                        string priorBackup = ClientDeployment.InstalledExe + ".bak";
                        if (File.Exists(priorBackup))
                        {
                            // Novo binário ficou no disco, mas não iniciou; restaurar o backup.
                            previous = AssemblyName.GetAssemblyName(priorBackup).Version;
                            replaced = true;
                            throw new IOException("Atualização anterior interrompida sem Cliente online; restaurando backup.");
                        }
                    }
                    throw new InvalidDataException("Versão já instalada ou anterior; atualização descartada.");
                }

                // A sentinela solicita o encerramento GRACIOSO do Cliente instalado.
                File.WriteAllText(ClientDeployment.PauseFlag, manifest.Version);
                paused = true;
                adminServiceStopped = StopAdminServiceForUpdate();
                if (!WaitForInstalledClientToExit(35000))
                    throw new IOException("Cliente instalado não encerrou. Tentativa encerrada sem repetição automática.");

                string fresh = ClientDeployment.InstalledExe + ".new";
                try
                {
                    File.Copy(ClientDeployment.StagedExe, fresh, true);
                    if (!string.Equals(Protocol.HashFile(fresh), manifest.Sha256, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Falha de integridade na cópia protegida.");
                    // File.Replace cria .bak antes da troca e preserva um rollback local.
                    File.Replace(fresh, ClientDeployment.InstalledExe,
                        ClientDeployment.InstalledExe + ".bak", true);
                    replaced = true;
                    if (!string.Equals(Protocol.HashFile(ClientDeployment.InstalledExe), manifest.Sha256,
                        StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Executável instalado não passou na verificação de integridade.");
                }
                finally { TryDelete(fresh); }

                // Libera os reiniciadores na sessão do usuário apenas depois da troca.
                TryDelete(ClientDeployment.PauseFlag);
                paused = false;
                if (WaitForVersion(incoming, 12000)) verified = true;
                else
                {
                    // Backup: SYSTEM inicia na sessão interativa, nunca na Session 0.
                    InteractiveClientStarter.StartForConsoleUser();
                    verified = WaitForVersion(incoming, 35000);
                }
                if (!verified && !InteractiveClientStarter.ActiveConsoleUserPresent())
                {
                    // Sem sessão: a chave HKLM\Run iniciará o Cliente no próximo login.
                    UpdateRegistryVersion(incoming.ToString());
                    string nextHelper = ScheduleUpdaterRefresh(incoming);
                    WriteStatus("INSTALADA_AGUARDANDO_LOGIN", incoming.ToString(),
                        "Executável instalado; sem usuário conectado para validar a reinicialização. " + nextHelper);
                    return;
                }
                if (!verified)
                    throw new IOException("Nova versão não respondeu ao ping autenticado. Iniciando rollback.");

                UpdateRegistryVersion(incoming.ToString());
                string helperNote = ScheduleUpdaterRefresh(incoming);
                WriteStatus("OK", incoming.ToString(), "Cliente respondeu ao ping autenticado. " + helperNote);
            }
            catch (Exception ex)
            {
                failure = ex.Message;
                if (replaced)
                {
                    try
                    {
                        // Não sobrescrever EXE ainda em execução: primeiro pedir parada.
                        File.WriteAllText(ClientDeployment.PauseFlag, "rollback");
                        paused = true;
                        if (!WaitForInstalledClientToExit(20000))
                            throw new IOException("Nova instância ainda ativa; mantenha backup e repare localmente.");
                        string backup = ClientDeployment.InstalledExe + ".bak";
                        if (!File.Exists(backup)) throw new FileNotFoundException("Backup local ausente.", backup);
                        File.Copy(backup, ClientDeployment.InstalledExe, true);
                        if (previous != null) UpdateRegistryVersion(previous.ToString());
                        TryDelete(ClientDeployment.PauseFlag);
                        paused = false;
                        InteractiveClientStarter.StartForConsoleUser();
                        if (previous != null && !WaitForVersion(previous, 20000) &&
                            InteractiveClientStarter.ActiveConsoleUserPresent())
                            failure += " | Restauração feita, mas Cliente antigo não respondeu; abra-o manualmente.";
                        WriteStatus("RESTAURADA", previous == null ? "?" : previous.ToString(), failure);
                    }
                    catch (Exception rollback)
                    {
                        rollbackFailed = true;
                        WriteStatus("ERRO_RECUPERACAO", "?", failure + " | " + rollback.Message);
                    }
                }
                else
                {
                    WriteStatus("FALHA_SEM_TROCA", previous == null ? "?" : previous.ToString(), failure);
                }
            }
            finally
            {
                if (paused) TryDelete(ClientDeployment.PauseFlag);
                if (adminServiceStopped) StartAdminServiceAfterUpdate();
                // Consome a transação mesmo na falha: nada de ciclos a cada minuto.
                // Mantém .bak para recuperação e o registro last-update para diagnóstico.
                TryDelete(ClientDeployment.PendingPath);
                TryDelete(ClientDeployment.StagedExe);
                TryDelete(ClientDeployment.StagedExe + ".part");
                // Se a tentativa falhou antes da troca, recuperar a versão antiga
                // mesmo que não haja um auxiliar de relançamento em execução.
                if (!replaced && !rollbackFailed && !InstalledProcessExists() && !PortInUse())
                    InteractiveClientStarter.StartForConsoleUser();
            }
        }

        static bool StopAdminServiceForUpdate()
        {
            try
            {
                using (var service = new ServiceController("LabComandosAdmin"))
                {
                    if (service.Status == ServiceControllerStatus.Stopped) return false;
                    service.Stop(); service.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20));
                    return true;
                }
            }
            catch { return false; }
        }
        static void StartAdminServiceAfterUpdate()
        {
            try { using (var service = new ServiceController("LabComandosAdmin")) { if (service.Status != ServiceControllerStatus.Running) { service.Start(); service.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20)); } } }
            catch { WriteStatus("AVISO_SERVICO", "?", "O Cliente foi atualizado, mas o Serviço Administrativo não iniciou. Execute o reparo local como administrador."); }
        }

        internal static bool WaitForInstalledClientToExit(int timeoutMs)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                if (!InstalledProcessExists()) return true;
                Thread.Sleep(400);
            }
            return !InstalledProcessExists();
        }

        internal static bool InstalledProcessExists()
        {
            foreach (var p in Process.GetProcessesByName("LabComandosCliente"))
            {
                try
                {
                    if (string.Equals(Path.GetFullPath(p.MainModule.FileName),
                        Path.GetFullPath(ClientDeployment.InstalledExe), StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                catch { /* Não interromper processos que não conseguimos identificar. */ }
                finally { p.Dispose(); }
            }
            return false;
        }

        static bool WaitForVersion(Version expected, int timeoutMs)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                try
                {
                    string key = File.ReadAllText(ClientDeployment.CommonKey).Trim();
                    Response response = Protocol.Send("127.0.0.1", Protocol.MakeUsingClientKey("ping", "", key));
                    Version actual;
                    if (response != null && response.Ok &&
                        Version.TryParse(response.ClientVersion, out actual) && actual.Equals(expected))
                        return true;
                }
                catch { }
                Thread.Sleep(800);
            }
            return false;
        }

        static void UpdateRegistryVersion(string version)
        {
            using (var un = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\LabComandosCliente", true))
                if (un != null) un.SetValue("DisplayVersion", version);
        }

        static string ScheduleUpdaterRefresh(Version incoming)
        {
            try
            {
                string updater = ClientDeployment.UpdaterExe;
                if (AssemblyName.GetAssemblyName(updater).Version.CompareTo(incoming) >= 0)
                    return "Atualizador já compatível.";
                string next = updater + ".next";
                File.Copy(ClientDeployment.InstalledExe, next, true);
                if (!MoveFileEx(next, updater, 0x4 | 0x1))
                    return "Auxiliar ainda antigo; reparo local recomendado.";
                return "Atualizador auxiliar será renovado na próxima reinicialização do Windows.";
            }
            catch (Exception ex) { return "Atualizador auxiliar requer reparo: " + ex.Message; }
        }

        static void WriteStatus(string state, string version, string detail)
        {
            try { File.WriteAllText(ClientDeployment.ResultPath,
                state + " | " + version + " | " + DateTime.Now.ToString("s") + " | " + detail); }
            catch { }
        }
        static void TryDelete(string file) { try { if (File.Exists(file)) File.Delete(file); } catch { } }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool MoveFileEx(string existing, string replacement, int flags);

        // Executado uma vez por sessão de usuário. NÃO abre uma segunda cópia.
        internal static void WaitAndRelaunch()
        {
            using (var mutex = new Mutex(false, RelaunchMutex))
            {
                bool acquired = false;
                try { acquired = mutex.WaitOne(0, false); }
                catch (AbandonedMutexException) { acquired = true; }
                if (!acquired) return;
                try
                {
                    for (int i = 0; i < 140 && File.Exists(ClientDeployment.PauseFlag); i++)
                        Thread.Sleep(500);
                    if (File.Exists(ClientDeployment.PauseFlag)) return; // Atualização ainda em curso.
                    if (InstalledProcessExists() || PortInUse()) return;
                    Thread.Sleep(400); // Liberação definitiva do socket.
                    if (!InstalledProcessExists() && !PortInUse() && File.Exists(ClientDeployment.InstalledExe))
                        Process.Start(new ProcessStartInfo(ClientDeployment.InstalledExe) { UseShellExecute = false });
                }
                catch { /* O SYSTEM tentará recuperar; caso contrário, próximo logon. */ }
                finally { mutex.ReleaseMutex(); }
            }
        }
        internal static bool PortInUse()
        {
            try
            {
                using (var client = new System.Net.Sockets.TcpClient())
                {
                    var connect = client.BeginConnect("127.0.0.1", Protocol.Port, null, null);
                    try { return connect.AsyncWaitHandle.WaitOne(180); }
                    finally { connect.AsyncWaitHandle.Close(); }
                }
            }
            catch { return false; }
        }
    }

    // SYSTEM só pode iniciar uma aplicação de desktop com o token da sessão ativa.
    // Compatível com Windows 7 e Windows 10; não executa na Session 0.
    internal static class InteractiveClientStarter
    {
        const uint CREATE_UNICODE_ENVIRONMENT = 0x00000400;
        [DllImport("kernel32.dll")] static extern uint WTSGetActiveConsoleSessionId();
        [DllImport("wtsapi32.dll", SetLastError = true)] static extern bool WTSQueryUserToken(uint sessionId, out IntPtr token);
        [DllImport("userenv.dll", SetLastError = true)] static extern bool CreateEnvironmentBlock(out IntPtr env, IntPtr token, bool inherit);
        [DllImport("userenv.dll")] static extern bool DestroyEnvironmentBlock(IntPtr env);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool CloseHandle(IntPtr handle);
        [DllImport("advapi32.dll", EntryPoint = "CreateProcessAsUserW", CharSet = CharSet.Unicode,
            SetLastError = true)]
        static extern bool CreateProcessAsUser(IntPtr token, string applicationName,
            StringBuilder commandLine, IntPtr processAttributes, IntPtr threadAttributes,
            bool inheritHandles, uint flags, IntPtr environment, string currentDirectory,
            ref StartupInfo startup, out ProcessInfo processInfo);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct StartupInfo
        {
            public int cb; public string lpReserved; public string lpDesktop;
            public string lpTitle; public int dwX; public int dwY; public int dwXSize;
            public int dwYSize; public int dwXCountChars; public int dwYCountChars;
            public int dwFillAttribute; public int dwFlags; public short wShowWindow;
            public short cbReserved2; public IntPtr lpReserved2; public IntPtr hStdInput;
            public IntPtr hStdOutput; public IntPtr hStdError;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct ProcessInfo { public IntPtr hProcess; public IntPtr hThread; public int processId; public int threadId; }

        internal static bool ActiveConsoleUserPresent()
        {
            IntPtr token = IntPtr.Zero;
            try
            {
                uint session = WTSGetActiveConsoleSessionId();
                return session != 0xFFFFFFFF && WTSQueryUserToken(session, out token);
            }
            catch { return false; }
            finally { if (token != IntPtr.Zero) CloseHandle(token); }
        }
        internal static bool StartForConsoleUser()
        {
            if (SafeUpdater.InstalledProcessExists() || SafeUpdater.PortInUse()) return false;
            if (!File.Exists(ClientDeployment.InstalledExe)) return false;
            IntPtr token = IntPtr.Zero, env = IntPtr.Zero;
            try
            {
                uint session = WTSGetActiveConsoleSessionId();
                if (session == 0xFFFFFFFF || !WTSQueryUserToken(session, out token)) return false;
                CreateEnvironmentBlock(out env, token, false);
                var start = new StartupInfo { cb = Marshal.SizeOf(typeof(StartupInfo)), lpDesktop = "winsta0\\default" };
                ProcessInfo process;
                bool launched = CreateProcessAsUser(token, ClientDeployment.InstalledExe,
                    new StringBuilder("\"" + ClientDeployment.InstalledExe + "\""),
                    IntPtr.Zero, IntPtr.Zero, false, env == IntPtr.Zero ? 0u : CREATE_UNICODE_ENVIRONMENT,
                    env, ClientDeployment.BaseFolder, ref start, out process);
                if (launched)
                {
                    CloseHandle(process.hThread);
                    CloseHandle(process.hProcess);
                }
                return launched;
            }
            catch { return false; }
            finally
            {
                if (env != IntPtr.Zero) DestroyEnvironmentBlock(env);
                if (token != IntPtr.Zero) CloseHandle(token);
            }
        }
    }
}
