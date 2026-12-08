using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace LabMaster
{
    // Atalhos CMD pertencem somente ao Master. Nenhum comando é enviado
    // à rede ao carregar, salvar, editar ou excluir um atalho.
    internal sealed class SavedCmd
    {
        internal string Name;
        internal string Command;

        internal SavedCmd(string name, string command)
        {
            Name = name;
            Command = command;
        }

        public override string ToString() { return Name; }
    }

    public partial class MainForm
    {
        string SavedCmdPath
        {
            get { return Path.Combine(configDir, "cmd-presets.txt"); }
        }

        // Cada linha contém nome e comando codificados em Base64 UTF-8,
        // separados por TAB. Isso permite usar |, &, > e aspas no comando.
        // Não há criptografia: não armazene senhas nem tokens nos atalhos.
        List<SavedCmd> ReadSavedCommands()
        {
            var items = new List<SavedCmd>();
            try
            {
                if (!File.Exists(SavedCmdPath)) return items;
                int lineNumber = 0;
                foreach (string line in File.ReadAllLines(SavedCmdPath, Encoding.UTF8))
                {
                    lineNumber++;
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string[] parts = line.Split('\t');
                    if (parts.Length != 2)
                        throw new InvalidDataException("Registro inválido na linha " + lineNumber + ".");
                    string name = Encoding.UTF8.GetString(Convert.FromBase64String(parts[0]));
                    string command = Encoding.UTF8.GetString(Convert.FromBase64String(parts[1]));
                    if (!IsValidSavedCommand(name, command) ||
                        items.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)))
                        throw new InvalidDataException("Comando salvo inválido ou repetido na linha " + lineNumber + ".");
                    items.Add(new SavedCmd(name, command));
                }
                return items;
            }
            catch (Exception ex)
            {
                UiMessage.Show("Não foi possível ler os comandos salvos: " + ex.Message +
                    "\nO arquivo não foi alterado.\n\n" + SavedCmdPath,
                    "Comandos salvos", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null; // Nunca sobrescrever uma coleção que não pôde ser lida.
            }
        }

        static bool IsValidSavedCommand(string name, string command)
        {
            return !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 60 &&
                   name.IndexOfAny(new[] { '\r', '\n' }) < 0 &&
                   !string.IsNullOrWhiteSpace(command) && command.Trim().Length <= 2000 &&
                   command.IndexOfAny(new[] { '\r', '\n' }) < 0;
        }

        bool PersistSavedCommands(List<SavedCmd> items)
        {
            string tempPath = SavedCmdPath + ".tmp";
            try
            {
                Directory.CreateDirectory(configDir);
                string[] lines = items.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                    .Select(x => Convert.ToBase64String(Encoding.UTF8.GetBytes(x.Name)) + "\t" +
                                 Convert.ToBase64String(Encoding.UTF8.GetBytes(x.Command))).ToArray();
                File.WriteAllLines(tempPath, lines, new UTF8Encoding(false));
                if (File.Exists(SavedCmdPath))
                    File.Replace(tempPath, SavedCmdPath, SavedCmdPath + ".bak");
                else
                    File.Move(tempPath, SavedCmdPath);
                return true;
            }
            catch (Exception ex)
            {
                UiMessage.Show("Não foi possível salvar os comandos: " + ex.Message,
                    "Comandos salvos", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally
            {
                try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
            }
        }

        SavedCmd EditSavedCommand(Form owner, List<SavedCmd> items,
            SavedCmd oldItem, string proposedCommand)
        {
            using (var dialog = new Form {
                Text = oldItem == null ? "Novo comando CMD — LabComandos" : "Editar comando CMD — LabComandos",
                ClientSize = new Size(604, 258),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                ShowInTaskbar = false,
                MinimizeBox = false,
                MaximizeBox = false,
                BackColor = Palette.Background,
                ForeColor = Palette.Text,
                Font = new Font("Segoe UI", 9f),
                AutoScaleMode = AutoScaleMode.Dpi
            })
            {
                ModernTitleBar.Attach(dialog);

                var nameLabel = new Label { Text = "Nome do atalho", Location = new Point(20, 18),
                    Size = new Size(550, 24), ForeColor = Palette.Muted };
                var name = new TextBox { Location = new Point(20, 44), Size = new Size(566, 30),
                    BackColor = Palette.Raised, ForeColor = Palette.Text,
                    Font = new Font("Segoe UI", 10f), BorderStyle = BorderStyle.FixedSingle,
                    Text = oldItem == null ? "" : oldItem.Name, MaxLength = 60 };
                var commandLabel = new Label { Text = "Comando CMD", Location = new Point(20, 87),
                    Size = new Size(550, 24), ForeColor = Palette.Muted };
                var command = new TextBox { Location = new Point(20, 113), Size = new Size(566, 30),
                    BackColor = Palette.Raised, ForeColor = Palette.Text,
                    Font = new Font("Consolas", 10f), BorderStyle = BorderStyle.FixedSingle,
                    Text = oldItem == null ? (proposedCommand ?? "") : oldItem.Command,
                    MaxLength = 2000 };
                var note = new Label { Text = "Salvo somente neste Master. Não inclua senhas ou tokens nos comandos.",
                    Location = new Point(20, 158), Size = new Size(566, 36),
                    ForeColor = Palette.Muted, AutoEllipsis = true };
                var save = Button("Salvar", null, true);
                save.SetBounds(470, 207, 114, 36);
                var cancel = Button("Cancelar", (s, e) => dialog.Close());
                cancel.SetBounds(342, 207, 116, 36);
                dialog.Controls.AddRange(new Control[] { nameLabel, name, commandLabel, command, note, save, cancel });
                SavedCmd result = null;
                save.Click += (s, e) =>
                {
                    string newName = name.Text.Trim();
                    string newCommand = command.Text.Trim();
                    if (!IsValidSavedCommand(newName, newCommand))
                    {
                        UiMessage.Show(dialog, "Informe um nome de até 60 caracteres e um comando de até 2.000 caracteres, ambos em uma linha.",
                            "Dados inválidos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (items.Any(x => !Object.ReferenceEquals(x, oldItem) &&
                        string.Equals(x.Name, newName, StringComparison.OrdinalIgnoreCase)))
                    {
                        UiMessage.Show(dialog, "Já existe um comando salvo com esse nome.",
                            "Nome repetido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        name.Focus();
                        return;
                    }
                    result = new SavedCmd(newName, newCommand);
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                };
                dialog.AcceptButton = save;
                dialog.CancelButton = cancel;
                if (dialog.ShowDialog(owner) == DialogResult.OK) return result;
                return null;
            }
        }

        void SaveCurrentCommand(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Trim().Length > 2000 ||
                text.IndexOfAny(new[] { '\r', '\n' }) >= 0)
            {
                UiMessage.Show("Digite um comando CMD de até 2.000 caracteres antes de salvá-lo.",
                    "Salvar comando", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            List<SavedCmd> items = ReadSavedCommands();
            if (items == null) return;
            if (items.Count >= 200)
            {
                UiMessage.Show("Limite de 200 comandos salvos. Remova algum antes de continuar.",
                    "Comandos salvos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            SavedCmd item = EditSavedCommand(Form.ActiveForm ?? this, items, null, text.Trim());
            if (item == null) return;
            items.Add(item);
            if (PersistSavedCommands(items))
                UiMessage.Show("Comando \"" + item.Name + "\" salvo neste Master.", "Comandos salvos");
        }

        void OpenSavedCommandsDialog(TextBox input)
        {
            List<SavedCmd> items = ReadSavedCommands();
            if (items == null) return;
            using (var dialog = RemoteDialog("Meus comandos CMD — LabComandos", 760, 510))
            {
                dialog.MinimumSize = new Size(650, 460);
                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4,
                    ColumnCount = 1, Padding = new Padding(17), BackColor = Palette.Background };
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 49));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
                dialog.Controls.Add(layout);
                layout.Controls.Add(new Label { Text = "Escolha um comando para preencher o campo CMD",
                    Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
                    ForeColor = Palette.Text, Font = new Font("Segoe UI Semibold", 11f) }, 0, 0);
                var columns = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
                    BackColor = Palette.Background };
                columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
                columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
                layout.Controls.Add(columns, 0, 1);
                var list = new ListBox { Dock = DockStyle.Fill, BackColor = Palette.Raised,
                    ForeColor = Palette.Text, Font = new Font("Segoe UI", 10f),
                    BorderStyle = BorderStyle.FixedSingle, IntegralHeight = false,
                    Margin = new Padding(0, 3, 11, 5) };
                columns.Controls.Add(list, 0, 0);
                var preview = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true,
                    BackColor = Palette.Surface, ForeColor = Palette.Text, WordWrap = true,
                    Font = new Font("Consolas", 10f), BorderStyle = BorderStyle.FixedSingle,
                    ScrollBars = ScrollBars.Vertical, Margin = new Padding(0, 3, 0, 5) };
                columns.Controls.Add(preview, 1, 0);
                var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false,
                    AutoScroll = false, BackColor = Palette.Background, Margin = Padding.Empty };
                var add = Button("Novo", null); add.Width = 90;
                var edit = Button("Editar", null); edit.Width = 90;
                var delete = Button("Excluir", null); delete.Width = 90;
                var use = Button("Usar comando", null, true); use.Width = 150;
                var close = Button("Fechar", (s, e) => dialog.Close()); close.Width = 102;
                foreach (Button button in new[] { add, edit, delete, use, close })
                {
                    button.Height = 34;
                    actions.Controls.Add(button);
                }
                layout.Controls.Add(actions, 0, 2);
                layout.Controls.Add(new Label { Text = "Os atalhos são locais e não são executados ao selecioná-los. Revise o comando antes de enviar.",
                    Dock = DockStyle.Fill, ForeColor = Palette.Muted,
                    TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true }, 0, 3);

                Action<string> refresh = (keepName) =>
                {
                    list.BeginUpdate();
                    list.Items.Clear();
                    foreach (SavedCmd entry in items.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase))
                        list.Items.Add(entry);
                    list.EndUpdate();
                    int found = -1;
                    for (int i = 0; i < list.Items.Count; i++)
                    {
                        var entry = list.Items[i] as SavedCmd;
                        if (entry != null && string.Equals(entry.Name, keepName, StringComparison.OrdinalIgnoreCase))
                        { found = i; break; }
                    }
                    if (found < 0 && list.Items.Count > 0) found = 0;
                    list.SelectedIndex = found;
                };
                Action updateSelection = () =>
                {
                    var chosen = list.SelectedItem as SavedCmd;
                    preview.Text = chosen == null ? "Selecione um comando salvo." : chosen.Command;
                    edit.Enabled = chosen != null;
                    delete.Enabled = chosen != null;
                    use.Enabled = chosen != null;
                };
                list.SelectedIndexChanged += (s, e) => updateSelection();
                add.Click += (s, e) =>
                {
                    if (items.Count >= 200)
                    {
                        UiMessage.Show(dialog, "Limite de 200 comandos salvos.", "Comandos salvos",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    var added = EditSavedCommand(dialog, items, null, input.Text);
                    if (added == null) return;
                    items.Add(added);
                    if (!PersistSavedCommands(items)) items.Remove(added);
                    else refresh(added.Name);
                };
                edit.Click += (s, e) =>
                {
                    var oldItem = list.SelectedItem as SavedCmd;
                    if (oldItem == null) return;
                    var changed = EditSavedCommand(dialog, items, oldItem, oldItem.Command);
                    if (changed == null) return;
                    int index = items.IndexOf(oldItem);
                    items[index] = changed;
                    if (!PersistSavedCommands(items)) items[index] = oldItem;
                    else refresh(changed.Name);
                };
                delete.Click += (s, e) =>
                {
                    var oldItem = list.SelectedItem as SavedCmd;
                    if (oldItem == null) return;
                    if (UiMessage.Show(dialog, "Excluir o atalho \"" + oldItem.Name + "\"?\nO comando não será executado.",
                        "Excluir comando salvo", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                    int index = items.IndexOf(oldItem);
                    items.RemoveAt(index);
                    if (!PersistSavedCommands(items)) items.Insert(index, oldItem);
                    else refresh(null);
                };
                Action select = () =>
                {
                    var chosen = list.SelectedItem as SavedCmd;
                    if (chosen == null) return;
                    input.Text = chosen.Command;
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                };
                use.Click += (s, e) => select();
                list.DoubleClick += (s, e) => select();
                dialog.CancelButton = close;
                refresh(null);
                updateSelection();
                dialog.ShowDialog(this);
                if (!input.IsDisposed && dialog.DialogResult == DialogResult.OK)
                {
                    input.Focus();
                    input.SelectionStart = input.TextLength;
                }
            }
        }
    }
}
