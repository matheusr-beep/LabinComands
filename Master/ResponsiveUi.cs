using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LabMaster
{
    /// <summary>
    /// Camada transversal de responsividade e acabamento dos controles WinForms.
    /// Mantém os controles nativos e aplica o tema da aplicação sem alterar eventos
    /// de negócio, seleção, dados ou protocolos.
    /// </summary>
    internal static class ResponsiveUi
    {
        private static readonly HashSet<Form> attached = new HashSet<Form>();
        private static readonly HashSet<Control> attachedControls = new HashSet<Control>();
        private static readonly HashSet<Control> themedScrollHosts = new HashSet<Control>();
        private static readonly HashSet<Control> themedComboBoxes = new HashSet<Control>();
        private static bool started;

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int SetWindowTheme(IntPtr hwnd, string appName, string idList);

        internal static void Start()
        {
            if (started) return;
            started = true;
            Application.Idle += DiscoverForms;
        }

        private static void DiscoverForms(object sender, EventArgs e)
        {
            foreach (Form form in Application.OpenForms.Cast<Form>().ToArray())
            {
                if (form == null || form.IsDisposed || attached.Contains(form)) continue;
                attached.Add(form);
                Configure(form);
                form.Shown += (s, args) => FitToWorkingArea(form);
                form.Resize += (s, args) => UpdateOverflow(form);
                form.FormClosed += (s, args) => attached.Remove(form);
                form.ControlAdded += (s, args) => ConfigureTree(args.Control);
            }
        }

        private static void Configure(Form form)
        {
            if (form == null || form.IsDisposed) return;
            form.AutoScaleMode = AutoScaleMode.Dpi;
            form.AutoScaleDimensions = new SizeF(96f, 96f);
            ConfigureTree(form);
        }

        private static void ConfigureTree(Control root)
        {
            if (root == null || root.IsDisposed) return;
            StyleControl(root);
            if (attachedControls.Add(root))
            {
                root.ControlAdded += (s, e) => ConfigureTree(e.Control);
                root.Disposed += (s, e) =>
                {
                    attachedControls.Remove(root);
                    themedScrollHosts.Remove(root);
                    themedComboBoxes.Remove(root);
                };
            }
            foreach (Control child in root.Controls)
                ConfigureTree(child);
            UpdateOverflow(root);
        }

        private static void StyleControl(Control control)
        {
            if (control == null || control.IsDisposed) return;

            // ComboBox padrão: uniformiza a caixa fechada e solicita o tema escuro
            // para a lista nativa quando o Windows oferece suporte.
            ComboBox combo = control as ComboBox;
            if (combo != null)
            {
                combo.BackColor = Palette.Raised;
                combo.ForeColor = Palette.Text;
                combo.FlatStyle = FlatStyle.Flat;
                ApplyComboTheme(combo);
            }

            ListBox listBox = control as ListBox;
            if (listBox != null)
            {
                listBox.BackColor = Palette.Raised;
                listBox.ForeColor = Palette.Text;
                ApplyScrollTheme(listBox);
            }

            ListView listView = control as ListView;
            if (listView != null)
            {
                listView.BackColor = Palette.Surface;
                listView.ForeColor = Palette.Text;
                ApplyScrollTheme(listView);
            }

            TreeView tree = control as TreeView;
            if (tree != null)
            {
                tree.BackColor = Palette.Surface;
                tree.ForeColor = Palette.Text;
                ApplyScrollTheme(tree);
            }

            DataGridView grid = control as DataGridView;
            if (grid != null) ApplyScrollTheme(grid);

            if (control is HScrollBar || control is VScrollBar)
                ApplyScrollTheme(control);

            ScrollableControl scrollable = control as ScrollableControl;
            if (scrollable != null && scrollable.AutoScroll)
                ApplyScrollTheme(control);

            TextBox textBox = control as TextBox;
            if (textBox != null && textBox.ScrollBars != ScrollBars.None)
                ApplyScrollTheme(textBox);

            RichTextBox richText = control as RichTextBox;
            if (richText != null && richText.ScrollBars != RichTextBoxScrollBars.None)
                ApplyScrollTheme(richText);
        }

        private static void FitToWorkingArea(Form form)
        {
            if (form == null || form.IsDisposed || form.WindowState == FormWindowState.Maximized) return;
            Rectangle area = Screen.FromControl(form).WorkingArea;
            int maxW = Math.Max(480, area.Width - 24);
            int maxH = Math.Max(360, area.Height - 24);
            if (form.Width > maxW || form.Height > maxH)
                form.Size = new Size(Math.Min(form.Width, maxW), Math.Min(form.Height, maxH));
            if (form.MinimumSize.Width > maxW || form.MinimumSize.Height > maxH)
                form.MinimumSize = new Size(Math.Min(form.MinimumSize.Width, maxW),
                    Math.Min(form.MinimumSize.Height, maxH));
            if (form.Left < area.Left || form.Top < area.Top || form.Right > area.Right || form.Bottom > area.Bottom)
            {
                int x = Math.Max(area.Left, Math.Min(form.Left, area.Right - form.Width));
                int y = Math.Max(area.Top, Math.Min(form.Top, area.Bottom - form.Height));
                form.Location = new Point(x, y);
            }
            UpdateOverflow(form);
        }

        private static void UpdateOverflow(Control parent)
        {
            if (parent == null || parent.IsDisposed) return;
            foreach (Control child in parent.Controls)
            {
                if (child.IsDisposed) continue;
                Panel panel = child as Panel;
                if (panel != null && !(panel is FlowLayoutPanel) && !(panel is TableLayoutPanel))
                {
                    bool overflow = panel.Controls.Cast<Control>().Any(c =>
                        c.Visible && (c.Right > panel.ClientSize.Width || c.Bottom > panel.ClientSize.Height));
                    if (overflow) panel.AutoScroll = true;
                }
                StyleControl(child);
                UpdateOverflow(child);
            }
        }

        private static void ApplyComboTheme(ComboBox combo)
        {
            if (combo == null || combo.IsDisposed || themedComboBoxes.Contains(combo)) return;
            themedComboBoxes.Add(combo);
            // Owner-draw garante que a lista aberta também siga a paleta no Windows 7,
            // onde o tema escuro nativo do Windows 10 não existe.
            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.DrawItem += (s, e) => DrawComboItem(combo, e);
            combo.HandleCreated += (s, e) => SetNativeTheme(combo, "DarkMode_CFD", "DarkMode_Explorer");
            if (combo.IsHandleCreated) SetNativeTheme(combo, "DarkMode_CFD", "DarkMode_Explorer");
        }

        private static void DrawComboItem(ComboBox combo, DrawItemEventArgs e)
        {
            if (combo == null || e.Index < -1) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            bool disabled = !combo.Enabled;
            Color back = selected ? Palette.Selection : Palette.Raised;
            Color fore = disabled ? Palette.Muted : Palette.Text;
            using (var brush = new SolidBrush(back)) e.Graphics.FillRectangle(brush, e.Bounds);
            string itemText = e.Index >= 0 ? combo.GetItemText(combo.Items[e.Index]) : combo.Text;
            Rectangle textBounds = Rectangle.Inflate(e.Bounds, -5, 0);
            TextRenderer.DrawText(e.Graphics, itemText, combo.Font, textBounds, fore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if ((e.State & DrawItemState.Focus) == DrawItemState.Focus)
                e.DrawFocusRectangle();
        }

        private static void ApplyScrollTheme(Control control)
        {
            if (control == null || control.IsDisposed || themedScrollHosts.Contains(control)) return;
            themedScrollHosts.Add(control);
            control.HandleCreated += (s, e) => SetNativeTheme(control, "DarkMode_Explorer", null);
            if (control.IsHandleCreated) SetNativeTheme(control, "DarkMode_Explorer", null);
        }

        private static void SetNativeTheme(Control control, string preferred, string fallback)
        {
            if (control == null || control.IsDisposed || !control.IsHandleCreated) return;
            try
            {
                int result = SetWindowTheme(control.Handle, preferred, null);
                if (result < 0 && fallback != null)
                    SetWindowTheme(control.Handle, fallback, null);
            }
            catch { /* Tema nativo opcional: Windows 7 mantém os controles padrão. */ }
        }
    }
}
