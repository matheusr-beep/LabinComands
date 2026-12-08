using System;
using System.Drawing;
using System.Windows.Forms;
using LabComandos;

namespace LabMaster
{
    public partial class MainForm
    {
        // Um erro CLOCK_SKEW só é emitido pelo Cliente depois de conferir a
        // assinatura HMAC. Clientes antigos continuam respondendo com a
        // mensagem genérica, que NÃO permite concluir que seja o relógio.
        void SetPcAuthenticationStatus(PcInfo pc, Response result)
        {
            pc.ClockIssue = result != null &&
                string.Equals(result.ErrorCode, "CLOCK_SKEW", StringComparison.Ordinal);
            pc.AuthenticationIssue = result != null && !pc.ClockIssue && !result.Ok &&
                (result.Message ?? "").IndexOf("Autenticação inválida", StringComparison.OrdinalIgnoreCase) >= 0;
            pc.ClockDifferenceSeconds = pc.ClockIssue ? result.ClockDifferenceSeconds : 0;
        }

        string ClockStatusText(PcInfo pc)
        {
            if (pc.ClockIssue) return "Relógio";
            if (pc.AuthenticationIssue) return "Autenticação";
            if (pc.Online && pc.MissedChecks > 0) return "Instável";
            return pc.Online ? "Online" : "Offline";
        }
        Color ClockStatusColor(PcInfo pc)
        {
            if (pc.ClockIssue || pc.AuthenticationIssue || (pc.Online && pc.MissedChecks > 0)) return Palette.Warning;
            return pc.Online ? Palette.Green : Palette.Muted;
        }
        string ClockStatusHint(PcInfo pc)
        {
            if (pc.ClockIssue)
                return "Diferença de horário detectada (aprox. " +
                    pc.ClockDifferenceSeconds + " s). Confira também o relógio do Master. " +
                    "Corrija em Ferramentas > Sincronização de horário.";
            if (pc.AuthenticationIssue)
                return "Autenticação recusada. Confira a chave e o horário: Clientes antigos " +
                    "não distinguem os dois erros.";
            if (pc.Online && pc.MissedChecks > 0)
                return "Falha temporária de comunicação (" + pc.MissedChecks + "). Cliente ainda é considerado online até a próxima verificação." +
                    (pc.LastSeenAt == DateTime.MinValue ? "" : " Última resposta: " + pc.LastSeenAt.ToString("HH:mm:ss") + ".");
            if (pc.Online)
                return "Cliente acessível. Última resposta: " +
                    (pc.LastSeenAt == DateTime.MinValue ? "horário não registrado" : pc.LastSeenAt.ToString("dd/MM HH:mm:ss"));
            return pc.LastSeenAt == DateTime.MinValue ? "Cliente não está respondendo" :
                "Cliente não está respondendo. Última resposta: " + pc.LastSeenAt.ToString("dd/MM HH:mm:ss");
        }
        string DescribeAuthenticationError(Response response)
        {
            if (response == null) return "Cliente sem resposta.";
            if (string.Equals(response.ErrorCode, "CLOCK_SKEW", StringComparison.Ordinal))
                return (response.Message ?? "Diferença de horário") +
                    " Abra Ferramentas > Sincronização de horário no Master. " +
                    "Corrija o relógio com permissão administrativa no Windows do computador afetado.";
            if (!response.Ok && (response.Message ?? "").IndexOf("Autenticação inválida", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Autenticação inválida. Verifique chave compartilhada e horário dos PCs. " +
                    "Clientes antigos não informam qual das duas verificações falhou.";
            return response.Message ?? "Sem mensagem do Cliente.";
        }

        void OpenTimeSyncHelp(PcInfo pc = null)
        {
            const string commands = "w32tm /query /status\r\nnet start w32time\r\nw32tm /resync /force";
            using (var dialog = new Form())
            {
                dialog.Text = "Diagnóstico de horário — LabComandos";
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.Size = new Size(705, 455);
                dialog.MinimumSize = new Size(660, 420);
                dialog.BackColor = Palette.Surface;
                dialog.ForeColor = Palette.Text;
                dialog.Font = new Font("Segoe UI", 9f);
                dialog.AutoScaleMode = AutoScaleMode.Dpi;
                ModernTitleBar.Attach(dialog);

                var panel = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
                    Padding = new Padding(22, 18, 22, 14), BackColor = Palette.Surface
                };
                panel.RowStyles.Add(new RowStyle(SizeType.Absolute,45));
                panel.RowStyles.Add(new RowStyle(SizeType.Percent,100));
                panel.RowStyles.Add(new RowStyle(SizeType.Absolute,102));
                panel.RowStyles.Add(new RowStyle(SizeType.Absolute,49));
                dialog.Controls.Add(panel);

                string title = pc == null ? "SINCRONIZAÇÃO DE RELÓGIOS" :
                    "RELÓGIO: " + pc.DisplayName + " (" + pc.IP + ")";
                panel.Controls.Add(new Label
                {
                    Text = title, Dock = DockStyle.Fill,
                    ForeColor = Palette.Accent, Font = new Font("Segoe UI Semibold",12f),
                    TextAlign = ContentAlignment.MiddleLeft
                },0,0);

                string info = "O LabComandos permite diferença máxima de 60 segundos entre Master e Cliente.\r\n\r\n" +
                    "1. Confira data, hora e fuso horário do Master e do Cliente.\r\n" +
                    "2. No PC afetado, abra o CMD como Administrador.\r\n" +
                    "3. Execute os comandos abaixo. Se o serviço já estiver iniciado, " +
                    "a mensagem do 'net start' é normal.\r\n" +
                    "4. Se 'w32tm /resync' falhar, confira acesso ao servidor de horários " +
                    "(NTP) configurado no Windows e as políticas da escola.\r\n" +
                    "5. Atualize o status no Master após corrigir.\r\n\r\n" +
                    "A correção não usa o relógio do Master como fonte de verdade. " +
                    "Não ajusta o horário remotamente sem autorização.";
                panel.Controls.Add(new TextBox
                {
                    Text = info, ReadOnly = true, Multiline = true,
                    ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, TabStop = false,
                    BorderStyle = BorderStyle.None, BackColor = Palette.Surface,
                    ForeColor = Palette.Text, Font = new Font("Segoe UI",9.6f)
                },0,1);
                panel.Controls.Add(new TextBox
                {
                    Text = commands, ReadOnly = true, Multiline = true,
                    Dock = DockStyle.Fill, TabStop = false, ScrollBars = ScrollBars.None,
                    BackColor = Palette.Raised, ForeColor = Palette.Text,
                    Font = new Font("Consolas",10f), Margin = new Padding(0,8,0,8)
                },0,2);
                var buttons = new FlowLayoutPanel
                {
                    Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft,
                    WrapContents = false, Margin = Padding.Empty
                };
                var close = Button("Fechar", (s,e) => dialog.Close());
                close.Width = 105;
                var copy = Button("Copiar comandos", (s,e) =>
                {
                    try { Clipboard.SetText(commands); }
                    catch (Exception ex) { ShowErrorDialog("Não foi possível copiar: " + ex.Message); }
                },true);
                copy.Width = 170;
                buttons.Controls.Add(close);
                buttons.Controls.Add(copy);
                panel.Controls.Add(buttons,0,3);
                dialog.AcceptButton = close;
                dialog.CancelButton = close;
                dialog.ShowDialog(this);
            }
        }
    }
}
