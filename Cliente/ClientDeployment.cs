using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Linq;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using LabComandos;

namespace LabCliente
{
    internal static class ClientDeployment
    {
        internal static readonly string Root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "LabComandos");
        internal static readonly string Incoming = Path.Combine(Root, "Updates");
        internal static readonly string BaseFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "LabComandos");
        internal static readonly string InstalledExe = Path.Combine(BaseFolder, Protocol.ClientExecutableName);
        internal static readonly string UpdaterExe = Path.Combine(BaseFolder, "LabComandosUpdater.exe");
        internal static readonly string PublicKey = Path.Combine(BaseFolder, "update-public.xml");
        internal static readonly string CommonKey = Path.Combine(Root, "client-key.txt");
        internal static readonly string IdentityPath = Path.Combine(Root, "client.id");
        internal static readonly string MasterAddressPath = Path.Combine(Root, "master-address.txt");
        // A pasta compartilhada do sistema é intencionalmente somente leitura para usuários
        // comuns. Por isso, o endereço aprendido pelo processo interativo é persistido também
        // no perfil do usuário, que é gravável sem enfraquecer as permissões de ProgramData.
        internal static readonly string UserMasterAddressPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LabComandos", "master-address.txt");

        private static string ReadMasterAddress(string path)
        {
            try
            {
                if (!File.Exists(path)) return "";
                string value = File.ReadAllText(path, Encoding.UTF8).Trim();
                IPAddress parsed;
                return IPAddress.TryParse(value, out parsed) && parsed.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !IPAddress.IsLoopback(parsed)
                    ? parsed.ToString() : "";
            }
            catch { return ""; }
        }

        internal static string GetLastMasterAddress()
        {
            // O perfil do usuário tem prioridade para que um endereço DHCP recém-descoberto
            // prevaleça sobre eventual valor antigo somente leitura em ProgramData.
            string userAddress = ReadMasterAddress(UserMasterAddressPath);
            return !string.IsNullOrWhiteSpace(userAddress) ? userAddress : ReadMasterAddress(MasterAddressPath);
        }

        internal static bool SaveMasterAddress(string address)
        {
            IPAddress parsed;
            if (!IPAddress.TryParse(address, out parsed) || parsed.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork || IPAddress.IsLoopback(parsed)) return false;
            string value = parsed.ToString();

            // Tenta manter o arquivo compartilhado atualizado quando a instalação permitir.
            // Em instalações com ACL restritiva, grava no perfil do usuário sem falhar em silêncio.
            try
            {
                Directory.CreateDirectory(Root);
                File.WriteAllText(MasterAddressPath, value, new UTF8Encoding(false));
                if (string.Equals(ReadMasterAddress(MasterAddressPath), value, StringComparison.Ordinal)) return true;
            }
            catch { }

            try
            {
                string directory = Path.GetDirectoryName(UserMasterAddressPath);
                Directory.CreateDirectory(directory);
                string temporary = UserMasterAddressPath + ".tmp";
                File.WriteAllText(temporary, value, new UTF8Encoding(false));
                if (File.Exists(UserMasterAddressPath))
                {
                    try { File.Replace(temporary, UserMasterAddressPath, null); }
                    catch { File.Delete(UserMasterAddressPath); File.Move(temporary, UserMasterAddressPath); }
                }
                else File.Move(temporary, UserMasterAddressPath);
                return string.Equals(ReadMasterAddress(UserMasterAddressPath), value, StringComparison.Ordinal);
            }
            catch
            {
                try { string temporary = UserMasterAddressPath + ".tmp"; if (File.Exists(temporary)) File.Delete(temporary); } catch { }
                return false;
            }
        }

        // O serviço administrativo (SYSTEM) também chama este método na inicialização,
        // garantindo que instalações antigas recebam uma identidade legível pelo usuário.
        internal static string GetOrCreateClientIdentity()
        {
            try
            {
                if (File.Exists(IdentityPath))
                {
                    string saved=File.ReadAllText(IdentityPath,Encoding.UTF8).Trim();
                    Guid parsed; if(Guid.TryParse(saved,out parsed)) return parsed.ToString("D");
                }
                Directory.CreateDirectory(Root);
                string id=Guid.NewGuid().ToString("D");
                File.WriteAllText(IdentityPath,id,new UTF8Encoding(false));
                return id;
            }
            catch
            {
                // Modo portátil/instalação legada sem permissão de escrita em ProgramData.
                string fallback=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"LabComandos","client.id");
                Directory.CreateDirectory(Path.GetDirectoryName(fallback));
                if(File.Exists(fallback))
                {
                    string saved=File.ReadAllText(fallback,Encoding.UTF8).Trim();
                    Guid parsed; if(Guid.TryParse(saved,out parsed)) return parsed.ToString("D");
                }
                string id=Guid.NewGuid().ToString("D");
                File.WriteAllText(fallback,id,new UTF8Encoding(false));
                return id;
            }
        }
        internal static readonly string AdminRoot = Path.Combine(Root, "AdminService");
        internal static readonly string AdminKey = Path.Combine(AdminRoot, "admin-key.dat");
        internal static readonly string SecurityVersionPath = Path.Combine(Root, "security-version.txt");
        internal static readonly string PendingPath = Path.Combine(Incoming, "pending.json");
        internal static readonly string StagedExe = Path.Combine(Incoming, "client-update.exe");
        // Somente SYSTEM/Administradores podem escrever esta sentinela; não fica na pasta de uploads.
        internal static readonly string PauseFlag = Path.Combine(Root, "pause-for-update.flag");
        internal static readonly string ResultPath = Path.Combine(Root, "last-update.txt");
        internal static string VersionString { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(); } }
        internal static string UpdaterVersionString {
            get {
                try { return AssemblyName.GetAssemblyName(UpdaterExe).Version.ToString(); }
                catch { return ""; }
            }
        }

        internal static string LastUpdateStatus() {
            try {return File.Exists(ResultPath) ? File.ReadAllText(ResultPath).Trim() : "";}
            catch {return "";}
        }
        internal static bool IsInstalledProcess { get {
            return string.Equals(Path.GetFullPath(Application.ExecutablePath), Path.GetFullPath(InstalledExe),
                StringComparison.OrdinalIgnoreCase);
        } }
        internal static bool IsElevated { get {
            try {return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);}
            catch {return false;}
        } }

        internal static bool HandleStartup(string[] args)
        {
            if (args.Length > 0)
            {
                try
                {
                    switch (args[0].ToLowerInvariant())
                    {
                        case "--install": Install(args.Length > 1 ? args[1] : null);return true;
                        case "--apply-pending": ApplyPending();return true;
                        case "--relaunch": WaitAndRelaunch(args.Length > 1 ? args[1] : "");return true;
                        case "--uninstall": Uninstall();return true;
                        case "--repair-firewall": RepairFirewall();return true;
                        case "--repair-updater": RepairUpdater();return true;
                    }
                }
                catch (Exception ex)
                {
                    if (args[0] != "--apply-pending" && args[0] != "--relaunch")
                        MessageBox.Show(ex.Message, "LabComandos Cliente", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    Environment.ExitCode = 1;
                    return true;
                }
            }
            if (IsInstalledProcess || string.Equals(Path.GetFullPath(Application.ExecutablePath),
                Path.GetFullPath(UpdaterExe), StringComparison.OrdinalIgnoreCase)) return false;
            if (File.Exists(InstalledExe))
            {
                if (MessageBox.Show("O LabComandos já está instalado. Deseja reparar/atualizar " +
                    "o Cliente e o atualizador para a versão deste kit?\n\n" +
                    "A operação precisa de administrador e preserva as chaves e as configurações.",
                    "LabComandos — manutenção", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                    == DialogResult.Yes) RepairUpdater();
                return true;
            }
            if (MessageBox.Show("Instalar o LabComandos Cliente neste computador?\n\n"+
                "Será instalado em Program Files, aparecerá em Programas Instalados e iniciará com o Windows.\n"+
                "A instalação inicial precisa de permissão de administrador.",
                "Instalar LabComandos", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return true;
            string legacy = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "LabComandos", "client-key.txt");
            try
            {
                // Remove o autostart portátil do usuário original, evitando iniciar duas instâncias.
                using (var run = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                    if (run != null && run.GetValue("LabComandosCliente") != null) run.DeleteValue("LabComandosCliente", false);
                var psi = new ProcessStartInfo(Application.ExecutablePath,
                    "--install \"" + legacy.Replace("\"", "") + "\"")
                { UseShellExecute = true, Verb = "runas" };
                using (var elevated = Process.Start(psi))
                {
                    elevated.WaitForExit();
                    if (elevated.ExitCode == 0 && File.Exists(InstalledExe))
                        Process.Start(new ProcessStartInfo(InstalledExe) { UseShellExecute = true });
                    else MessageBox.Show("Instalação não concluída. Verifique o aviso exibido pelo instalador.");
                }
            }
            catch (System.ComponentModel.Win32Exception) { MessageBox.Show("Instalação cancelada ou sem permissão administrativa."); }
            return true;
        }
        static string FindSetupKey(string originalUserKey)
        {
            string sibling = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "client.labkey");
            if (File.Exists(sibling)) return File.ReadAllText(sibling, Encoding.UTF8).Trim();
            if (!string.IsNullOrEmpty(originalUserKey) && File.Exists(originalUserKey))
                return File.ReadAllText(originalUserKey, Encoding.UTF8).Trim();
            if (File.Exists(CommonKey)) return File.ReadAllText(CommonKey, Encoding.UTF8).Trim();
            using (var pick = new OpenFileDialog { Title = "Selecione a chave .labkey (somente na primeira instalação)",
                Filter = "Chave LabComandos (*.labkey)|*.labkey", CheckFileExists = true })
            {
                if (pick.ShowDialog() != DialogResult.OK) throw new OperationCanceledException("Instalação sem chave cancelada.");
                return File.ReadAllText(pick.FileName, Encoding.UTF8).Trim();
            }
        }
        // Pode ser chamado pelo kit inicial ou pela opcao da bandeja, mesmo que
        // a instalacao ja exista. UAC e exigido SOMENTE nesta manutencao local.
        static void RepairFirewall()
        {
            if (!IsElevated)
            {
                using (var elevated = Process.Start(new ProcessStartInfo(Application.ExecutablePath,
                    "--repair-firewall") { UseShellExecute = true, Verb = "runas" }))
                {
                    if (elevated != null) elevated.WaitForExit();
                }
                return;
            }
            FirewallConfiguration.Result result = FirewallConfiguration.Configure(true);
            MessageBox.Show(result.Describe() + "\n\nConfira a conectividade no Master.",
                "LabComandos — diagnostico do Firewall", MessageBoxButtons.OK,
                result.AllowRuleCreated && result.ConflictsDisabled == result.ConflictsFound
                    ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        // Migração local e supervisionada dos auxiliares antigos v1.10.7/v1.10.8.
        // Essas versões NÃO sabem atualizar o próprio LabComandosUpdater.exe.
        static void RepairUpdater()
        {
            if (!IsElevated)
            {
                using (var elevated = Process.Start(new ProcessStartInfo(Application.ExecutablePath,
                    "--repair-updater") { UseShellExecute = true, Verb = "runas" }))
                {
                    if (elevated == null) return;
                    elevated.WaitForExit();
                    if (elevated.ExitCode == 0 && File.Exists(InstalledExe))
                    {
                        // Quem inicia aqui é o processo NÃO elevado da sessão interativa.
                        try { Process.Start(new ProcessStartInfo(InstalledExe) { UseShellExecute = false }); }
                        catch { /* Início automático no próximo logon. */ }
                    }
                }
                return;
            }
            if (!File.Exists(InstalledExe) || !File.Exists(PublicKey) || !File.Exists(CommonKey))
                throw new InvalidOperationException("Instalação incompleta. Use o kit inicial para instalar.");
            string source = Path.GetFullPath(Application.ExecutablePath);
            if (string.Equals(source, Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase) ||
                string.Equals(source, Path.GetFullPath(UpdaterExe), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Execute o kit NOVO fora de Program Files para reparar o atualizador.");
            AssemblyName sourceAssembly = AssemblyName.GetAssemblyName(source);
            if (!string.Equals(sourceAssembly.Name, "LabComandosCliente", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Kit inválido: selecione LabComandosCliente.exe compilado.");
            Version newer = sourceAssembly.Version;
            Version installed = AssemblyName.GetAssemblyName(InstalledExe).Version;
            if (newer.CompareTo(new Version(1,10,9,0)) < 0 || newer.CompareTo(installed) < 0)
                throw new InvalidOperationException("Escolha o kit v1.10.9 ou mais recente; downgrade não permitido.");

            // Os arquivos de atualização antigos podem estar provocando o ciclo.
            try { RunSchtasks("/Change /TN \"LabComandosUpdater\" /DISABLE"); } catch { }
            try { RunSchtasks("/End /TN \"LabComandosUpdater\""); } catch { }
            Directory.CreateDirectory(Root);
            File.WriteAllText(PauseFlag, "reparo-administrativo");
            try
            {
                // Somente processos DO CLIENTE INSTALADO, não cópias pessoais.
                foreach (var process in Process.GetProcessesByName("LabComandosCliente"))
                {
                    try
                    {
                        if (string.Equals(Path.GetFullPath(process.MainModule.FileName),
                            Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase))
                        { process.Kill(); process.WaitForExit(5000); }
                    }
                    catch { }
                    finally { process.Dispose(); }
                }
                if (!SafeUpdater.WaitForInstalledClientToExit(10000))
                    throw new IOException("O Cliente ainda está aberto. Feche-o e tente novamente.");
                // Aguarda tarefas antigas finalizarem, sem substituir um EXE em uso.
                for (int i=0; i<15; i++)
                {
                    if (!Process.GetProcessesByName("LabComandosUpdater").Any()) break;
                    Thread.Sleep(1000);
                }
                if (Process.GetProcessesByName("LabComandosUpdater").Any())
                    throw new IOException("O atualizador antigo não encerrou. Reinicie o Windows e execute o reparo.");
                File.Copy(InstalledExe, InstalledExe + ".bak", true);
                File.Copy(UpdaterExe, UpdaterExe + ".bak", true);
                try
                {
                    File.Copy(source, InstalledExe, true);
                    File.Copy(source, UpdaterExe, true);
                    if (!AssemblyName.GetAssemblyName(UpdaterExe).Version.Equals(newer) ||
                        !AssemblyName.GetAssemblyName(InstalledExe).Version.Equals(newer))
                        throw new IOException("Verificação de versão após reparo falhou.");
                }
                catch
                {
                    // Reparação não pode abandonar instalação parcialmente substituída.
                    try { File.Copy(InstalledExe + ".bak", InstalledExe, true); } catch { }
                    try { File.Copy(UpdaterExe + ".bak", UpdaterExe, true); } catch { }
                    throw;
                }
                // Descartar transação pendente antiga: não tentar novamente no reboot.
                foreach (var file in new[] { PendingPath, StagedExe, StagedExe+".part",
                    Path.Combine(Incoming, "pause-for-update.flag") })
                    try { if (File.Exists(file)) File.Delete(file); } catch { }
                // Migração única da chave antiga (texto puro) para chaves derivadas independentes.
                // A chave administrativa nunca permanece na pasta legível por usuários comuns.
                if (!File.Exists(SecurityVersionPath))
                {
                    string legacySecret = File.ReadAllText(CommonKey, Encoding.UTF8).Trim();
                    if (legacySecret.Length < 20) throw new InvalidDataException("Chave antiga inválida; não foi possível provisionar o Serviço Administrativo.");
                    File.WriteAllText(CommonKey, Protocol.DeriveClientKey(legacySecret), new UTF8Encoding(false));
                    InstallAdminService(legacySecret);
                    File.WriteAllText(SecurityVersionPath, "2", new UTF8Encoding(false));
                    try { FirewallConfiguration.Configure(false); } catch { }
                }
                else
                {
                    if (File.Exists(AdminKey)) { RegisterAdminService(); try { FirewallConfiguration.Configure(false); } catch { } }
                }
                using (var un = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\LabComandosCliente", true))
                    if (un != null) un.SetValue("DisplayVersion", newer.ToString());
                File.WriteAllText(ResultPath, "REPARADO | " + newer + " | " + DateTime.Now.ToString("s") +
                    " | Cliente e atualizador agora usam a rotina segura.");
                RunSchtasks("/Create /F /TN \"LabComandosUpdater\" /SC MINUTE /MO 1 /RU SYSTEM " +
                    "/RL HIGHEST /TR \"\\\"" + UpdaterExe + "\\\" --apply-pending\"");
                MessageBox.Show("Cliente e atualizador reparados.\nVersão: " + newer +
                    "\nChaves e configurações preservadas.\n" +
                    "O Cliente será iniciado pela sessão do usuário.",
                    "LabComandos — manutenção concluída", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            finally { try { File.Delete(PauseFlag); } catch { } }
        }

        static void Install(string originalUserKey)
        {
            if (!IsElevated) throw new UnauthorizedAccessException("Execute a instalação com permissão administrativa.");
            string sourceDir = Path.GetDirectoryName(Application.ExecutablePath);
            string suppliedPublic = Path.Combine(sourceDir, "update-public.xml");
            if (!File.Exists(suppliedPublic) && !File.Exists(PublicKey))
                throw new IOException("Não foi encontrado update-public.xml. Exporte o kit inicial pelo Master e mantenha os arquivos juntos.");
            string pem = File.ReadAllText(File.Exists(PublicKey) ? PublicKey : suppliedPublic, Encoding.UTF8);
            using (var rsa = new RSACryptoServiceProvider()) { rsa.FromXmlString(pem); }
            string secret = FindSetupKey(originalUserKey);
            if (secret.Length < 20 || secret.Length > 4096 || secret.Contains("\n") || secret.Contains("\r"))
                throw new InvalidDataException("Chave LabComandos inválida.");
            Directory.CreateDirectory(BaseFolder);
            Directory.CreateDirectory(Root);
            // Chave compartilhada no ProgramData: usuários podem ler, mas não alterar.
            // A pasta Updates tem permissões de escrita separadas para receber binários assinados.
            var rootAcl = new DirectorySecurity();
            rootAcl.SetAccessRuleProtection(true, false);
            foreach (var rule in new [] {
                new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                    FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                    PropagationFlags.None, AccessControlType.Allow),
                new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
                    FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                    PropagationFlags.None, AccessControlType.Allow),
                new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null),
                    FileSystemRights.ReadAndExecute, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                    PropagationFlags.None, AccessControlType.Allow) }) rootAcl.AddAccessRule(rule);
            Directory.SetAccessControl(Root, rootAcl);
            GetOrCreateClientIdentity();
            Directory.CreateDirectory(Incoming);
            var acl = Directory.GetAccessControl(Incoming);
            acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null),
                FileSystemRights.Modify, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None, AccessControlType.Allow));
            Directory.SetAccessControl(Incoming, acl);
            string source = Path.GetFullPath(Application.ExecutablePath);
            if (string.Equals(source, Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase))
                throw new IOException("O Cliente já está instalado; atualize-o pelo Master.");
            File.Copy(source, InstalledExe, true);
            File.Copy(source, UpdaterExe, true); // Atualizador separado do executável em uso.
            if (!File.Exists(PublicKey)) File.Copy(suppliedPublic, PublicKey);
            File.WriteAllText(CommonKey, Protocol.DeriveClientKey(secret), new UTF8Encoding(false));
            InstallAdminService(secret);
            File.WriteAllText(SecurityVersionPath, "2", new UTF8Encoding(false));
            using (var run = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run"))
                run.SetValue("LabComandosCliente", "\"" + InstalledExe + "\"", RegistryValueKind.String);
            using (var un = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\LabComandosCliente"))
            {
                un.SetValue("DisplayName", "LabComandos Cliente");
                un.SetValue("Publisher", "Administrador do LabComandos");
                un.SetValue("DisplayVersion", VersionString);
                un.SetValue("InstallLocation", BaseFolder);
                un.SetValue("DisplayIcon", InstalledExe);
                un.SetValue("UninstallString", "\"" + UpdaterExe + "\" --uninstall");
                un.SetValue("NoModify", 1, RegistryValueKind.DWord);
            }
            RunSchtasks("/Create /F /TN \"LabComandosUpdater\" /SC MINUTE /MO 1 /RU SYSTEM /RL HIGHEST /TR \"\\\""+
                UpdaterExe + "\\\" --apply-pending\"");
            string firewallMessage;
            bool firewallNeedsAttention = false;
            try
            {
                FirewallConfiguration.Result firewall = FirewallConfiguration.Configure(true);
                firewallNeedsAttention = !firewall.AllowRuleCreated ||
                    firewall.ConflictsDisabled < firewall.ConflictsFound ||
                    !string.IsNullOrWhiteSpace(firewall.Warnings);
                firewallMessage = "\n\nFIREWALL:\n" + firewall.Describe();
            }
            catch (Exception ex)
            {
                firewallNeedsAttention = true;
                firewallMessage = "\n\nATENCAO: nao foi possivel configurar o Firewall: " + ex.Message +
                    "\nExecute o reparo de Firewall como administrador antes de usar o Master.";
            }
            MessageBox.Show("Instalação concluída em:\n" + BaseFolder +
                "\n\nAtualizações posteriores poderão ser enviadas pelo Master." + firewallMessage,
                "LabComandos Cliente", MessageBoxButtons.OK,
                firewallNeedsAttention ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }
        static void InstallAdminService(string masterSecret)
        {
            Directory.CreateDirectory(AdminRoot);
            var acl = new DirectorySecurity(); acl.SetAccessRuleProtection(true, false);
            var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
            var admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
            acl.AddAccessRule(new FileSystemAccessRule(system, FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            acl.AddAccessRule(new FileSystemAccessRule(admins, FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            Directory.SetAccessControl(AdminRoot, acl);
            File.WriteAllText(AdminKey, Protocol.DeriveAdminKey(masterSecret), new UTF8Encoding(false));
            var f = new FileInfo(AdminKey); var fa = f.GetAccessControl(); fa.SetAccessRuleProtection(true, false);
            fa.AddAccessRule(new FileSystemAccessRule(system, FileSystemRights.FullControl, AccessControlType.Allow));
            fa.AddAccessRule(new FileSystemAccessRule(admins, FileSystemRights.FullControl, AccessControlType.Allow)); f.SetAccessControl(fa);
            RegisterAdminService();
        }
        static void RegisterAdminService()
        {
            // O próprio executável do Cliente hospeda o serviço; não há binário auxiliar sem assinatura.
            try { RunSc("stop LabComandosAdmin"); } catch { }
            try { RunSc("delete LabComandosAdmin"); Thread.Sleep(700); } catch { }
            string bin = "\"" + InstalledExe + "\" --admin-service";
            RunSc("create LabComandosAdmin binPath= \"" + bin.Replace("\"", "\\\"") + "\" start= auto obj= LocalSystem");
            RunSc("description LabComandosAdmin \"LabComandos - operacoes administrativas autenticadas\"");
            RunSc("start LabComandosAdmin");
        }
        static void RunSc(string args)
        {
            using (var p = Process.Start(new ProcessStartInfo("sc.exe", args) { UseShellExecute=false, CreateNoWindow=true, RedirectStandardOutput=true, RedirectStandardError=true }))
            { string output=p.StandardOutput.ReadToEnd()+p.StandardError.ReadToEnd(); p.WaitForExit(); if(p.ExitCode!=0 && !output.ToLowerInvariant().Contains("1060") && !output.ToLowerInvariant().Contains("1073")) throw new InvalidOperationException("Falha ao configurar Serviço Administrativo: "+output); }
        }

        static void RunSchtasks(string args)
        {
            using (var p = Process.Start(new ProcessStartInfo("schtasks.exe", args) {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true,
                RedirectStandardError = true }))
            {
                string output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                if (!p.WaitForExit(15000) || p.ExitCode != 0) throw new IOException("Falha ao configurar atualizador: " + output);
            }
        }
        static Version GetVersionFromBinary(string path)
        {
            AssemblyName assembly = AssemblyName.GetAssemblyName(path);
            if (!string.Equals(assembly.Name, "LabComandosCliente", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("O executável não pertence ao LabComandos Cliente.");
            return assembly.Version;
        }
        internal static bool ValidateBinary(string path, ClientUpdateManifest manifest, string publicXml,
            bool requireNewer, out string reason)
        {
            reason = "";
            try
            {
                if (!Protocol.VerifyUpdateSignature(manifest, publicXml)) throw new InvalidDataException("Assinatura digital inválida.");
                if (new FileInfo(path).Length != manifest.Length || Protocol.HashFile(path) != manifest.Sha256)
                    throw new InvalidDataException("Integridade do arquivo incorreta.");
                Version candidate = GetVersionFromBinary(path);
                if (candidate.ToString() != manifest.Version) throw new InvalidDataException("Versão declarada não corresponde ao binário.");
                if (requireNewer && candidate.CompareTo(GetVersionFromBinary(InstalledExe)) <= 0)
                    throw new InvalidDataException("Somente versões mais recentes são aceitas.");
                return true;
            }
            catch (Exception ex) { reason = ex.Message; return false; }
        }
        static void ApplyPending() { SafeUpdater.ApplyPending(); }
        static void WaitAndRelaunch(string target) { SafeUpdater.WaitAndRelaunch(); }
        static void Uninstall()
        {
            if (!IsElevated)
            {
                Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--uninstall")
                    { UseShellExecute = true, Verb = "runas" });
                return;
            }
            if (MessageBox.Show("Remover o LabComandos Cliente deste computador?", "Desinstalar",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try { RunSc("stop LabComandosAdmin"); } catch { }
            Thread.Sleep(1200);
            try { RunSc("delete LabComandosAdmin"); } catch { }
            try { Directory.Delete(AdminRoot, true); } catch { }
            try { RunSchtasks("/Delete /TN \"LabComandosUpdater\" /F"); } catch { }
            FirewallConfiguration.RemoveManagedRule();
            using (var run = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true))
                if (run != null) run.DeleteValue("LabComandosCliente", false);
            Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\LabComandosCliente", false);
            foreach (var p in Process.GetProcessesByName("LabComandosCliente"))
                try {p.Kill();p.WaitForExit(3000);}catch {} finally {p.Dispose();}
            foreach (var file in new [] { InstalledExe, PublicKey, InstalledExe + ".bak" })
                try {File.Delete(file);}catch {}
            // O executável do atualizador em execução será removido no próximo boot.
            MoveFileEx(UpdaterExe, null, 0x4);
            MessageBox.Show("LabComandos desinstalado. O executável auxiliar será removido na reinicialização.");
        }
        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        static extern bool MoveFileEx(string existing, string replacement, int flags);
    }

    partial class ClientContext
    {
        System.Windows.Forms.Timer updateMonitor;
        void StartUpdateMonitor()
        {
            if (!ClientDeployment.IsInstalledProcess) return;
            updateMonitor = new System.Windows.Forms.Timer { Interval = 2000 };
            updateMonitor.Tick += (s,e) =>
            {
                if (!File.Exists(ClientDeployment.PauseFlag)) return;
                updateMonitor.Stop();
                try
                {
                    Process.Start(new ProcessStartInfo(ClientDeployment.UpdaterExe,
                        "--relaunch") { UseShellExecute = false });
                    stop.Cancel();
                    try {server.Stop();}catch {}
                    tray.Visible = false;
                    tray.Dispose();
                    ExitThread();
                }
                catch {updateMonitor.Start();}
            };
            updateMonitor.Start();
        }
        void ReceiveClientUpdate(System.Net.Sockets.NetworkStream stream, Packet packet)
        {
            ClientUpdateManifest manifest;
            try
            {
                if (!ClientDeployment.IsInstalledProcess || !File.Exists(ClientDeployment.PublicKey))
                    throw new InvalidOperationException("Cliente portátil/antigo: reinstale uma vez com o kit gerado pelo Master.");
                if (File.Exists(ClientDeployment.PendingPath) || File.Exists(ClientDeployment.PauseFlag))
                    throw new InvalidOperationException("Há uma atualização pendente/em execução. Aguarde ou consulte last-update.txt.");
                manifest = Protocol.Json.Deserialize<ClientUpdateManifest>(packet.Argument);
                if (!Protocol.VerifyUpdateSignature(manifest, File.ReadAllText(ClientDeployment.PublicKey)))
                    throw new InvalidDataException("Assinatura do Master não corresponde à chave cadastrada neste PC.");
                Version offered;
                if (!Version.TryParse(manifest.Version, out offered) ||
                    offered.CompareTo(new Version(ClientDeployment.VersionString)) <= 0)
                    throw new InvalidDataException("A versão recebida precisa ser mais recente.");
                Directory.CreateDirectory(ClientDeployment.Incoming);
                Protocol.WriteResponse(stream, Good("Assinatura aceita; pronto para receber o arquivo."));
            }
            catch (Exception ex) {Protocol.WriteResponse(stream, Fail(ex.Message));return;}
            string temp = ClientDeployment.StagedExe + ".part";
            try
            {
                using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] buffer = new byte[65536];
                    long remaining = manifest.Length;
                    while (remaining > 0)
                    {
                        int count = stream.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining));
                        if (count <= 0) throw new EndOfStreamException("Transferência interrompida.");
                        file.Write(buffer, 0, count);
                        remaining -= count;
                    }
                }
                string reason;
                if (!ClientDeployment.ValidateBinary(temp, manifest,
                    File.ReadAllText(ClientDeployment.PublicKey), true, out reason))
                    throw new InvalidDataException(reason);
                // Pending é publicado por último, somente após validação completa do arquivo.
                File.Copy(temp, ClientDeployment.StagedExe, true);
                File.WriteAllText(ClientDeployment.PendingPath, Protocol.Json.Serialize(manifest), new UTF8Encoding(false));
                Protocol.WriteResponse(stream, Good("Atualização v" + manifest.Version +
                    " recebida e autenticada. Instalação automática agendada (até 1 minuto)."));
            }
            catch (Exception ex)
            {
                try {Protocol.WriteResponse(stream, Fail("Falha ao receber atualização: " + ex.Message));} catch { }
            }
            finally {try {File.Delete(temp);}catch {}}
        }
    }
}
