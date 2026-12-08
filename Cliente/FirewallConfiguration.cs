using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace LabCliente
{
    /// <summary>
    /// Configuracao do Firewall do Windows atraves da API COM HNetCfg.FwPolicy2.
    /// Compativel com Windows 7/10; nao depende dos cmdlets Get-NetFirewallRule.
    /// NUNCA desativa o Firewall ou modifica regras de outros programas.
    /// </summary>
    internal static class FirewallConfiguration
    {
        private const string ManagedRuleName = "LabComandos - Cliente TCP 45980 (Gerenciado)";
        private const string DiscoveryRuleName = "LabComandos - Descoberta UDP 45982 (Gerenciado)";
        private const string RemoteNetworks = "192.168.2.0/255.255.255.0,192.168.3.0/255.255.255.0";
        private const int Inbound = 1;
        private const int Allow = 1;
        private const int Block = 0;
        private const int Tcp = 6;
        private const int Udp = 17;
        private const int DomainPrivatePublic = 7;

        internal sealed class Result
        {
            internal int ConflictsFound;
            internal int ConflictsDisabled;
            internal bool AllowRuleCreated;
            internal bool UserDeclined;
            internal string Warnings = "";
            internal string Describe()
            {
                var details = new StringBuilder();
                details.AppendLine(AllowRuleCreated ? "Regra de acesso restrito: configurada." : "Regra de acesso: nao configurada.");
                details.AppendLine("Portas TCP: 45980 (Cliente) e 45981 (Serviço Administrativo); UDP 45982 (descoberta automática) (entrada)");
                details.AppendLine("Redes autorizadas: 192.168.2.0/24 e 192.168.3.0/24");
                details.AppendLine("Bloqueios específicos detectados: " + ConflictsFound);
                details.AppendLine("Bloqueios específicos desabilitados com autorizacao: " + ConflictsDisabled);
                if (UserDeclined) details.AppendLine("Bloqueios mantidos a pedido do administrador.");
                if (!string.IsNullOrWhiteSpace(Warnings)) details.AppendLine("Avisos: " + Warnings);
                return details.ToString().Trim();
            }
        }

        private static dynamic OpenPolicy()
        {
            Type type = Type.GetTypeFromProgID("HNetCfg.FwPolicy2");
            if (type == null) throw new InvalidOperationException("Firewall do Windows indisponivel (HNetCfg.FwPolicy2).");
            return Activator.CreateInstance(type);
        }

        private static bool IsExactInstalledExecutable(string applicationName)
        {
            if (string.IsNullOrWhiteSpace(applicationName)) return false;
            try
            {
                string expanded = Environment.ExpandEnvironmentVariables(applicationName.Trim().Trim('"'));
                return string.Equals(Path.GetFullPath(expanded), Path.GetFullPath(ClientDeployment.InstalledExe),
                    StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private static List<object> FindSpecificInboundBlocks(dynamic policy)
        {
            var matches = new List<object>();
            foreach (object obj in policy.Rules)
            {
                try
                {
                    dynamic rule = obj;
                    if (Convert.ToInt32(rule.Direction) == Inbound &&
                        Convert.ToInt32(rule.Action) == Block &&
                        Convert.ToBoolean(rule.Enabled) &&
                        IsExactInstalledExecutable(Convert.ToString(rule.ApplicationName)))
                        matches.Add(obj);
                }
                catch { /* Outra regra malformada: nao tocar. */ }
            }
            return matches;
        }

        /// <summary>
        /// Cria/atualiza apenas a regra gerenciada e oferece a desativacao de
        /// bloqueios explicitos somente para o executavel instalado, com confirmacao.
        /// </summary>
        internal static Result Configure(bool interactive)
        {
            if (!ClientDeployment.IsElevated)
                throw new UnauthorizedAccessException("A configuracao do Firewall precisa de administrador.");
            if (!File.Exists(ClientDeployment.InstalledExe))
                throw new FileNotFoundException("O Cliente ainda nao esta instalado em Program Files.");

            var result = new Result();
            dynamic policy = OpenPolicy();
            // Uma regra nova nao se sobrepoe a um bloqueio explicito; inspecionar antes.
            var blocks = FindSpecificInboundBlocks(policy);
            result.ConflictsFound = blocks.Count;

            // Alterar SOMENTE a regra que o LabComandos gerencia, sem remover regras existentes.
            // Cria primeiro e, se funcionar, substitui a antiga regra gerenciada.
            Type ruleType = Type.GetTypeFromProgID("HNetCfg.FWRule");
            if (ruleType == null) throw new InvalidOperationException("API de regras do Firewall indisponivel.");
            dynamic allowRule = Activator.CreateInstance(ruleType);
            allowRule.Name = ManagedRuleName;
            allowRule.Description = "Acesso TCP ao Cliente somente nas redes administrativas 192.168.2 e 192.168.3.";
            allowRule.ApplicationName = ClientDeployment.InstalledExe;
            allowRule.Protocol = Tcp;
            allowRule.LocalPorts = "45980";
            allowRule.RemoteAddresses = RemoteNetworks;
            allowRule.Direction = Inbound;
            allowRule.Action = Allow;
            allowRule.Profiles = DomainPrivatePublic;
            allowRule.Enabled = true;
            try
            {
                // Se existir regra gerenciada anterior, removemos APENAS ela, por nome.
                // A API COM usa o nome como identificador unico.
                try { policy.Rules.Remove(ManagedRuleName); } catch { }
                try { policy.Rules.Remove("LabComandos - Serviço Administrativo TCP 45981"); } catch { }
                policy.Rules.Add(allowRule);
                dynamic adminRule = Activator.CreateInstance(ruleType); adminRule.Name="LabComandos - Serviço Administrativo TCP 45981"; adminRule.Description="Canal autenticado do Serviço Administrativo LabComandos."; adminRule.ApplicationName=ClientDeployment.InstalledExe; adminRule.Protocol=Tcp; adminRule.LocalPorts="45981"; adminRule.RemoteAddresses=RemoteNetworks; adminRule.Direction=Inbound; adminRule.Action=Allow; adminRule.Profiles=DomainPrivatePublic; adminRule.Enabled=true; policy.Rules.Add(adminRule);
                try { policy.Rules.Remove(DiscoveryRuleName); } catch { }
                dynamic discoveryRule = Activator.CreateInstance(ruleType); discoveryRule.Name=DiscoveryRuleName; discoveryRule.Description="Recebe anúncios UDP autenticados do Master LabComandos na rede local."; discoveryRule.ApplicationName=ClientDeployment.InstalledExe; discoveryRule.Protocol=Udp; discoveryRule.LocalPorts="45982"; discoveryRule.RemoteAddresses="LocalSubnet"; discoveryRule.Direction=Inbound; discoveryRule.Action=Allow; discoveryRule.Profiles=DomainPrivatePublic; discoveryRule.Enabled=true; policy.Rules.Add(discoveryRule);
                result.AllowRuleCreated = true;
            }
            catch (Exception ex)
            {
                result.Warnings += "Falha ao configurar a regra: " + ex.Message + " ";
            }

            if (blocks.Count > 0)
            {
                if (interactive)
                {
                    DialogResult approval = MessageBox.Show(
                        "Foram encontradas " + blocks.Count + " regra(s) de BLOQUEIO de entrada associada(s) exatamente a:\n\n" +
                        ClientDeployment.InstalledExe + "\n\n" +
                        "Esses bloqueios tem prioridade sobre a regra de permissao e podem deixar o Cliente offline.\n\n" +
                        "Desabilitar SOMENTE essas regras deste executavel?\n" +
                        "Nao serao alteradas regras de outros programas, nem o Firewall sera desligado.",
                        "LabComandos — conflito no Firewall", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                        MessageBoxDefaultButton.Button2);
                    if (approval == DialogResult.Yes)
                    {
                        foreach (object obj in blocks)
                        {
                            try { dynamic rule = obj; rule.Enabled = false; result.ConflictsDisabled++; }
                            catch (Exception ex) { result.Warnings += "Nao foi possivel desabilitar um bloqueio: " + ex.Message + " "; }
                        }
                    }
                    else result.UserDeclined = true;
                }
                else
                {
                    // Atualizacao silenciosa: NUNCA desabilitar uma regra existente sem consentimento.
                    result.Warnings += "Ha bloqueios de entrada para este executavel. Execute Reparar Firewall como administrador. ";
                }
            }
            try
            {
                File.WriteAllText(Path.Combine(ClientDeployment.Root, "firewall-status.txt"),
                    DateTime.Now.ToString("s") + Environment.NewLine + result.Describe(), new UTF8Encoding(false));
            }
            catch { /* Diagnostico nao deve bloquear instalacao. */ }
            return result;
        }

        internal static void RemoveManagedRule()
        {
            if (!ClientDeployment.IsElevated) return;
            try { dynamic policy = OpenPolicy(); try { policy.Rules.Remove(ManagedRuleName); } catch { } try { policy.Rules.Remove("LabComandos - Serviço Administrativo TCP 45981"); } catch { } try { policy.Rules.Remove(DiscoveryRuleName); } catch { } }
            catch { /* Outras regras permanecem intactas. */ }
        }
    }
}
