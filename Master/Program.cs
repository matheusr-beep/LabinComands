using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Linq;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using LabComandos;

namespace LabMaster
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            ResponsiveUi.Start();
            Application.Run(new MainForm());
        }
    }

    public class PcInfo
    {
        public string IP, Name, Group, Alias, UserName, ClientId, ClientVersion;
        public DateTime ArchivedAt, RegisteredAt;
        public bool Online;
        public bool ClockIssue, AuthenticationIssue, ScreenLocked;
        public long ClockDifferenceSeconds;
        public DateTime CheckedAt;
        // Estado transitório da monitoração: uma falha isolada não derruba o PC.
        public int MissedChecks;
        public DateTime LastSeenAt;
        public string DisplayName { get { return !string.IsNullOrWhiteSpace(Alias) ? Alias :
            (!string.IsNullOrWhiteSpace(Name) ? Name : "Computador"); } }
    }

    internal static class Palette
    {
        // O tema é carregado antes da construção das janelas. A troca é persistida
        // e aplicada no próximo início para que todos os controles nativos e próprios
        // sejam recriados com a mesma paleta, sem misturar cores antigas e novas.
        internal static string ThemeId { get; private set; }
        internal static readonly Color Background, Sidebar, Surface, Raised, Border, Text, Muted,
            Accent, Green, Red, Warning, Hover, AccentSoft, Selection, Stripe, MapRoom;

        static Palette()
        {
            string id = "default";
            try
            {
                string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "LabComandos", "interface-theme.txt");
                if (File.Exists(path)) id = File.ReadAllText(path).Trim().ToLowerInvariant();
            }
            catch { }
            ThemeId = id;
            if (id == "light")
            {
                Background=Color.FromArgb(242,245,249); Sidebar=Color.FromArgb(230,236,243);
                Surface=Color.FromArgb(255,255,255); Raised=Color.FromArgb(237,242,247);
                Border=Color.FromArgb(202,211,222); Text=Color.FromArgb(34,45,60); Muted=Color.FromArgb(99,113,130);
                Accent=Color.FromArgb(32,112,190); Green=Color.FromArgb(34,145,93); Red=Color.FromArgb(190,65,73);
                Warning=Color.FromArgb(174,116,26); Hover=Color.FromArgb(224,234,245); AccentSoft=Color.FromArgb(218,235,251);
                Selection=Color.FromArgb(207,228,248); Stripe=Color.FromArgb(246,248,251); MapRoom=Color.FromArgb(216,229,239);
            }
            else if (id == "blue")
            {
                Background=Color.FromArgb(8,17,39); Sidebar=Color.FromArgb(10,25,55);
                Surface=Color.FromArgb(15,31,65); Raised=Color.FromArgb(23,44,84);
                Border=Color.FromArgb(43,75,126); Text=Color.FromArgb(232,241,255); Muted=Color.FromArgb(145,170,207);
                Accent=Color.FromArgb(57,158,255); Green=Color.FromArgb(54,211,170); Red=Color.FromArgb(255,112,133);
                Warning=Color.FromArgb(255,196,87); Hover=Color.FromArgb(31,57,99); AccentSoft=Color.FromArgb(20,69,119);
                Selection=Color.FromArgb(24,78,133); Stripe=Color.FromArgb(18,38,75); MapRoom=Color.FromArgb(25,58,91);
            }
            else if (id == "amber")
            {
                Background=Color.FromArgb(27,25,23); Sidebar=Color.FromArgb(35,31,28);
                Surface=Color.FromArgb(44,39,34); Raised=Color.FromArgb(58,50,43);
                Border=Color.FromArgb(91,76,62); Text=Color.FromArgb(246,237,222); Muted=Color.FromArgb(184,166,143);
                Accent=Color.FromArgb(232,166,75); Green=Color.FromArgb(133,190,119); Red=Color.FromArgb(220,115,94);
                Warning=Color.FromArgb(244,184,91); Hover=Color.FromArgb(72,60,48); AccentSoft=Color.FromArgb(91,65,34);
                Selection=Color.FromArgb(91,67,39); Stripe=Color.FromArgb(49,43,37); MapRoom=Color.FromArgb(73,59,43);
            }
            else
            {
                ThemeId="default";
                Background=Color.FromArgb(15,20,27); Sidebar=Color.FromArgb(19,26,35);
                Surface=Color.FromArgb(24,32,42); Raised=Color.FromArgb(34,44,56);
                Border=Color.FromArgb(56,70,84); Text=Color.FromArgb(235,241,246); Muted=Color.FromArgb(155,171,184);
                Accent=Color.FromArgb(78,199,184); Green=Color.FromArgb(82,205,153); Red=Color.FromArgb(236,123,132);
                Warning=Color.FromArgb(232,179,88); Hover=Color.FromArgb(42,56,69); AccentSoft=Color.FromArgb(30,78,80);
                Selection=Color.FromArgb(33,62,67); Stripe=Color.FromArgb(27,36,47); MapRoom=Color.FromArgb(37,54,65);
            }
        }
    }

    // No Windows 10/11, combina a barra de título nativa com o tema escuro.
    // Windows 7 e builds que não suportam o atributo continuam com o visual nativo.
    internal static class ModernTitleBar
    {
        [DllImport("dwmapi.dll", PreserveSig=true)]
        private static extern int DwmSetWindowAttribute(IntPtr window,int attribute,
            ref int value,int size);
        internal static void Attach(Form form)
        {
            form.HandleCreated+=(sender,e)=>
            {
                try
                {
                    int dark=1;
                    if(DwmSetWindowAttribute(form.Handle,20,ref dark,sizeof(int))!=0)
                        DwmSetWindowAttribute(form.Handle,19,ref dark,sizeof(int));
                }
                catch(DllNotFoundException) { }
                catch(EntryPointNotFoundException) { }
                catch { /* Recurso puramente visual, sempre opcional. */ }
            };
        }
    }

    internal static class GraphicsUi
    {
        internal static GraphicsPath Round(Rectangle rect, int radius)
        {
            int d = Math.Max(2, radius * 2);
            var p = new GraphicsPath();
            p.AddArc(rect.Left, rect.Top, d, d, 180, 90);
            p.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
            p.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            p.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
        internal static void Icon(Graphics g, string name, Rectangle bounds, Color color)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = Math.Min(bounds.Width, bounds.Height) / 24f;
            var old = g.Save();
            g.TranslateTransform(bounds.X + (bounds.Width - 24 * scale) / 2f,
                                 bounds.Y + (bounds.Height - 24 * scale) / 2f);
            g.ScaleTransform(scale, scale);
            using (var p = new Pen(color, 1.9f))
            using (var b = new SolidBrush(color))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                switch (name)
                {
                    case "chrome":
                        using (var red = new SolidBrush(Color.FromArgb(234, 74, 71)))
                        using (var yellow = new SolidBrush(Color.FromArgb(252, 198, 57)))
                        using (var green = new SolidBrush(Color.FromArgb(46, 175, 99)))
                        using (var blue = new SolidBrush(Color.FromArgb(44, 137, 231)))
                        {
                            g.FillPie(red, 1, 1, 22, 22, 206, 121);
                            g.FillPie(yellow, 1, 1, 22, 22, 327, 119);
                            g.FillPie(green, 1, 1, 22, 22, 86, 120);
                            g.FillEllipse(Brushes.White, 6, 6, 12, 12);
                            g.FillEllipse(blue, 7.2f, 7.2f, 9.6f, 9.6f);
                        }
                        break;
                    case "computer":
                    case "network":
                        g.DrawRectangle(p, 3, 3, 18, 14);g.DrawLine(p, 12, 17, 12, 21);
                        g.DrawLine(p, 7, 21, 17, 21);break;
                    case "search":
                        g.DrawEllipse(p, 3, 2, 14, 14);g.DrawLine(p, 15, 15, 22, 22);break;
                    case "refresh":
                        g.DrawArc(p, 3, 3, 18, 18, 37, 288);
                        g.DrawLine(p, 19, 3, 21, 9);g.DrawLine(p, 21, 9, 15, 9);break;
                    case "map":
                        g.DrawLines(p,new[]{new Point(2,5),new Point(9,2),new Point(16,5),new Point(22,2),new Point(22,19),new Point(16,22),new Point(9,19),new Point(2,22),new Point(2,5)});
                        g.DrawLine(p,9,2,9,19);g.DrawLine(p,16,5,16,22);break;
                    case "list":
                        for(int i=0;i<3;i++){g.FillEllipse(b, 2, 4+i*7, 2.5f, 2.5f);g.DrawLine(p,8,5+i*7,22,5+i*7);}break;
                    case "grid":
                        for(int y=0;y<2;y++)for(int x=0;x<2;x++)g.DrawRectangle(p,3+x*11,3+y*11,7,7);break;
                    case "check":
                        g.DrawRectangle(p, 3, 3, 18, 18);g.DrawLine(p,7,12,11,16);g.DrawLine(p,11,16,18,8);break;
                    case "globe":
                        g.DrawEllipse(p,2,2,20,20);g.DrawEllipse(p,7,2,10,20);g.DrawLine(p,2,12,22,12);break;
                    case "terminal":
                        g.DrawRectangle(p,2,3,20,18);g.DrawLine(p,6,8,11,12);g.DrawLine(p,11,12,6,16);g.DrawLine(p,13,17,19,17);break;
                    case "folder":
                        g.DrawLines(p,new[]{new Point(2,7),new Point(9,7),new Point(11,10),new Point(22,10),new Point(22,20),new Point(2,20),new Point(2,7)});break;
                    case "play":
                        g.DrawLines(p,new[]{new Point(6,3),new Point(20,12),new Point(6,21),new Point(6,3)});break;
                    case "settings":
                        g.DrawEllipse(p,7,7,10,10);g.DrawEllipse(p,10,10,4,4);
                        for (int i=0;i<8;i++){double a=i*Math.PI/4;g.DrawLine(p,12+(float)Math.Cos(a)*9,12+(float)Math.Sin(a)*9,12+(float)Math.Cos(a)*11,12+(float)Math.Sin(a)*11);}break;
                    case "logs":
                        g.DrawRectangle(p,4,2,16,20);for(int i=0;i<3;i++)g.DrawLine(p,8,8+i*5,17,8+i*5);break;
                    case "tools":
                        // Chave inglesa: boca aberta e cabo diagonal, distinta do ícone de chave.
                        g.DrawLine(p,5,3,10,8);g.DrawLine(p,10,8,8,11);g.DrawLine(p,8,11,3,6);
                        g.DrawArc(p,1,1,11,11,205,145);g.DrawLine(p,9,10,20,21);
                        g.DrawEllipse(p,18,19,3,3);break;
                    case "printer":
                        g.DrawRectangle(p,5,2,14,7);g.DrawRectangle(p,3,9,18,9);
                        g.DrawLine(p,7,15,17,15);g.DrawLine(p,7,18,7,22);g.DrawLine(p,17,18,17,22);
                        g.DrawLine(p,7,22,17,22);g.FillEllipse(b,17,11,2,2);break;
                    case "info":
                        g.DrawEllipse(p,2,2,20,20);g.DrawLine(p,12,10,12,18);g.FillEllipse(b,11,6,2,2);break;
                    case "warning":
                        g.DrawLines(p,new[]{new Point(12,2),new Point(22,21),
                            new Point(2,21),new Point(12,2)});
                        g.DrawLine(p,12,9,12,15);g.FillEllipse(b,11,18,2,2);break;
                    case "error":
                        g.DrawEllipse(p,2,2,20,20);
                        g.DrawLine(p,8,8,16,16);g.DrawLine(p,16,8,8,16);break;
                    case "dots":
                        for (int i=0;i<3;i++)g.FillEllipse(b,4+i*7,10,3.5f,3.5f);break;
                    case "power":
                        g.DrawArc(p,3,3,18,18, -50, 280);g.DrawLine(p,12,1,12,13);break;
                    case "plus":
                        g.DrawLine(p,12,3,12,21);g.DrawLine(p,3,12,21,12);break;
                    case "arrow":
                        g.DrawLine(p,5,8,12,15);g.DrawLine(p,12,15,19,8);break;
                    default: g.DrawEllipse(p,3,3,18,18);break;
                }
            }
            g.Restore(old);
        }
    }

    // Botão reutilizável, renderizado em GDI+ para que o Windows 7/10
    // não substitua as cores por temas clássicos nem exiba bordas 3D.
    internal sealed class ModernButton : Button
    {
        public bool Primary { get; set; }
        private bool hovering, pressed;
        public ModernButton()
        {
            FlatStyle=FlatStyle.Flat;
            FlatAppearance.BorderSize=0;
            UseVisualStyleBackColor=false;
            BackColor=Palette.Raised;ForeColor=Palette.Text;
            Cursor=Cursors.Hand;
            Font=new Font("Segoe UI",9f,FontStyle.Regular);
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|
                ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);
        }
        protected override void OnMouseEnter(EventArgs e){hovering=true;Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){hovering=false;pressed=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){pressed=true;Invalidate();}base.OnMouseDown(e);}
        protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
        protected override void OnEnabledChanged(EventArgs e){Invalidate();base.OnEnabledChanged(e);}
        protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
        protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            g.Clear(Parent==null?Palette.Surface:Parent.BackColor);
            var box=new Rectangle(1,1,Math.Max(1,Width-3),Math.Max(1,Height-3));
            bool destructive=ForeColor==Palette.Red;
            Color fill=!Enabled?Palette.Surface:pressed?Palette.Selection:
                hovering?(destructive?Color.FromArgb(79,47,53):Palette.Hover):
                destructive?Color.FromArgb(57,39,45):Primary?Palette.AccentSoft:Palette.Raised;
            Color edge=destructive?Color.FromArgb(130,70,76):Primary?Color.FromArgb(62,149,142):Palette.Border;
            using(var shape=GraphicsUi.Round(box,7))
            using(var brush=new SolidBrush(fill))
            using(var line=new Pen(edge,1f))
            {g.FillPath(brush,shape);g.DrawPath(line,shape);}
            var textColor=!Enabled?Palette.Muted:destructive?Palette.Red:Palette.Text;
            TextRenderer.DrawText(g,Text,Font,new Rectangle(8,1,Math.Max(1,Width-16),Math.Max(1,Height-2)),textColor,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|
                TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
            if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(box,-4,-4));
        }
    }

    internal class NavEntry : Control
    {
        public string IconName;
        public bool Active;
        public bool Compact;
        private bool hover;
        public NavEntry(string text,string icon)
        {
            Text=text;IconName=icon;Height=48;Width=207;Cursor=Cursors.Hand;
            Font=new Font("Segoe UI",9.5f,FontStyle.Regular);
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
        }
        protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            if(Active||hover)
            {
                var highlight=new Rectangle(8,3,Math.Max(3,Width-16),Math.Max(3,Height-6));
                using(var path=GraphicsUi.Round(highlight,7))
                using(var brush=new SolidBrush(Active?Palette.AccentSoft:Palette.Raised))g.FillPath(brush,path);
            }
            if(Active)using(var brush=new SolidBrush(Palette.Accent))
            using(var marker=GraphicsUi.Round(new Rectangle(8,12,3,Math.Max(3,Height-24)),1))g.FillPath(brush,marker);
            if(Compact)
            {
                GraphicsUi.Icon(g,IconName,new Rectangle((Width-21)/2,(Height-21)/2,21,21),Active?Palette.Accent:Palette.Muted);
            }
            else if(Width<175)
            {
                GraphicsUi.Icon(g,IconName,new Rectangle(10,12,22,22),Active?Palette.Accent:Palette.Muted);
                TextRenderer.DrawText(g,Text,Font,new Rectangle(38,0,Math.Max(1,Width-43),Height),Active?Palette.Text:Palette.Muted,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
            }
            else
            {
                GraphicsUi.Icon(g,IconName,new Rectangle(23,13,22,22),Active?Palette.Accent:Palette.Muted);
                TextRenderer.DrawText(g,Text,Font,new Rectangle(61,0,Width-66,Height),Active?Palette.Text:Palette.Muted,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
            }
        }
    }

    // Botão renderizado pelo próprio programa: não depende de fontes de ícones ou tema do Windows.
    internal sealed class ToolbarButton : Control
    {
        public string IconName;
        public bool Selected;
        private bool hovering;
        public ToolbarButton(string text,string icon)
        {
            Text=text;IconName=icon;TabStop=true;Cursor=Cursors.Hand;
            Font=new Font("Segoe UI",9f,FontStyle.Regular);
            ForeColor=Palette.Text;BackColor=Palette.Raised;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|
                ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable,true);
        }
        protected override void OnMouseEnter(EventArgs e){hovering=true;Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){hovering=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
        protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if(e.KeyCode==Keys.Space||e.KeyCode==Keys.Enter){OnClick(EventArgs.Empty);e.Handled=true;}
            base.OnKeyDown(e);
        }
        protected override bool IsInputKey(Keys keyData)
        {
            return keyData==Keys.Enter||base.IsInputKey(keyData);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            var rect=new Rectangle(1,1,Math.Max(1,Width-3),Math.Max(1,Height-3));
            using(var path=GraphicsUi.Round(rect,7))
            using(var fill=new SolidBrush(Selected?Palette.AccentSoft:hovering?Palette.Hover:Palette.Raised))
            using(var border=new Pen(Selected?Color.FromArgb(67,151,148):Palette.Border,1))
            {g.FillPath(fill,path);g.DrawPath(border,path);}
            int iconSize=Math.Min(19,Math.Max(13,Height-17));
            GraphicsUi.Icon(g,IconName,new Rectangle(12,(Height-iconSize)/2,iconSize,iconSize),
                Selected?Palette.Accent:Palette.Muted);
            TextRenderer.DrawText(g,Text,Font,new Rectangle(38,2,Math.Max(1,Width-44),Math.Max(1,Height-4)),
                Palette.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|
                TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);
            if(Focused)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(rect,-3,-3),Palette.Text,Palette.Raised);
        }
    }

    internal class TileButton : Control
    {
        public string IconName,Subtitle;
        public bool Available=true;
        public TileButton(string text,string subtitle,string icon)
        {
            Text=text;Subtitle=subtitle;IconName=icon;Cursor=Cursors.Hand;TabStop=true;
            Font=new Font("Segoe UI Semibold",9.5f,FontStyle.Regular);
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            var box=new Rectangle(1,1,Math.Max(1,Width-3),Math.Max(1,Height-3));
            using(var shape=GraphicsUi.Round(box,8))
            using(var back=new SolidBrush(ClientRectangle.Contains(PointToClient(Cursor.Position))&&Available?Palette.Hover:Palette.Raised))
            using(var edge=new Pen(Palette.Border,1))
            {g.FillPath(back,shape);g.DrawPath(edge,shape);}
            bool narrow=Width<190;
            int size=narrow?22:27;
            GraphicsUi.Icon(g,IconName,new Rectangle(narrow?12:16,(Height-size)/2,size,size),
                Available?Palette.Accent:Palette.Muted);
            var textColor=Available?Palette.Text:Palette.Muted;
            int left=narrow?41:54;
            int right=Math.Max(1,Width-left-9);
            if(narrow)
            {
                TextRenderer.DrawText(g,Text,Font,new Rectangle(left,5,right,Height-10),textColor,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix);
            }
            else
            {
                // Legenda menor, inteiramente dentro de cartões com 50-60 px.
                int titleY=Math.Max(3,(Height-44)/2);
                TextRenderer.DrawText(g,Text,Font,new Rectangle(left,titleY,right,22),textColor,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
                using(var subfont=new Font("Segoe UI",8f))
                    TextRenderer.DrawText(g,Available?Subtitle:"Em preparação",subfont,
                        new Rectangle(left,titleY+22,right,19),Palette.Muted,
                        TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
            }
        }
        protected override void OnMouseEnter(EventArgs e){Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){Invalidate();base.OnMouseLeave(e);}
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if(e.KeyCode==Keys.Space||e.KeyCode==Keys.Enter){OnClick(EventArgs.Empty);e.Handled=true;}
            base.OnKeyDown(e);
        }
        protected override bool IsInputKey(Keys keyData)
        {
            return keyData==Keys.Enter||base.IsInputKey(keyData);
        }
    }

    internal sealed class SelectionBadge : Control
    {
        bool active;
        public bool Active
        {
            get{return active;}
            set{if(active==value)return;active=value;Invalidate();}
        }
        public SelectionBadge()
        {
            Width=18;Height=18;Cursor=Cursors.Hand;BackColor=Palette.Raised;
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|
                ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            var rect=new Rectangle(1,1,Math.Max(1,Width-3),Math.Max(1,Height-3));
            using(var path=GraphicsUi.Round(rect,4))
            using(var fill=new SolidBrush(active?Palette.AccentSoft:Color.FromArgb(18,24,31)))
            using(var line=new Pen(active?Palette.Accent:Palette.Border,1f))
            {g.FillPath(fill,path);g.DrawPath(line,path);}
            if(active)
            {
                using(var pen=new Pen(Palette.Accent,1.9f))
                {
                    g.DrawLine(pen,4,9,7,12);
                    g.DrawLine(pen,7,12,13,5);
                }
            }
        }
    }

    // Diálogos próprios: título, contraste, botões e resultados seguem o tema do Master.
    // Nenhum controle de pintura usa fundo transparente (compatibilidade WinForms).
    internal static class AppDialog
    {
        internal static DialogResult Show(Control owner,string title,string message,
            MessageBoxButtons buttons=MessageBoxButtons.OK,bool large=false,string iconName="info",bool defaultCancel=false)
        {
            message=message??string.Empty;
            bool multiline=large||message.IndexOf('\n')>=0||message.Length>175;
            int width=multiline?710:525;
            int height=multiline?440:240;
            using(var dialog=new Form())
            {
                dialog.Text=title;
                dialog.ClientSize=new Size(width,height);
                dialog.AutoScaleMode=AutoScaleMode.Dpi;
                dialog.StartPosition=FormStartPosition.CenterParent;
                dialog.FormBorderStyle=FormBorderStyle.FixedDialog;
                dialog.ShowInTaskbar=false;
                dialog.MaximizeBox=false;
                dialog.MinimizeBox=false;
                dialog.BackColor=Palette.Background;
                dialog.ForeColor=Palette.Text;
                dialog.Font=new Font("Segoe UI",9f);
                ModernTitleBar.Attach(dialog);

                var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,
                    BackColor=Palette.Background,Padding=new Padding(22,17,22,15),Margin=Padding.Empty};
                body.RowStyles.Add(new RowStyle(SizeType.Absolute,56));
                body.RowStyles.Add(new RowStyle(SizeType.Absolute,1));
                body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
                body.RowStyles.Add(new RowStyle(SizeType.Absolute,58));
                dialog.Controls.Add(body);

                var head=new Panel{Dock=DockStyle.Fill,BackColor=Palette.Background};
                head.Paint+=(sender,e)=>
                {
                    var iconColor=iconName=="error"?Palette.Red:
                        iconName=="warning"?Color.FromArgb(234,176,100):Palette.Accent;
                    using(var square=GraphicsUi.Round(new Rectangle(0,6,38,38),9))
                    using(var fill=new SolidBrush(Palette.Raised))e.Graphics.FillPath(fill,square);
                    GraphicsUi.Icon(e.Graphics,iconName,new Rectangle(8,14,22,22),iconColor);
                };
                var headingLabel=new Label{Text=title,Left=52,Top=7,
                    Width=width-113,Height=42,Font=new Font("Segoe UI Semibold",12f),
                    ForeColor=Palette.Text,BackColor=Palette.Background,
                    AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft};
                head.Controls.Add(headingLabel);
                body.Controls.Add(head,0,0);
                var divider=new Panel{Dock=DockStyle.Fill,BackColor=Palette.Border};
                body.Controls.Add(divider,0,1);

                if(multiline)
                {
                    var contentPanel=new Panel{Dock=DockStyle.Fill,BackColor=Palette.Surface,
                        Padding=new Padding(13),Margin=new Padding(0,15,0,12)};
                    var output=new TextBox{Multiline=true,ReadOnly=true,Text=message,Dock=DockStyle.Fill,
                        BorderStyle=BorderStyle.None,BackColor=Palette.Surface,ForeColor=Palette.Text,
                        Font=new Font(large?"Consolas":"Segoe UI",large?9.3f:10f),
                        ScrollBars=large?ScrollBars.Both:ScrollBars.Vertical,WordWrap=!large,TabStop=false};
                    contentPanel.Controls.Add(output);
                    body.Controls.Add(contentPanel,0,2);
                }
                else
                {
                    var text=new Label{Text=message,Dock=DockStyle.Fill,
                        ForeColor=Palette.Text,BackColor=Palette.Background,
                        Font=new Font("Segoe UI",10f),TextAlign=ContentAlignment.MiddleLeft,
                        Padding=new Padding(4,9,4,8),AutoEllipsis=false};
                    body.Controls.Add(text,0,2);
                }

                var controls=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,
                    Margin=Padding.Empty,BackColor=Palette.Background};
                controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
                controls.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                body.Controls.Add(controls,0,3);
                if(multiline)
                {
                    var copy=new ModernButton{Text="Copiar texto",Width=126,Height=36,Margin=new Padding(0,12,0,0)};
                    copy.Click+=(sender,e)=>
                    {
                        try{Clipboard.SetText(message);copy.Text="Copiado";}
                        catch{copy.Text="Não foi possível copiar";copy.Width=164;}
                    };
                    controls.Controls.Add(copy,0,0);
                }
                var actions=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,
                    FlowDirection=FlowDirection.RightToLeft,WrapContents=false,
                    Margin=Padding.Empty,Padding=Padding.Empty,BackColor=Palette.Background};
                controls.Controls.Add(actions,1,0);
                var accept=new ModernButton{Width=112,Height=36,Primary=true,Margin=new Padding(7,12,0,0)};
                actions.Controls.Add(accept);
                dialog.AcceptButton=accept;
                if(buttons==MessageBoxButtons.YesNo)
                {
                    accept.Text="Confirmar";
                    accept.Click+=(sender,e)=>{dialog.DialogResult=DialogResult.Yes;dialog.Close();};
                    var decline=new ModernButton{Text="Cancelar",Width=112,Height=36,
                        Margin=new Padding(7,12,0,0)};
                    decline.Click+=(sender,e)=>{dialog.DialogResult=DialogResult.No;dialog.Close();};
                    actions.Controls.Add(decline);
                    dialog.CancelButton=decline;
                    if(defaultCancel)
                    {
                        dialog.AcceptButton=decline;
                        dialog.Shown+=(sender,e)=>decline.Focus();
                    }
                }
                else
                {
                    accept.Text="Entendi";
                    accept.Click+=(sender,e)=>{dialog.DialogResult=DialogResult.OK;dialog.Close();};
                    dialog.CancelButton=accept;
                }
                Form parent=owner==null?null:owner.FindForm();
                return parent==null?dialog.ShowDialog():dialog.ShowDialog(parent);
            }
        }
    }

    // Compatibilidade com as assinaturas do MessageBox: os módulos existentes
    // preservam o mesmo fluxo de confirmação sem depender do visual do Windows.
    internal static class UiMessage
    {
        static string IconFor(MessageBoxIcon icon)
        {
            if(icon==MessageBoxIcon.Error)return "error";
            if(icon==MessageBoxIcon.Warning)return "warning";
            return "info";
        }
        internal static DialogResult Show(string text)
        {return AppDialog.Show(Form.ActiveForm,"LabComandos",text);}
        internal static DialogResult Show(string text,string caption)
        {return AppDialog.Show(Form.ActiveForm,caption,text);}
        internal static DialogResult Show(string text,string caption,MessageBoxButtons buttons)
        {return AppDialog.Show(Form.ActiveForm,caption,text,buttons);}
        internal static DialogResult Show(string text,string caption,MessageBoxButtons buttons,MessageBoxIcon icon)
        {return AppDialog.Show(Form.ActiveForm,caption,text,buttons,false,IconFor(icon));}
        internal static DialogResult Show(IWin32Window owner,string text,string caption,
            MessageBoxButtons buttons,MessageBoxIcon icon)
        {
            return AppDialog.Show(owner as Control??Form.ActiveForm,caption,text,buttons,false,IconFor(icon));
        }
        internal static DialogResult Show(IWin32Window owner,string text,string caption,
            MessageBoxButtons buttons,MessageBoxIcon icon,MessageBoxDefaultButton defaultButton)
        {
            return AppDialog.Show(owner as Control??Form.ActiveForm,caption,text,
                buttons,false,IconFor(icon),defaultButton==MessageBoxDefaultButton.Button2);
        }
    }


    public partial class MainForm : Form
    {
        readonly Dictionary<string,PcInfo> devices=new Dictionary<string,PcInfo>();
        readonly Dictionary<string,PcInfo> archivedDevices=new Dictionary<string,PcInfo>();
        readonly HashSet<string> revokedClientIds=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> selectedIps=new HashSet<string>();
        readonly System.Windows.Forms.Timer refreshTimer=new System.Windows.Forms.Timer();
        readonly System.Windows.Forms.Timer discoveryTimer=new System.Windows.Forms.Timer();
        readonly System.Windows.Forms.Timer activityCaptureTimer=new System.Windows.Forms.Timer();
        bool activityCaptureBusy=false;
        CancellationTokenSource masterPresenceStop = new CancellationTokenSource();
        string activeMasterPresenceSecret = "";
        string printerClientIdPath, selectedPrinterClientId = "";
        DateTime lastActivityRetentionCleanup=DateTime.MinValue;
        readonly ToolTip hints=new ToolTip{AutoPopDelay=9000,InitialDelay=350,ReshowDelay=150};
        string configDir,configPath,archivedPath,revokedPath,keyPath,browserSettingsPath,lastSitePath,subnetPath;
        bool checking, discovering, listMode=true, mapMode=false, searchHint=true, renderingCards=false, onlyOnline=false;
        // Ordenação manual: preserva a seleção por IP e funciona com o DataGridView não vinculado.
        string sortColumn="state", sortSettingsPath;
        bool sortAscending=false; // Ordem inicial: computadores online primeiro.
        bool browserIncognito=true,browserMaximized=true,browserNewWindow=true,browserSeparateProfile=true;
        TextBox search=new TextBox(),alias=new TextBox(),subnet=new TextBox(),ip=new TextBox(),key=new TextBox(),url=new TextBox(),siteQuick=new TextBox(),programQuick=new TextBox(),exe=new TextBox(),group=new TextBox(),history=new TextBox();
        ComboBox filter=new ComboBox();
        DataGridView grid=new DataGridView();
        FlowLayoutPanel cards=new FlowLayoutPanel();
        Panel overviewPage=new Panel(),actionsPage=new Panel(),toolsPage=new Panel(),printPage=new Panel(),screensPage=new Panel(),historyPage=new Panel(),settingsPage=new Panel(),aboutPage=new Panel(),pageHost=new Panel();
        readonly System.Windows.Forms.Timer screensTimer=new System.Windows.Forms.Timer();
        readonly Dictionary<string,Tuple<Label,PictureBox>> screenTiles=new Dictionary<string,Tuple<Label,PictureBox>>();
        readonly Dictionary<string,Panel> screenCards=new Dictionary<string,Panel>();
        FlowLayoutPanel screensGallery;
        Label screensSummary;
        TrackBar screenSizeSlider;
        Label screenSizeValue;
        int screenTileWidth=210;
        bool screensBusy=false;
        Label onlineTotal=new Label(),offlineTotal=new Label(),devicesTotal=new Label(),selectionCount=new Label(),status=new Label(),selectedDevice=new Label(),timerStatus=new Label();
        readonly Dictionary<string,NavEntry> menu=new Dictionary<string,NavEntry>();
        Control listButton,cardButton,mapButton,onlineFilterButton;
        Button scan=new Button(),refresh=new Button(),screenLockButton;
        string currentPage="Computadores";
        string layoutModel="classic",layoutSettingsPath;
        bool commandBarAtTop=false;
        TableLayoutPanel commandBarPanel,rootLayout,bodyLayout;
        Panel mainHeader,mainFooter;
        FlowLayoutPanel headerActions;
        Label headerTitle,headerSubtitle;
        Control[] headerStats;
        Button headerConfig;
        FlowLayoutPanel navEntries;
        ComboBox activityPcChoice;
        bool activityChoiceUpdating=false;
        DateTimePicker activityDateChoice;
        FlowLayoutPanel activityItems;
        Label activitySummary;
        PictureBox activityPreview;
        string[] activityFiles = new string[0];
        int activityPageIndex = 0;
        int activityLoadGeneration = 0;
        const int ActivityPageSize = 60;
        Button activityPreviousPage, activityNextPage;
        Label activityPageLabel;
        bool mapFullscreen;
        Action adaptLayoutAction;

        public MainForm()
        {
            var workArea=Screen.PrimaryScreen.WorkingArea;
            int initialWidth=Math.Min(1460,Math.Max(680,workArea.Width-40));
            int initialHeight=Math.Min(850,Math.Max(480,workArea.Height-50));
            Text="LabComandos Master v1.13.98";Size=new Size(initialWidth,initialHeight);
            MinimumSize=new Size(Math.Min(850,initialWidth),Math.Min(525,initialHeight));
            StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.Dpi;
            Font=new Font("Segoe UI",9f);BackColor=Palette.Background;ForeColor=Palette.Text;
            DoubleBuffered=true;
            ModernTitleBar.Attach(this);
            configDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"LabComandos");
            Directory.CreateDirectory(configDir);
            keyPath=Path.Combine(configDir,"master-key.txt");configPath=Path.Combine(configDir,"master-pcs.txt");
            printerClientIdPath=Path.Combine(configDir,"printer-client-id.txt");
            try{if(File.Exists(printerClientIdPath))selectedPrinterClientId=File.ReadAllText(printerClientIdPath).Trim();}catch{}
            archivedPath=Path.Combine(configDir,"master-pcs-archived.txt");revokedPath=Path.Combine(configDir,"master-pcs-revoked.txt");subnetPath=Path.Combine(configDir,"discovery-subnets.txt");
            browserSettingsPath=Path.Combine(configDir,"browser-options.txt");
            lastSitePath=Path.Combine(configDir,"last-site.txt");
            sortSettingsPath=Path.Combine(configDir,"list-sort.txt");
            layoutSettingsPath=Path.Combine(configDir,"interface-layout.txt");
            try{if(File.Exists(layoutSettingsPath)){string saved=File.ReadAllText(layoutSettingsPath).Trim().ToLowerInvariant();
                if(new[]{"classic","topnav","command","compact"}.Contains(saved))layoutModel=saved;}}catch{}
            LoadSortSettings();
            LoadBrowserSettings(); LoadSchoolMap(); BuildInterface();
            try{if(File.Exists(subnetPath)){string savedSubnets=File.ReadAllText(subnetPath).Trim();if(savedSubnets.Length>0)subnet.Text=savedSubnets;}}catch{}
            // O campo do painel e o da tela Ações Remotas mostram sempre o mesmo endereço.
            siteQuick.TextChanged+=(s,e)=>{if(url.Text!=siteQuick.Text)url.Text=siteQuick.Text;};
            url.TextChanged+=(s,e)=>{if(siteQuick.Text!=url.Text)siteQuick.Text=url.Text;};
            programQuick.TextChanged+=(s,e)=>{if(exe.Text!=programQuick.Text)exe.Text=programQuick.Text;};
            exe.TextChanged+=(s,e)=>{if(programQuick.Text!=exe.Text)programQuick.Text=exe.Text;};
            programQuick.Text=string.IsNullOrWhiteSpace(exe.Text)?"notepad.exe":exe.Text;
            string previousSite="https://kahoot.com";
            try{if(File.Exists(lastSitePath)){string stored=File.ReadAllText(lastSitePath).Trim();if(stored.Length>0)previousSite=stored;}}catch{}
            siteQuick.Text=previousSite;
            if(File.Exists(keyPath))key.Text=File.ReadAllText(keyPath).Trim();
            key.TextChanged+=(s,e)=>StartMasterPresence();
            LoadDevices();LoadArchivedDevices();LoadRevokedClientIds();UpdateFilters();Render();
            refreshTimer.Interval=30000;refreshTimer.Tick+=async(s,e)=>await RefreshStatus();refreshTimer.Start();
            // Redescobre Clientes periodicamente para acompanhar alterações de IP via DHCP.
            discoveryTimer.Interval=10*60*1000;discoveryTimer.Tick+=async(s,e)=>{if(!discovering&&!checking&&key.Text.Trim().Length>=20)await Discover(true);};discoveryTimer.Start();
            activityCaptureTimer.Interval=30000;activityCaptureTimer.Tick+=async(s,e)=>await CaptureActivitySnapshots();activityCaptureTimer.Start();
            screensTimer.Interval=4000;screensTimer.Tick+=async(s,e)=>await RefreshSelectedScreens();
            Shown+=async(s,e)=>{StartMasterPresence();await RefreshStatus();await Discover(true);};
            FormClosing+=(s,e)=>{masterPresenceStop.Cancel();StopCmdRepeatTimer(false);refreshTimer.Stop();discoveryTimer.Stop();screensTimer.Stop();activityCaptureTimer.Stop();if(key.Text.Trim().Length>=20)File.WriteAllText(keyPath,key.Text.Trim());SaveDevices();SaveArchivedDevices();SaveRevokedClientIds();try{File.WriteAllText(subnetPath,subnet.Text.Trim());}catch{}SaveLastSite();SaveSchoolMap();};
        }

        Button Button(string title,EventHandler onClick,bool primary=false)
        {
            // Largura mínima compatível com o texto evita cortes em fontes 125%/150%.
            int measured;
            using(var measureFont=new Font("Segoe UI",9f))
                measured=TextRenderer.MeasureText(title,measureFont).Width;
            var b=new ModernButton{Text=title,Height=36,Width=Math.Max(108,measured+24),Primary=primary,
                Margin=new Padding(4,3,4,3),TextAlign=ContentAlignment.MiddleCenter};
            if(onClick!=null)b.Click+=onClick;
            return b;
        }
        TextBox Field(TextBox t,int width)
        {
            t.Width=width;t.Height=32;t.BackColor=Palette.Raised;t.ForeColor=Palette.Text;
            t.BorderStyle=BorderStyle.FixedSingle;t.Margin=new Padding(4,4,12,5);
            return t;
        }
        Label Label(string txt,int width=140)
        {
            return new Label{Text=txt,Width=width,Height=26,ForeColor=Palette.Muted,
                TextAlign=ContentAlignment.MiddleLeft,Margin=new Padding(4,5,2,4)};
        }
        FlowLayoutPanel Strip(int h=46)
        {
            return new FlowLayoutPanel{Height=h,Width=720,WrapContents=false,AutoScroll=true,BackColor=Palette.Surface,Padding=new Padding(8,5,8,1)};
        }
        void BuildInterface()
        {
            // Estrutura com quatro faixas. A barra remota não pertence ao painel
            // de computadores: atravessa TODA a janela, inclusive abaixo da sidebar.
            var root=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=4,ColumnCount=1,BackColor=Palette.Background,Margin=Padding.Empty};
            rootLayout=root;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute,82));
            root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute,180));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute,30));
            Controls.Add(root);
            var head=new Panel{Dock=DockStyle.Fill,BackColor=Palette.Sidebar};mainHeader=head;root.Controls.Add(head,0,0);
            head.Paint+=(s,e)=>{using(var p=new Pen(Palette.Border))e.Graphics.DrawLine(p,0,head.Height-1,head.Width,head.Height-1);
                int iconSize=mapMode?32:49;int iconX=mapMode?14:22;int iconY=mapMode?7:18;
                GraphicsUi.Icon(e.Graphics,"network",new Rectangle(iconX,iconY,iconSize,iconSize),Palette.Accent);};
            headerTitle=new Label{Text="LabComandos",Location=new Point(88,15),Size=new Size(390,35),ForeColor=Palette.Text,Font=new Font("Segoe UI Semibold",18f,FontStyle.Regular)};head.Controls.Add(headerTitle);
            headerSubtitle=new Label{Text="CONTROLE DO LABORATÓRIO",Location=new Point(90,52),Size=new Size(390,22),ForeColor=Palette.Muted,Font=new Font("Segoe UI",9f)};head.Controls.Add(headerSubtitle);
            var headRight=new FlowLayoutPanel{Dock=DockStyle.Right,Width=640,FlowDirection=FlowDirection.RightToLeft,WrapContents=false,Padding=new Padding(0,16,10,0),BackColor=Palette.Sidebar};
            headerActions=headRight;head.Controls.Add(headRight);
            var config=Button("Configurações",(s,e)=>ShowPage("Configurações"));config.Width=142;config.Height=46;headerConfig=config;headRight.Controls.Add(config);
            var statTotal=StatBox("Total",devicesTotal,Palette.Muted);var statOffline=StatBox("Offline",offlineTotal,Palette.Muted);var statOnline=StatBox("Online",onlineTotal,Palette.Green);
            headerStats=new Control[]{statTotal,statOffline,statOnline};
            headRight.Controls.Add(statTotal);headRight.Controls.Add(statOffline);headRight.Controls.Add(statOnline);

            var body=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=1,ColumnCount=2,BackColor=Palette.Background};
            bodyLayout=body;
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,216));body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));root.Controls.Add(body,0,1);
            var left=new Panel{Dock=DockStyle.Fill,BackColor=Palette.Sidebar};body.Controls.Add(left,0,0);
            var entries=new FlowLayoutPanel{Dock=DockStyle.Top,Height=410,FlowDirection=FlowDirection.TopDown,WrapContents=false,BackColor=Palette.Sidebar,Padding=new Padding(0,15,0,0)};navEntries=entries;
            left.Controls.Add(entries);
            AddNav(entries,"Computadores","computer",()=>ShowPage("Computadores"));
            AddNav(entries,"Ações Remotas","terminal",()=>ShowPage("Ações Remotas"));
            AddNav(entries,"Telas","grid",()=>ShowPage("Telas"));
            AddNav(entries,"Ferramentas","tools",()=>ShowPage("Ferramentas"));
            AddNav(entries,"Impressão","printer",()=>ShowPage("Impressão"));
            AddNav(entries,"Opções Chrome","chrome",()=>BrowserOptions());
            AddNav(entries,"Logs","logs",()=>ShowPage("Logs"));
            AddNav(entries,"Sobre","info",()=>ShowPage("Sobre"));
            left.Controls.Add(new Label{Text="MASTER v1.13.98\nTCP 45980  •  Rede local",Dock=DockStyle.Bottom,Height=66,
                Padding=new Padding(15,8,0,0),ForeColor=Palette.Muted});

            pageHost.Dock=DockStyle.Fill;pageHost.BackColor=Palette.Background;body.Controls.Add(pageHost,1,0);
            foreach(var page in new[]{overviewPage,actionsPage,toolsPage,printPage,screensPage,historyPage,settingsPage,aboutPage})
            {page.Dock=DockStyle.Fill;page.BackColor=Palette.Background;pageHost.Controls.Add(page);}
            BuildOverview();BuildActions();BuildTools();BuildPrintCenter();BuildScreens();BuildHistory();BuildSettings();BuildAbout();ShowPage("Computadores");
            BuildCommandBar(root); // Usável em qualquer tela, sem esconder a lista.
            var footer=new Panel{Dock=DockStyle.Fill,BackColor=Palette.Sidebar};mainFooter=footer;root.Controls.Add(footer,0,3);
            status.Dock=DockStyle.Fill;status.ForeColor=Palette.Muted;status.Padding=new Padding(24,8,0,0);footer.Controls.Add(status);
            timerStatus.Dock=DockStyle.Right;timerStatus.Width=510;timerStatus.TextAlign=ContentAlignment.MiddleRight;timerStatus.Padding=new Padding(4,0,18,0);timerStatus.ForeColor=Palette.Muted;timerStatus.Font=new Font("Segoe UI Semibold",9f);timerStatus.Text="Temporizador CMD: desligado";footer.Controls.Add(timerStatus);
            footer.Paint+=(s,e)=>{using(var p=new Pen(Palette.Border))e.Graphics.DrawLine(p,0,0,footer.Width,0);};
            ApplyLayoutModel(root,head,body,left,entries,pageHost,bottom:commandBarPanel,footer:footer);
            Action adaptLayout=() =>
            {
                if(IsDisposed||root.IsDisposed)return;
                int h=Math.Max(500,ClientSize.Height);
                if(!mapMode||mapFullscreen)
                {
                    root.RowStyles[0].Height=mapFullscreen?0:Math.Max(64,Math.Min(82,h*0.12f));
                    int commandRow=layoutModel=="command"?1:2;
                    root.RowStyles[commandRow].Height=(mapMode||currentPage=="Telas")?0:Math.Max(142,Math.Min(180,h*0.25f));
                    root.RowStyles[3].Height=mapFullscreen?0:30;
                }
                if(body.ColumnCount==2)
                {
                    if(mapFullscreen)body.ColumnStyles[0].Width=0;
                    else if(mapMode||layoutModel=="compact")body.ColumnStyles[0].Width=62;
                    else if(layoutModel!="topnav")body.ColumnStyles[0].Width=Math.Max(166,Math.Min(216,ClientSize.Width*0.19f));
                }
                if(body.RowCount==2)body.RowStyles[0].Height=mapMode?0:54;
                headRight.AutoScroll=false;
                headRight.Width=mapMode?170:Math.Max(300,Math.Min(640,ClientSize.Width-390));
                int titleWidth=Math.Max(120,head.Width-headRight.Width-(mapMode?90:110));
                if(headerTitle!=null){headerTitle.Width=titleWidth;headerTitle.Location=mapMode?new Point(58,7):new Point(88,15);headerTitle.Font=new Font("Segoe UI Semibold",mapMode?14f:18f,FontStyle.Regular);}
                if(headerSubtitle!=null)headerSubtitle.Visible=!mapMode;
                if(headerConfig!=null){headerConfig.Width=mapMode?132:142;headerConfig.Height=mapMode?34:46;}
                if(headerActions!=null)headerActions.Padding=mapMode?new Padding(0,6,8,0):new Padding(0,16,10,0);
                if(headerStats!=null)foreach(Control stat in headerStats)stat.Visible=!mapMode;
            };
            adaptLayoutAction=adaptLayout;
            Resize+= (s,e)=>adaptLayout();adaptLayout();

        }
        void ApplyLayoutModel(TableLayoutPanel root,Panel head,TableLayoutPanel body,Panel left,
            FlowLayoutPanel entries,Panel host,TableLayoutPanel bottom,Panel footer)
        {
            root.SuspendLayout();body.SuspendLayout();
            // Desacopla os elementos antes de mudar a hierarquia: os mesmos controles
            // e handlers são reaproveitados, portanto nenhuma função é duplicada.
            if(layoutModel=="topnav")
            {
                left.Controls.Remove(entries);left.Controls.Clear();body.Controls.Remove(left);
                body.Controls.Remove(host);body.Controls.Clear();body.ColumnStyles.Clear();body.RowStyles.Clear();
                body.ColumnCount=1;body.RowCount=2;
                body.RowStyles.Add(new RowStyle(SizeType.Absolute,54));body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
                var nav=new FlowLayoutPanel{Dock=DockStyle.Fill,Height=54,FlowDirection=FlowDirection.LeftToRight,
                    WrapContents=false,AutoScroll=true,BackColor=Palette.Sidebar,Padding=new Padding(10,3,8,2),Margin=Padding.Empty};
                foreach(Control c in entries.Controls.Cast<Control>().ToArray())
                {c.Width=145;c.Height=46;c.Margin=new Padding(3,0,3,0);nav.Controls.Add(c);}
                body.Controls.Add(nav,0,0);body.Controls.Add(host,0,1);
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
                body.BackColor=Palette.Background;
            }
            else if(layoutModel=="compact")
            {
                left.Controls.Remove(entries);left.Controls.Clear();body.Controls.Remove(left);body.Controls.Remove(host);body.Controls.Clear();
                body.ColumnStyles.Clear();body.RowStyles.Clear();body.ColumnCount=2;body.RowCount=1;
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,62));body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
                var rail=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,
                    AutoScroll=true,BackColor=Palette.Sidebar,Padding=new Padding(5,7,5,3),Margin=Padding.Empty};
                foreach(Control c in entries.Controls.Cast<Control>().ToArray())
                {var n=c as NavEntry;if(n!=null)n.Compact=true;c.Width=42;c.Height=42;c.Margin=new Padding(0,1,0,2);
                    hints.SetToolTip(c,c.Text);rail.Controls.Add(c);}
                body.Controls.Add(rail,0,0);body.Controls.Add(host,1,0);
            }
            else if(layoutModel=="command")
            {
                // A central de comandos coloca as ações no topo, antes da área de trabalho.
                root.Controls.Remove(bottom);root.Controls.Remove(body);root.Controls.Remove(footer);
                root.Controls.Add(bottom,0,1);root.Controls.Add(body,0,2);root.Controls.Add(footer,0,3);
                root.RowStyles[1].SizeType=SizeType.Absolute;root.RowStyles[1].Height=180;
                root.RowStyles[2].SizeType=SizeType.Percent;root.RowStyles[2].Height=100;
                commandBarAtTop=true;
            }
            // classic preserva a composição aprovada: sidebar + conteúdo + comandos inferiores.
            body.ResumeLayout(true);root.ResumeLayout(true);
        }

        Panel StatBox(string caption,Label number,Color color)
        {
            var box=new Panel{Width=132,Height=47,BackColor=Palette.Sidebar,Margin=new Padding(5,2,5,0)};
            number.Text="0";number.ForeColor=Palette.Text;number.Font=new Font("Segoe UI Semibold",14f,FontStyle.Regular);
            number.BackColor=Color.Transparent;
            box.Paint+=(sender,e)=>
            {
                e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
                var frame=new Rectangle(1,1,Math.Max(2,box.Width-3),Math.Max(2,box.Height-3));
                using(var shape=GraphicsUi.Round(frame,8))
                using(var bg=new SolidBrush(Palette.Background))
                using(var border=new Pen(Palette.Border,0.8f))
                {e.Graphics.FillPath(bg,shape);e.Graphics.DrawPath(border,shape);}
                GraphicsUi.Icon(e.Graphics,"computer",new Rectangle(9,12,22,22),color);
            };
            number.Location=new Point(39,3);number.Size=new Size(38,31);box.Controls.Add(number);
            box.Controls.Add(new Label{Text=caption,ForeColor=color,BackColor=Color.Transparent,Location=new Point(79,13),Size=new Size(50,23),Font=new Font("Segoe UI",8f)});
            return box;
        }
        void AddNav(FlowLayoutPanel parent,string title,string icon,Action go)
        {
            var entry=new NavEntry(title,icon);entry.Margin=new Padding(0,0,0,3);
            entry.Click+=(s,e)=>go();parent.Controls.Add(entry);menu[title]=entry;
        }
        void ShowPage(string page)
        {
            currentPage=page;
            // A barra inferior ocupa 180 px. Na galeria de telas ela é recolhida
            // para maximizar a área útil das prévias; volta ao navegar para outra página.
            var mainRoot=Controls.OfType<TableLayoutPanel>().FirstOrDefault(x=>x.RowCount==4);
            if(mainRoot!=null){int commandRow=layoutModel=="command"?1:2;
                mainRoot.RowStyles[commandRow].Height=page=="Telas"?0:Math.Max(142,Math.Min(180,ClientSize.Height*0.25f));}
            overviewPage.Visible=page=="Computadores";actionsPage.Visible=page=="Ações Remotas";
            screensPage.Visible=page=="Telas";
            if(page=="Telas"){if(screenTiles.Count==0)RebuildScreenTiles();screensTimer.Start();_ = RefreshSelectedScreens();}
            else screensTimer.Stop();
            toolsPage.Visible=page=="Ferramentas";printPage.Visible=page=="Impressão";historyPage.Visible=page=="Logs";
            settingsPage.Visible=page=="Configurações";aboutPage.Visible=page=="Sobre";
            foreach(var item in menu){item.Value.Active=item.Key==page;item.Value.Invalidate();}
            Control target=page=="Computadores"?(Control)overviewPage:page=="Ações Remotas"?actionsPage:
                page=="Telas"?screensPage:page=="Ferramentas"?toolsPage:page=="Impressão"?printPage:page=="Logs"?historyPage:page=="Configurações"?settingsPage:aboutPage;
            target.BringToFront();
        }
        Panel Section(string title,string subtitle="")
        {
            var panel=new Panel{Dock=DockStyle.Fill,BackColor=Palette.Surface,Padding=new Padding(17)};
            panel.Controls.Add(new Label{Text=title,Left=22,Top=15,Width=760,Height=33,Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right,ForeColor=Palette.Text,Font=new Font("Segoe UI",15f,FontStyle.Bold)});
            if(subtitle.Length>0)panel.Controls.Add(new Label{Text=subtitle,Left=23,Top=54,Width=780,Height=27,Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right,ForeColor=Palette.Muted});
            return panel;
        }
        // Layout principal inspirado na referência aprovada. Não utiliza troca de
        // parent/coluna durante Resize: a toolbar reserva sua própria altura.
        void BuildOverview()
        {
            overviewPage.AutoScroll=false;
            // Apenas toolbar + conteúdo; não reservar espaço interno para ações.
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,
                BackColor=Palette.Background,Padding=new Padding(15,4,15,5),Margin=Padding.Empty};
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,49));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            overviewPage.Controls.Add(layout);

            // A busca, os filtros e os modos de visualização têm uma área dedicada.
            // O layout de duas linhas, quando necessário, nunca invade a grade.
            var toolbar=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty,BackColor=Palette.Background};
            layout.Controls.Add(toolbar,0,0);
            var findPanel=new Panel{BackColor=Palette.Surface};
            findPanel.Paint+=(sender,e)=>
            {
                using(var path=GraphicsUi.Round(new Rectangle(0,1,Math.Max(1,findPanel.Width-2),Math.Max(1,findPanel.Height-3)),5))
                using(var border=new Pen(Palette.Border))e.Graphics.DrawPath(border,path);
                GraphicsUi.Icon(e.Graphics,"search",new Rectangle(13,(findPanel.Height-20)/2,20,20),Palette.Muted);
            };
            search.BorderStyle=BorderStyle.None;search.BackColor=Palette.Surface;
            search.Font=new Font("Segoe UI",10f);search.ForeColor=Palette.Muted;
            search.Text="Pesquisar computador...";searchHint=true;
            findPanel.Controls.Add(search);
            findPanel.Resize+=(sender,e)=>
            {
                search.SetBounds(43,Math.Max(5,(findPanel.ClientSize.Height-search.PreferredHeight)/2),
                    Math.Max(30,findPanel.ClientSize.Width-57),Math.Max(23,search.PreferredHeight));
            };
            search.Enter+=(sender,e)=>{if(searchHint){searchHint=false;search.Text="";search.ForeColor=Palette.Text;}};
            search.Leave+=(sender,e)=>{if(string.IsNullOrWhiteSpace(search.Text)){searchHint=true;search.Text="Pesquisar computador...";search.ForeColor=Palette.Muted;}};
            search.TextChanged+=(sender,e)=>{if(!searchHint)Render();};
            toolbar.Controls.Add(findPanel);

            var reload=new ToolbarButton("Atualizar","refresh");
            reload.Click+=async(sender,e)=>await RefreshStatus();
            var archivedButton=new ToolbarButton("Inativos","archive");
            archivedButton.Click+=(sender,e)=>OpenArchivedDevicesDialog();
            hints.SetToolTip(archivedButton,"Ver, reativar ou remover computadores arquivados após 72 horas sem comunicação.");
            toolbar.Controls.Add(archivedButton);
            hints.SetToolTip(reload,"Atualizar o status dos computadores");
            toolbar.Controls.Add(reload);

            // Filtro de visualização: alterna sem excluir PCs cadastrados nem alterar status.
            // O estado Selected fica visível como uma opção ligada/desligada.
            var onlineToggle=new ToolbarButton("Só online","computer");
            onlineFilterButton=onlineToggle;
            onlineToggle.Click+=(sender,e)=>
            {
                onlyOnline=!onlyOnline;
                onlineToggle.Selected=onlyOnline;
                onlineToggle.Invalidate();
                Render();
            };
            hints.SetToolTip(onlineToggle,"Mostrar apenas computadores online na Lista e nos Cartões. Os offline continuam cadastrados.");
            toolbar.Controls.Add(onlineToggle);

            var groupPanel=new Panel{BackColor=Palette.Background};
            var groupTitle=new Label{Text="Grupo",ForeColor=Palette.Muted,
                Font=new Font("Segoe UI",9f),TextAlign=ContentAlignment.MiddleLeft};
            groupPanel.Controls.Add(groupTitle);
            filter.DropDownStyle=ComboBoxStyle.DropDownList;
            filter.BackColor=Palette.Raised;filter.ForeColor=Palette.Text;
            filter.FlatStyle=FlatStyle.Flat;filter.Font=new Font("Segoe UI",9.5f);
            groupPanel.Controls.Add(filter);
            filter.SelectedIndexChanged+=(sender,e)=>Render();
            groupPanel.Resize+=(sender,e)=>
            {
                groupTitle.SetBounds(0,0,47,groupPanel.Height);
                filter.SetBounds(49,Math.Max(4,(groupPanel.Height-filter.PreferredHeight)/2),
                    Math.Max(55,groupPanel.Width-49),filter.PreferredHeight);
            };
            toolbar.Controls.Add(groupPanel);

            var list=new ToolbarButton("Lista","list");
            list.Click+=(sender,e)=>{mapMode=false;listMode=true;Render();};listButton=list;
            toolbar.Controls.Add(list);
            var card=new ToolbarButton("Cartões","grid");
            card.Click+=(sender,e)=>{mapMode=false;listMode=false;Render();};cardButton=card;
            toolbar.Controls.Add(card);
            var map=new ToolbarButton("Mapa","map");
            map.Click+=(sender,e)=>{mapMode=true;Render();UpdateMapUi();};mapButton=map;
            toolbar.Controls.Add(map);

            bool arranging=false;
            Action arrange=()=>
            {
                if(arranging||toolbar.IsDisposed)return;
                arranging=true;
                try
                {
                    int w=Math.Max(1,toolbar.ClientSize.Width);
                    const int gap=9;
                    if(w>=1080)
                    {
                        if(layout.RowStyles[0].Height!=49)layout.RowStyles[0].Height=49;
                        int y=3,h=40;
                        int updateWidth=116,onlineWidth=108,archiveWidth=98,groupWidth=185,listWidth=90,cardWidth=96,mapWidth=93;
                        int searchWidth=Math.Max(150,w-(updateWidth+onlineWidth+archiveWidth+groupWidth+listWidth+cardWidth+mapWidth+gap*7));
                        int x=0;
                        findPanel.SetBounds(x,y,searchWidth,h);x+=searchWidth+gap;
                        onlineToggle.SetBounds(x,y,onlineWidth,h);x+=onlineWidth+gap;
                        reload.SetBounds(x,y,updateWidth,h);x+=updateWidth+gap;
                        archivedButton.SetBounds(x,y,archiveWidth,h);x+=archiveWidth+gap;
                        groupPanel.SetBounds(x,y,groupWidth,h);x+=groupWidth+gap;
                        list.SetBounds(x,y,listWidth,h);x+=listWidth+gap;
                        card.SetBounds(x,y,cardWidth,h);x+=cardWidth+gap;
                        map.SetBounds(x,y,Math.Max(78,w-x),h);
                    }
                    else
                    {
                        if(layout.RowStyles[0].Height!=90)layout.RowStyles[0].Height=90;
                        int y1=1,y2=45,h=40;
                        int updateWidth=Math.Min(125,Math.Max(105,w/4));
                        int onlineWidth=108;
                        findPanel.SetBounds(0,y1,Math.Max(90,w-onlineWidth-updateWidth-gap*2),h);
                        onlineToggle.SetBounds(Math.Max(0,w-updateWidth-onlineWidth-gap),y1,onlineWidth,h);
                        reload.SetBounds(Math.Max(0,w-updateWidth),y1,updateWidth,h);
                        int listWidth=85,cardWidth=98,mapWidth=89,archiveWidth=94;
                        groupPanel.SetBounds(0,y2,Math.Max(100,w-listWidth-cardWidth-mapWidth-archiveWidth-gap*4),h);
                        archivedButton.SetBounds(Math.Max(0,w-listWidth-cardWidth-mapWidth-archiveWidth-gap*3),y2,archiveWidth,h);
                        list.SetBounds(Math.Max(0,w-listWidth-cardWidth-mapWidth-gap*2),y2,listWidth,h);
                        card.SetBounds(Math.Max(0,w-cardWidth-mapWidth-gap),y2,cardWidth,h);
                        map.SetBounds(Math.Max(0,w-mapWidth),y2,mapWidth,h);
                    }
                }
                finally{arranging=false;}
            };
            toolbar.SizeChanged+=(sender,e)=>arrange();
            var lists=new Panel{Dock=DockStyle.Fill,BackColor=Palette.Surface,
                Padding=new Padding(1),Margin=new Padding(0,0,0,0)};
            lists.Controls.Add(cards);lists.Controls.Add(grid);
            lists.Controls.Add(BuildMapEditor());
            layout.Controls.Add(lists,0,1);
            BuildGrid();
            cards.Dock=DockStyle.Fill;cards.BackColor=Palette.Surface;
            cards.AutoScroll=true;cards.WrapContents=true;cards.Padding=new Padding(7,6,4,5);
            cards.Resize+=(sender,e)=>{if(!listMode)RenderCards();};

            arrange();
        }

        // Faixa de comandos transversal à janela, fixa e compacta.
        // Fora do pageHost, portanto não reduz a largura disponível da tabela.
        void BuildCommandBar(TableLayoutPanel root)
        {
            var bottom=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,
                BackColor=Palette.Surface,Padding=new Padding(17,5,17,3),Margin=Padding.Empty};
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            bottom.RowStyles.Add(new RowStyle(SizeType.Absolute,23));
            bottom.RowStyles.Add(new RowStyle(SizeType.Absolute,44));
            bottom.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            bottom.RowStyles.Add(new RowStyle(SizeType.Absolute,44));
            root.Controls.Add(bottom,0,2);
            commandBarPanel=bottom;
            bottom.Paint+=(sender,e)=>{using(var line=new Pen(Palette.Border))
                e.Graphics.DrawLine(line,0,0,bottom.ClientSize.Width,0);};

            var bottomHead=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=1,
                BackColor=Palette.Surface,Margin=Padding.Empty};
            bottomHead.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            selectedDevice.Text="Nenhum computador selecionado";
            selectedDevice.Dock=DockStyle.Fill;selectedDevice.ForeColor=Palette.Text;
            selectedDevice.Font=new Font("Segoe UI Semibold",10f,FontStyle.Regular);
            selectedDevice.TextAlign=ContentAlignment.MiddleLeft;selectedDevice.AutoEllipsis=true;
            bottomHead.Controls.Add(selectedDevice,0,0);
            bottom.Controls.Add(bottomHead,0,0);

            var inputs=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,
                BackColor=Palette.Surface,Margin=Padding.Empty};
            inputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,66));
            inputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,34));
            bottom.Controls.Add(inputs,0,1);
            var siteInput=StackedInput("Site (URL)",siteQuick,"https://kahoot.com");
            siteInput.Margin=new Padding(0,0,13,0);inputs.Controls.Add(siteInput,0,0);
            var programInput=StackedInput("Programa",programQuick,"notepad.exe");
            programInput.Margin=Padding.Empty;inputs.Controls.Add(programInput,1,0);
            hints.SetToolTip(siteQuick,"Endereço enviado aos computadores selecionados");
            hints.SetToolTip(programQuick,"Executáveis permitidos: notepad.exe, calc.exe, mspaint.exe, winword.exe ou excel.exe");
            siteQuick.KeyDown+=(sender,e)=>{if(e.KeyCode==Keys.Enter){OpenTypedSite(SelectedPcs());e.SuppressKeyPress=true;}};
            programQuick.KeyDown+=(sender,e)=>{if(e.KeyCode==Keys.Enter){OpenTypedProgram(SelectedPcs());e.SuppressKeyPress=true;}};

            var actions=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=5,RowCount=1,
                BackColor=Palette.Surface,Margin=new Padding(0,7,0,0)};
            for(int i=0;i<5;i++)actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,20f));
            AddTile(actions,0,"Abrir Chrome","No computador","chrome",()=>ExecuteSelected("browserchrome",BrowserArgument("")));
            AddTile(actions,1,"Abrir site","Usar URL acima","globe",()=>OpenTypedSite(SelectedPcs()));
            AddTile(actions,2,"Comando CMD","Executar e ver retorno","terminal",()=>OpenCmdDialog(SelectedPcs()));
            AddTile(actions,3,"Enviar arquivos","Para Documentos do usuário","folder",()=>OpenSendDialog(SelectedPcs()));
            AddTile(actions,4,"Executar programa","Usar programa acima","play",()=>OpenTypedProgram(SelectedPcs()));
            bottom.Controls.Add(actions,0,2);

            // O atalho de Opções Chrome fica exclusivamente no menu lateral.
            // A barra inferior reserva espaço apenas para seleção e ações de energia.
            var buttons=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,
                BackColor=Palette.Surface,Margin=new Padding(0,2,0,0)};
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,520));
            selectionCount.TextAlign=ContentAlignment.MiddleLeft;
            selectionCount.ForeColor=Palette.Muted;selectionCount.Dock=DockStyle.Fill;
            selectionCount.AutoEllipsis=true;
            buttons.Controls.Add(selectionCount,0,0);
            var power=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,
                WrapContents=false,AutoScroll=false,BackColor=Palette.Surface,Margin=Padding.Empty};
            var stop=Button("Desligar",async(sender,e)=>await Execute("shutdown",""));
            stop.Width=85;stop.Height=30;stop.ForeColor=Palette.Red;stop.Margin=new Padding(4,3,0,3);
            var restart=Button("Reiniciar",async(sender,e)=>await Execute("restart",""));
            restart.Width=85;restart.Height=30;restart.Margin=new Padding(4,3,0,3);
            var closeApps=Button("Fechar programas",async(sender,e)=>await Execute("closeapps",""));
            closeApps.Width=148;closeApps.Height=30;closeApps.Margin=new Padding(4,3,0,3);
            screenLockButton=Button("Bloquear tela",async(sender,e)=>await ToggleSelectedScreenLock());
            screenLockButton.Width=155;screenLockButton.Height=30;screenLockButton.Margin=new Padding(4,3,0,3);
            hints.SetToolTip(screenLockButton,"Bloqueia ou libera tela, teclado e mouse somente dos computadores selecionados.");
            power.Controls.Add(stop);power.Controls.Add(restart);power.Controls.Add(closeApps);power.Controls.Add(screenLockButton);
            buttons.Controls.Add(power,1,0);bottom.Controls.Add(buttons,0,3);
        }
        TableLayoutPanel StackedInput(string label,TextBox box,string example)
        {
            var shell=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,BackColor=Palette.Surface};
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute,18));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            shell.Controls.Add(new Label{Text=label,Dock=DockStyle.Fill,ForeColor=Palette.Muted,
                Font=new Font("Segoe UI",8.5f,FontStyle.Bold),TextAlign=ContentAlignment.MiddleLeft},0,0);
            box.Dock=DockStyle.Fill;box.BorderStyle=BorderStyle.FixedSingle;box.BackColor=Palette.Raised;
            box.ForeColor=Palette.Text;box.Font=new Font("Segoe UI",10f);
            box.AccessibleName=label;box.AccessibleDescription="Exemplo: "+example;
            box.Margin=new Padding(0,1,0,0);
            shell.Controls.Add(box,0,1);
            return shell;
        }
        void AddTile(TableLayoutPanel host,int column,string title,string subtitle,string icon,Action run,bool available=true)
        {
            var tile=new TileButton(title,subtitle,icon){Dock=DockStyle.Fill,Margin=new Padding(3,0,3,4),Available=available};
            tile.Click+=(s,e)=>{if(available)run();};
            hints.SetToolTip(tile,available?subtitle:"Comando ainda não implementado no Cliente atual");
            host.Controls.Add(tile,column,0);
        }
        void BuildGrid()
        {
            grid.Dock=DockStyle.Fill;grid.BorderStyle=BorderStyle.None;grid.BackgroundColor=Palette.Surface;
            grid.GridColor=Palette.Border;grid.EnableHeadersVisualStyles=false;grid.AllowUserToAddRows=false;
            grid.AllowUserToDeleteRows=false;grid.AllowUserToResizeRows=false;
            grid.MultiSelect=false;grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
            grid.ReadOnly=true;grid.RowHeadersVisible=false;grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.None;
            grid.ColumnHeadersHeight=40;grid.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.RowTemplate.Height=39;grid.DefaultCellStyle.BackColor=Palette.Surface;grid.DefaultCellStyle.ForeColor=Palette.Text;
            grid.DefaultCellStyle.SelectionBackColor=Palette.Selection;grid.DefaultCellStyle.SelectionForeColor=Palette.Text;
            grid.DefaultCellStyle.Font=new Font("Segoe UI",9.2f);grid.DefaultCellStyle.Padding=new Padding(5,1,5,1);
            grid.ColumnHeadersDefaultCellStyle.BackColor=Palette.Raised;grid.ColumnHeadersDefaultCellStyle.ForeColor=Palette.Muted;
            grid.ColumnHeadersDefaultCellStyle.Font=new Font("Segoe UI Semibold",9.2f,FontStyle.Regular);
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor=Palette.Raised;
            grid.ColumnHeadersDefaultCellStyle.Padding=new Padding(6,2,4,2);
            grid.BorderStyle=BorderStyle.None;
            grid.AlternatingRowsDefaultCellStyle.BackColor=Palette.Stripe;
            grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
            grid.AdvancedCellBorderStyle.Left=DataGridViewAdvancedCellBorderStyle.None;
            grid.AdvancedCellBorderStyle.Right=DataGridViewAdvancedCellBorderStyle.None;
            grid.AdvancedCellBorderStyle.Top=DataGridViewAdvancedCellBorderStyle.None;
            grid.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.None;
            grid.Columns.Add(new DataGridViewTextBoxColumn{Name="mark",HeaderText="",Width=47,SortMode=DataGridViewColumnSortMode.NotSortable});
            grid.Columns["mark"].HeaderCell.ToolTipText="Selecionar ou desmarcar todos os computadores visíveis";
            grid.Columns.Add(new DataGridViewTextBoxColumn{Name="name",HeaderText="Nome",MinimumWidth=110,AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill,FillWeight=28,SortMode=DataGridViewColumnSortMode.Programmatic});
            grid.Columns.Add(new DataGridViewTextBoxColumn{Name="state",HeaderText="Status",Width=126,SortMode=DataGridViewColumnSortMode.Programmatic});
            grid.Columns.Add(new DataGridViewTextBoxColumn{Name="address",HeaderText="IP",Width=132,SortMode=DataGridViewColumnSortMode.Programmatic});
            grid.Columns.Add(new DataGridViewTextBoxColumn{Name="team",HeaderText="Grupo",MinimumWidth=90,AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill,FillWeight=21,SortMode=DataGridViewColumnSortMode.Programmatic});
            grid.Columns.Add(new DataGridViewTextBoxColumn{Name="user",HeaderText="Usuário",Width=135,SortMode=DataGridViewColumnSortMode.Programmatic,ToolTipText="Usuário da sessão conectada ao Cliente"});
            grid.Columns.Add(new DataGridViewTextBoxColumn{Name="chrome",HeaderText="Chrome",Width=102,SortMode=DataGridViewColumnSortMode.NotSortable});
            grid.Columns.Add(new DataGridViewTextBoxColumn{Name="site",HeaderText="Site",Width=72,SortMode=DataGridViewColumnSortMode.NotSortable});
            grid.Columns.Add(new DataGridViewTextBoxColumn{Name="cmd",HeaderText="CMD",Width=72,SortMode=DataGridViewColumnSortMode.NotSortable});
            grid.Columns.Add(new DataGridViewTextBoxColumn{Name="files",HeaderText="Arquivos",Width=92,SortMode=DataGridViewColumnSortMode.NotSortable});
            grid.Columns.Add(new DataGridViewTextBoxColumn{Name="more",HeaderText="",Width=52,SortMode=DataGridViewColumnSortMode.NotSortable});
            UpdateSortGlyph();
            grid.CellPainting+=PaintGridCell;
            grid.ColumnHeaderMouseClick+=(s,e)=>
            {
                if(e.ColumnIndex<0)return;
                string column=grid.Columns[e.ColumnIndex].Name;
                if(column=="mark")SelectAllVisible();
                else if(IsSortableColumn(column))SortByColumn(column);
            };
            grid.CellClick+=(s,e)=>{
                if(e.RowIndex<0||e.ColumnIndex<0||e.RowIndex>=grid.Rows.Count)return;
                string address=grid.Rows[e.RowIndex].Tag as string;
                PcInfo pc;if(address==null||!devices.TryGetValue(address,out pc))return;
                string col=grid.Columns[e.ColumnIndex].Name;
                if(col=="chrome")RunSingle(pc,"browserchrome",BrowserArgument(""));
                else if(col=="site")OpenTypedSite(new[]{pc});
                else if(col=="cmd")OpenCmdDialog(new[]{pc});
                else if(col=="files")OpenSendDialog(new[]{pc});
                else if(col=="more")ShowPcMenu(pc,grid,e.RowIndex,e.ColumnIndex);
                else TogglePc(address);
            };
            grid.ScrollBars=ScrollBars.Both;
        }
        void PaintGridCell(object sender,DataGridViewCellPaintingEventArgs e)
        {
            if(e.RowIndex==-1&&e.ColumnIndex==grid.Columns["mark"].Index)
            {
                e.Paint(e.CellBounds,DataGridViewPaintParts.Background|DataGridViewPaintParts.Border);
                var visible=VisiblePcs().Select(x=>x.IP).ToArray();
                bool all=visible.Length>0&&visible.All(x=>selectedIps.Contains(x));
                bool some=visible.Any(x=>selectedIps.Contains(x));
                var rect=new Rectangle(e.CellBounds.Left+(e.CellBounds.Width-17)/2,
                    e.CellBounds.Top+(e.CellBounds.Height-17)/2,17,17);
                using(var pen=new Pen(all||some?Palette.Accent:Palette.Muted,1.5f))e.Graphics.DrawRectangle(pen,rect);
                if(all)using(var pen=new Pen(Palette.Accent,2f))
                {e.Graphics.DrawLine(pen,rect.Left+3,rect.Top+9,rect.Left+7,rect.Top+13);
                 e.Graphics.DrawLine(pen,rect.Left+7,rect.Top+13,rect.Right-3,rect.Top+4);}
                else if(some)using(var pen=new Pen(Palette.Accent,2f))
                    e.Graphics.DrawLine(pen,rect.Left+4,rect.Top+8,rect.Right-4,rect.Top+8);
                e.Handled=true;return;
            }
            if(e.RowIndex<0||e.ColumnIndex<0)return;
            string name=grid.Columns[e.ColumnIndex].Name;
            if(name!="mark"&&name!="name"&&name!="state"&&name!="chrome"&&name!="site"&&name!="cmd"&&name!="files"&&name!="more")return;
            var row=grid.Rows[e.RowIndex];string addr=row.Tag as string;PcInfo pc;
            if(addr==null||!devices.TryGetValue(addr,out pc))return;
            e.PaintBackground(e.ClipBounds,true);
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            var r=e.CellBounds;
            if(name=="mark")
            {
                var chk=new Rectangle(r.Left+(r.Width-17)/2,r.Top+(r.Height-17)/2,17,17);
                using(var p=new Pen(selectedIps.Contains(addr)?Palette.Accent:Palette.Muted,1.4f))g.DrawRectangle(p,chk);
                if(selectedIps.Contains(addr))using(var p=new Pen(Palette.Accent,2)){g.DrawLine(p,chk.Left+3,chk.Top+9,chk.Left+7,chk.Top+13);g.DrawLine(p,chk.Left+7,chk.Top+13,chk.Right-3,chk.Top+4);}
            }
            else if(name=="name")
            {
                GraphicsUi.Icon(g,"computer",new Rectangle(r.X+12,r.Y+(r.Height-19)/2,19,19),pc.Online?Palette.Green:Palette.Muted);
                TextRenderer.DrawText(g,pc.DisplayName,grid.DefaultCellStyle.Font,
                    new Rectangle(r.X+38,r.Y,r.Width-43,r.Height),Palette.Text,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
            }
            else if(name=="state")
            {
                using(var b=new SolidBrush(ClockStatusColor(pc)))g.FillEllipse(b,r.Left+13,r.Top+(r.Height-9)/2,9,9);
                TextRenderer.DrawText(g,ClockStatusText(pc),grid.DefaultCellStyle.Font,
                    new Rectangle(r.X+26,r.Y,r.Width-29,r.Height),ClockStatusColor(pc),
                    TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
            }
            else
            {
                var disabled=false;
                var rr=new Rectangle(r.X+3,r.Y+5,r.Width-6,r.Height-10);
                using(var path=GraphicsUi.Round(rr,7))using(var fill=new SolidBrush(Palette.Raised))using(var line=new Pen(Palette.Border,0.8f))
                {g.FillPath(fill,path);g.DrawPath(line,path);}
                string icon=name=="chrome"?"chrome":name=="site"?"globe":name=="cmd"?"terminal":name=="files"?"folder":"dots";
                GraphicsUi.Icon(g,icon,new Rectangle(rr.X+8,rr.Y+(rr.Height-17)/2,17,17),disabled?Palette.Muted:Palette.Accent);
                string title=name=="chrome"?"Chrome":name=="site"?"Site":name=="cmd"?"CMD":name=="files"?"Arquivo":"";
                if(title.Length>0)TextRenderer.DrawText(g,title,grid.DefaultCellStyle.Font,new Rectangle(rr.X+30,rr.Y+1,rr.Width-31,rr.Height),
                    disabled?Palette.Muted:Palette.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
            }
            e.Handled=true;
        }
        void TogglePc(string address)
        {
            if(!selectedIps.Add(address))selectedIps.Remove(address);
            RenderSelection();grid.Invalidate();
        }
        void SelectAllVisible()
        {
            var visible=VisiblePcs().Select(x=>x.IP).ToArray();
            bool all=visible.Length>0&&visible.All(x=>selectedIps.Contains(x));
            foreach(var addr in visible){if(all)selectedIps.Remove(addr);else selectedIps.Add(addr);}
            RenderSelection();Render();
        }
        static bool IsSortableColumn(string column)
        {
            return column=="name"||column=="state"||column=="address"||
                column=="team"||column=="user";
        }
        void LoadSortSettings()
        {
            try
            {
                if(!File.Exists(sortSettingsPath))return;
                var options=File.ReadAllText(sortSettingsPath).Trim().Split('|');
                if(options.Length==2&&IsSortableColumn(options[0])&&
                    (options[1]=="asc"||options[1]=="desc"))
                {
                    sortColumn=options[0];sortAscending=options[1]=="asc";
                }
            }
            catch { /* Preferências antigas/corrompidas não devem impedir a abertura. */ }
        }
        void SaveSortSettings()
        {
            try { File.WriteAllText(sortSettingsPath,sortColumn+"|"+(sortAscending?"asc":"desc")); }
            catch { /* Falha de gravação não interfere nos comandos ou na ordenação atual. */ }
        }
        void SortByColumn(string column)
        {
            if(!IsSortableColumn(column))return;
            if(sortColumn==column)sortAscending=!sortAscending;
            else
            {
                sortColumn=column;
                sortAscending=column!="state"; // Ao escolher Status, online primeiro.
            }
            SaveSortSettings();
            UpdateSortGlyph();
            Render();
        }
        void UpdateSortGlyph()
        {
            foreach(DataGridViewColumn column in grid.Columns)
            {
                if(column.SortMode!=DataGridViewColumnSortMode.Programmatic)continue;
                column.HeaderCell.SortGlyphDirection=column.Name==sortColumn
                    ?(sortAscending?SortOrder.Ascending:SortOrder.Descending):SortOrder.None;
                column.HeaderCell.ToolTipText="Clique para ordenar; clique novamente para inverter";
            }
        }
        static int CompareIp(string first,string second)
        {
            IPAddress a,b;
            if(IPAddress.TryParse(first??"",out a)&&IPAddress.TryParse(second??"",out b))
            {
                byte[] aa=a.GetAddressBytes(), bb=b.GetAddressBytes();
                // Endereços IPv4 e IPv6 nunca são tratados como texto alfabético.
                int length=aa.Length.CompareTo(bb.Length);
                if(length!=0)return length;
                for(int i=0;i<aa.Length;i++)
                {
                    int comparison=aa[i].CompareTo(bb[i]);
                    if(comparison!=0)return comparison;
                }
                return 0;
            }
            return StringComparer.OrdinalIgnoreCase.Compare(first??"",second??"");
        }
        // Ordenação natural: PC2 vem antes de PC10, com ou sem zeros à esquerda.
        static int CompareNatural(string first,string second)
        {
            first=first??"";second=second??"";
            int a=0,b=0;
            while(a<first.Length&&b<second.Length)
            {
                if(char.IsDigit(first[a])&&char.IsDigit(second[b]))
                {
                    int startA=a,startB=b;
                    while(a<first.Length&&char.IsDigit(first[a]))a++;
                    while(b<second.Length&&char.IsDigit(second[b]))b++;
                    int meaningfulA=startA,meaningfulB=startB;
                    while(meaningfulA<a&&first[meaningfulA]=='0')meaningfulA++;
                    while(meaningfulB<b&&second[meaningfulB]=='0')meaningfulB++;
                    int numberLengthA=a-meaningfulA,numberLengthB=b-meaningfulB;
                    int size=numberLengthA.CompareTo(numberLengthB);
                    if(size!=0)return size;
                    for(int i=0;i<numberLengthA;i++)
                    {
                        int c=first[meaningfulA+i].CompareTo(second[meaningfulB+i]);
                        if(c!=0)return c;
                    }
                    // Em números iguais, usar menos zeros à esquerda como desempate.
                    int length=(a-startA).CompareTo(b-startB);
                    if(length!=0)return length;
                }
                else
                {
                    int c=char.ToUpperInvariant(first[a]).CompareTo(char.ToUpperInvariant(second[b]));
                    if(c!=0)return c;
                    a++;b++;
                }
            }
            return (first.Length-a).CompareTo(second.Length-b);
        }
        int CompareVisiblePcs(PcInfo left,PcInfo right)
        {
            int comparison=0;
            switch(sortColumn)
            {
                case "name": comparison=CompareNatural(left.DisplayName,right.DisplayName);break;
                case "state": comparison=left.Online.CompareTo(right.Online);break;
                case "address": comparison=CompareIp(left.IP,right.IP);break;
                case "team": comparison=StringComparer.CurrentCultureIgnoreCase.Compare(left.Group??"",right.Group??"");break;
                case "user":
                    string userA=left.Online?left.UserName:"",userB=right.Online?right.UserName:"";
                    bool missingA=string.IsNullOrWhiteSpace(userA),missingB=string.IsNullOrWhiteSpace(userB);
                    // Usuários indisponíveis sempre ficam por último, nas duas direções.
                    if(missingA!=missingB)return missingA?1:-1;
                    comparison=StringComparer.CurrentCultureIgnoreCase.Compare(userA??"",userB??"");break;
            }
            if(comparison!=0)return sortAscending?comparison:-comparison;
            // Desempate estável para as atualizações a cada 30 segundos.
            comparison=CompareNatural(left.DisplayName,right.DisplayName);
            return comparison!=0?comparison:CompareIp(left.IP,right.IP);
        }
        IEnumerable<PcInfo> VisiblePcs()
        {
            var f=filter.SelectedItem as string??"Todos";
            var term=searchHint?"":search.Text.Trim();
            var visible=devices.Values.Where(x=>(f=="Todos"||x.Group==f)&&
                (!onlyOnline||x.Online)&&
                (term.Length==0||x.DisplayName.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0||
                 (x.Name??"").IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0||
                 (x.UserName??"").IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0||x.IP.Contains(term)))
                .ToArray();
            Array.Sort(visible,CompareVisiblePcs);
            return visible;
        }
        void UpdateMapPresentation()
        {
            if(rootLayout==null||bodyLayout==null)return;
            if(!mapMode)
            {
                if(mapFullscreen)mapFullscreen=false;
                if(mainHeader!=null)mainHeader.Visible=true;
                if(headerSubtitle!=null)headerSubtitle.Visible=true;
                if(headerTitle!=null){headerTitle.Location=new Point(88,15);headerTitle.Font=new Font("Segoe UI Semibold",18f,FontStyle.Regular);}
                if(headerActions!=null){headerActions.Width=Math.Max(300,Math.Min(640,ClientSize.Width-390));headerActions.Padding=new Padding(0,16,10,0);headerActions.AutoScroll=false;}
                if(headerConfig!=null){headerConfig.Width=142;headerConfig.Height=46;}
                if(headerStats!=null)foreach(Control stat in headerStats)stat.Visible=true;
                if(mainFooter!=null)mainFooter.Visible=true;
                if(commandBarPanel!=null)commandBarPanel.Visible=true;
                if(bodyLayout.Controls.Count>0)bodyLayout.Controls[0].Visible=true;
                if(bodyLayout.Controls.Count>0)
                    foreach(Control child in bodyLayout.Controls[0].Controls)
                        if(child is Label&&child.Dock==DockStyle.Bottom)child.Visible=true;
                if(navEntries!=null)
                {
                    foreach(Control c in navEntries.Controls)
                    {
                        var item=c as NavEntry;if(item==null)continue;
                        item.Compact=layoutModel=="compact";item.Width=item.Compact?42:207;item.Height=item.Compact?42:48;
                        item.Margin=item.Compact?new Padding(0,1,0,2):new Padding(0,1,0,2);
                        hints.SetToolTip(item,item.Compact?item.Text:string.Empty);
                    }
                    navEntries.Padding=layoutModel=="compact"?new Padding(5,7,5,3):new Padding(0,15,0,0);
                }
                if(adaptLayoutAction!=null)adaptLayoutAction();
                return;
            }
            if(mainHeader!=null)mainHeader.Visible=!mapFullscreen;
            if(mainFooter!=null)mainFooter.Visible=!mapFullscreen;
            if(commandBarPanel!=null)commandBarPanel.Visible=false;
            int commandRow=layoutModel=="command"?1:2;
            rootLayout.RowStyles[0].Height=mapFullscreen?0:48;
            rootLayout.RowStyles[commandRow].Height=0;
            rootLayout.RowStyles[3].Height=mapFullscreen?0:30;
            if(bodyLayout.ColumnCount==2)bodyLayout.ColumnStyles[0].Width=mapFullscreen?0:62;
            if(bodyLayout.RowCount==2)bodyLayout.RowStyles[0].Height=0;
            if(bodyLayout.Controls.Count>0)bodyLayout.Controls[0].Visible=!mapFullscreen&&bodyLayout.RowCount!=2;
            if(mapFullscreen&&bodyLayout.Controls.Count>0)bodyLayout.Controls[0].Visible=false;
            if(bodyLayout.Controls.Count>0)
                foreach(Control child in bodyLayout.Controls[0].Controls)
                    if(child is Label&&child.Dock==DockStyle.Bottom)child.Visible=false;
            if(navEntries!=null)
            {
                foreach(Control c in navEntries.Controls)
                {
                    var item=c as NavEntry;if(item==null)continue;
                    item.Compact=true;item.Width=42;item.Height=42;item.Margin=new Padding(0,1,0,2);
                    hints.SetToolTip(item,item.Text);
                }
                navEntries.Padding=new Padding(5,7,5,3);
            }
            if(adaptLayoutAction!=null)adaptLayoutAction();
        }
        void ToggleMapFullscreen()
        {
            if(!mapMode)return;
            mapFullscreen=!mapFullscreen;
            UpdateMapPresentation();
            if(mapSurface!=null){mapSurface.Focus();mapSurface.Invalidate();}
        }

        void Render()
        {
            if(grid.Columns.Count==0)return;
            grid.Visible=!mapMode&&listMode;
            cards.Visible=!mapMode&&!listMode;
            if(mapEditor!=null)mapEditor.Visible=mapMode;
            UpdateMapPresentation();
            var lb=listButton as ToolbarButton;var cb=cardButton as ToolbarButton;
            var mb=mapButton as ToolbarButton;var onlineControl=onlineFilterButton as ToolbarButton;
            if(onlineControl!=null){onlineControl.Selected=onlyOnline;onlineControl.Invalidate();}
            if(lb!=null){lb.Selected=!mapMode&&listMode;lb.Invalidate();}
            if(cb!=null){cb.Selected=!mapMode&&!listMode;cb.Invalidate();}
            if(mb!=null){mb.Selected=mapMode;mb.Invalidate();}
            if(!mapMode&&listMode)
            {
                grid.SuspendLayout();grid.Rows.Clear();
                foreach(var pc in VisiblePcs())
                {
                    int n=grid.Rows.Add("",pc.DisplayName,ClockStatusText(pc),pc.IP,
                        pc.Group??"Laboratório",pc.Online&&!string.IsNullOrWhiteSpace(pc.UserName)?pc.UserName:"—","Chrome","Site","CMD","Arquivos","...");
                    grid.Rows[n].Tag=pc.IP;
                    grid.Rows[n].Cells["state"].ToolTipText=ClockStatusHint(pc);
                    grid.Rows[n].Cells["user"].ToolTipText=pc.Online&&!string.IsNullOrWhiteSpace(pc.UserName)?pc.UserName:"Usuário não disponível";
                    if(n%2==1)grid.Rows[n].DefaultCellStyle.BackColor=Palette.Stripe;
                }
                grid.ClearSelection();grid.ResumeLayout();
            }
            else if(!mapMode)RenderCards();
            else {UpdateMapDetails();if(mapSurface!=null)mapSurface.Invalidate();}
            RenderSelection();grid.Invalidate();
        }
        // Cards de inventário: sem botões de ação grandes, com seleção e menu.
        // Fluxo com rolagem; 40+ PCs não forçam aumento da altura da tela.
        void RenderCards()
        {
            if(listMode||renderingCards)return;
            renderingCards=true;
            cards.SuspendLayout();cards.Controls.Clear();
            int available=Math.Max(220,cards.ClientSize.Width-24);
            int columns=Math.Max(1,available/224);
            int width=Math.Max(190,(available-8*columns-12)/columns);
            foreach(var pc in VisiblePcs())
            {
                var tile=new Panel{Width=width,Height=94,BackColor=Palette.Raised,Margin=new Padding(4),Cursor=Cursors.Hand};
                tile.Paint+=(sender,e)=>
                {
                    e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
                    bool chosen=selectedIps.Contains(pc.IP);
                    using(var shape=GraphicsUi.Round(new Rectangle(1,1,Math.Max(2,tile.Width-3),Math.Max(2,tile.Height-3)),8))
                    using(var brush=new SolidBrush(chosen?Color.FromArgb(36,50,61):Palette.Raised))
                    using(var pen=new Pen(chosen?Palette.Accent:Palette.Border,1f))
                    {e.Graphics.FillPath(brush,shape);e.Graphics.DrawPath(pen,shape);}
                    GraphicsUi.Icon(e.Graphics,"computer",new Rectangle(11,13,21,21),pc.Online?Palette.Green:Palette.Muted);
                };
                var name=new Label{Text=pc.DisplayName,Left=38,Top=10,Width=Math.Max(60,width-94),Height=25,
                    ForeColor=Palette.Text,Font=new Font("Segoe UI",9.5f,FontStyle.Bold),
                    TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,BackColor=Color.Transparent};
                tile.Controls.Add(name);
                var check=new SelectionBadge{Left=width-28,Top=13,Active=selectedIps.Contains(pc.IP)};check.BackColor=selectedIps.Contains(pc.IP)?Color.FromArgb(36,50,61):Palette.Raised;
                tile.Controls.Add(check);
                var online=new Label{Text="● "+ClockStatusText(pc)+"  ·  "+pc.IP,
                    Left=12,Top=41,Width=Math.Max(75,width-24),Height=20,
                    ForeColor=ClockStatusColor(pc),AutoEllipsis=true};
                tile.Controls.Add(online);
                hints.SetToolTip(online,ClockStatusHint(pc));
                var team=new Label{Text=(pc.Group??"Laboratório")+(pc.Online&&!string.IsNullOrWhiteSpace(pc.UserName)?"  ·  "+pc.UserName:""),Left=12,Top=68,
                    Width=Math.Max(60,width-57),Height=20,ForeColor=Palette.Muted,AutoEllipsis=true};
                tile.Controls.Add(team);
                hints.SetToolTip(team,(pc.Group??"Laboratório")+(pc.Online&&!string.IsNullOrWhiteSpace(pc.UserName)?" — Usuário: "+pc.UserName:""));
                var more=new ToolbarButton("","dots"){Left=width-38,Top=64,Width=30,Height=25};
                more.Click+=(sender,e)=>ShowPcMenu(pc,moreMenuAnchor:more);
                hints.SetToolTip(more,"Mais ações / editar computador");
                tile.Controls.Add(more);
                EventHandler sync=(sender,e)=>
                {
                    if(check.Active)selectedIps.Add(pc.IP);else selectedIps.Remove(pc.IP);
                    check.BackColor=check.Active?Color.FromArgb(36,50,61):Palette.Raised;
                    RenderSelection();tile.Invalidate();check.Invalidate();
                };
                check.Click+=(sender,e)=>{check.Active=!check.Active;sync(sender,e);};
                EventHandler toggle=(sender,e)=>{check.Active=!check.Active;sync(sender,e);};
                tile.Click+=toggle;name.Click+=toggle;online.Click+=toggle;team.Click+=toggle;
                cards.Controls.Add(tile);
            }
            cards.ResumeLayout();renderingCards=false;
        }
        void RenderSelection()
        {
            // PCs offline que já estavam selecionados são preservados, mas não
            // recebem comandos enquanto o filtro “Só online” estiver ativo.
            var targets=SelectedPcs();
            int count=targets.Length;
            int hidden=selectedIps.Count(x=>devices.ContainsKey(x))-count;
            string hiddenNote=hidden>0?"  ("+hidden+" oculto(s) fora das ações)":"";
            selectionCount.Text=count+" computador(es) selecionado(s)"+hiddenNote;
            if(count==1)
            {
                PcInfo pc=targets[0];
                selectedDevice.Text=pc.DisplayName+"    "+pc.IP+"    ● "+ClockStatusText(pc);
            }
            else selectedDevice.Text=count==0?"Nenhum computador selecionado":count+" computadores selecionados";
            UpdateStatusText();UpdateScreenLockButton();
        }
        void UpdateScreenLockButton()
        {
            if(screenLockButton==null)return;
            var targets=SelectedPcs();
            bool allLocked=targets.Length>0&&targets.All(x=>x.ScreenLocked);
            screenLockButton.Text=allLocked?"Desbloquear tela":"Bloquear tela";
            screenLockButton.Enabled=targets.Length>0;
        }
        async Task ToggleSelectedScreenLock()
        {
            var targets=SelectedPcs();
            if(targets.Length==0){ShowWarningDialog("Selecione os computadores que deseja bloquear ou liberar.");return;}
            bool unlock=targets.All(x=>x.ScreenLocked);
            string action=unlock?"unlockscreen":"lockscreen";
            string verb=unlock?"liberar":"bloquear";
            if(!ConfirmDialog("Deseja "+verb+" tela, teclado e mouse de "+targets.Length+" computador(es) selecionado(s)?"+(unlock?"":"\n\nO Windows mantém Ctrl+Alt+Del disponível e o Cliente possui liberação automática de segurança após 60 minutos."),"Controle dos computadores"))return;
            await ExecuteOn(targets,action,"");
        }
        void UpdateStatusText()
        {
            int online=devices.Values.Count(x=>x.Online);int count=SelectedPcs().Length;
            onlineTotal.Text=online.ToString();offlineTotal.Text=(devices.Count-online).ToString();devicesTotal.Text=devices.Count.ToString();
            int wrongClocks=devices.Values.Count(x=>x.ClockIssue);
            status.Text=count+" selecionado(s)      •      "+online+" online      •      "+(devices.Count-online)+" indisponíveis"+
                (wrongClocks>0?"      •      "+wrongClocks+" com horário incorreto":"")+
                "      •      "+devices.Count+" cadastrados"+
                (onlyOnline&&!mapMode?"      •      Filtro: somente online":"")+
                "      •      Atualização a cada 30 s";
        }
        PcInfo[] SelectedPcs()
        {
            return selectedIps.Where(x=>devices.ContainsKey(x))
                .Select(x=>devices[x]).Where(pc=>!onlyOnline||mapMode||pc.Online).ToArray();
        }
        void ShowInfoDialog(string message,string title="LabComandos"){AppDialog.Show(this,title,message,MessageBoxButtons.OK,false,"info");}
        void ShowWarningDialog(string message,string title="LabComandos"){AppDialog.Show(this,title,message,MessageBoxButtons.OK,false,"warning");}
        void ShowErrorDialog(string message,string title="LabComandos"){AppDialog.Show(this,title,message,MessageBoxButtons.OK,true,"error");}
        void ShowResultsDialog(string message,string title="Resultados"){AppDialog.Show(this,title,message,MessageBoxButtons.OK,true,"logs");}
        bool ConfirmDialog(string message,string title="Confirmação"){return AppDialog.Show(this,title,message,MessageBoxButtons.YesNo,false,"power")==DialogResult.Yes;}
        async void RunSingle(PcInfo pc,string command,string argument){await ExecuteOn(new[]{pc},command,argument);}
        async void ExecuteSelected(string command,string argument){await Execute(command,argument);}
        void ShowPcMenu(PcInfo pc,DataGridView owner=null,int rowIndex=-1,int columnIndex=-1,Control moreMenuAnchor=null)
        {
            var menu=new ContextMenuStrip{BackColor=Palette.Raised,ForeColor=Palette.Text,ShowImageMargin=false};
            menu.Items.Add("Selecionar / desmarcar",null,(s,e)=>TogglePc(pc.IP));
            menu.Items.Add("Diagnóstico e sincronização de horário...",null,(s,e)=>OpenTimeSyncHelp(pc));
            menu.Items.Add("Abrir Chrome",null,async(s,e)=>await ExecuteOn(new[]{pc},"browserchrome",BrowserArgument("")));
            menu.Items.Add("Abrir site (URL informada)",null,(s,e)=>OpenTypedSite(new[]{pc}));
            menu.Items.Add("Executar programa (campo informado)",null,(s,e)=>OpenTypedProgram(new[]{pc}));
            menu.Items.Add("Comando CMD...",null,(s,e)=>OpenCmdDialog(new[]{pc}));
            menu.Items.Add("Enviar arquivos...",null,(s,e)=>OpenSendDialog(new[]{pc}));
            menu.Items.Add("Atualizar Cliente...",null,(s,e)=>OpenClientUpdateDialog(new[]{pc}));
            menu.Items.Add("Ver UUID / identidade...",null,(s,e)=>ShowPcIdentityDialog(pc));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Renomear / alterar grupo",null,(s,e)=>EditPc(pc));
            menu.Items.Add("Reiniciar",null,async(s,e)=>await ExecuteOn(new[]{pc},"restart",""));
            menu.Items.Add("Desligar",null,async(s,e)=>await ExecuteOn(new[]{pc},"shutdown",""));
            if(moreMenuAnchor!=null)menu.Show(moreMenuAnchor,new Point(moreMenuAnchor.Width-20,Math.Min(145,moreMenuAnchor.Height)));
            else if(owner!=null&&rowIndex>=0)
            {
                var r=owner.GetCellDisplayRectangle(columnIndex,rowIndex,true);
                menu.Show(owner,new Point(r.Right,r.Bottom));
            }
        }
        void ShowPcIdentityDialog(PcInfo pc)
        {
            if(pc==null)return;
            bool hasId=!string.IsNullOrWhiteSpace(pc.ClientId);
            string identity=hasId?pc.ClientId.Trim():"UUID ainda não recebido pelo Master";
            using(var dialog=new Form{Text="Identidade do computador",ClientSize=new Size(650,270),
                StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,
                MaximizeBox=false,MinimizeBox=false,BackColor=Palette.Surface,ForeColor=Palette.Text})
            {
                ModernTitleBar.Attach(dialog);
                dialog.Controls.Add(new Label{Text=pc.DisplayName,Left=24,Top=24,Width=580,Height=28,
                    Font=new Font("Segoe UI Semibold",12f),ForeColor=Palette.Text,BackColor=Palette.Surface});
                dialog.Controls.Add(new Label{Text="Endereço IP",Left=26,Top=70,Width=105,Height=24,
                    ForeColor=Palette.Muted,BackColor=Palette.Surface});
                dialog.Controls.Add(new Label{Text=pc.IP??"—",Left=135,Top=70,Width=470,Height=24,
                    ForeColor=Palette.Text,BackColor=Palette.Surface});
                dialog.Controls.Add(new Label{Text="UUID persistente",Left=26,Top=105,Width=150,Height=24,
                    ForeColor=Palette.Muted,BackColor=Palette.Surface});
                var value=new TextBox{Text=identity,Left=26,Top=132,Width=578,Height=32,
                    ReadOnly=true,BorderStyle=BorderStyle.FixedSingle,BackColor=Palette.Raised,
                    ForeColor=hasId?Palette.Text:Palette.Warning,Font=new Font("Consolas",9.5f)};
                dialog.Controls.Add(value);
                string help=hasId?"Este identificador é recebido do Cliente e permanece o mesmo quando o IP muda.":
                    "O Master ainda não recebeu um UUID deste computador. Confirme se o Cliente 1.13.72 está instalado e online; depois atualize a lista.";
                dialog.Controls.Add(new Label{Text=help,Left=26,Top=174,Width=578,Height=38,
                    ForeColor=Palette.Muted,BackColor=Palette.Surface,AutoEllipsis=true});
                var copy=Button("Copiar UUID",null,true);
                copy.Click+=(sender,e)=>
                {
                    try{Clipboard.SetText(pc.ClientId.Trim());copy.Text="UUID copiado";}
                    catch{copy.Text="Falha ao copiar";}
                };
                copy.Left=365;copy.Top=222;copy.Width=132;copy.Enabled=hasId;
                var close=Button("Fechar",(sender,e)=>dialog.Close());close.Left=505;close.Top=222;close.Width=99;
                dialog.Controls.Add(copy);dialog.Controls.Add(close);
                dialog.AcceptButton=close;dialog.CancelButton=close;
                dialog.ShowDialog(this);
            }
        }
        void EditPc(PcInfo pc)
        {
            string a=pc.Alias??"",g=pc.Group??"Laboratório";
            using(var dialog=new Form{Text="Editar computador",Size=new Size(445,270),StartPosition=FormStartPosition.CenterParent,
                FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Palette.Surface,ForeColor=Palette.Text})
            {
                var title=Label("Nome exibido",180);title.Location=new Point(22,25);dialog.Controls.Add(title);
                var editAlias=Field(new TextBox{Text=a},355);editAlias.Location=new Point(24,52);dialog.Controls.Add(editAlias);
                var groupLabel=Label("Grupo",180);groupLabel.Location=new Point(22,96);dialog.Controls.Add(groupLabel);
                var editGroup=Field(new TextBox{Text=g},355);editGroup.Location=new Point(24,123);dialog.Controls.Add(editGroup);
                var save=Button("Salvar",(s,e)=>{pc.Alias=editAlias.Text.Trim();pc.Group=string.IsNullOrWhiteSpace(editGroup.Text)?"Sem grupo":editGroup.Text.Trim();SaveDevices();UpdateFilters();Render();dialog.DialogResult=DialogResult.OK;dialog.Close();},true);
                save.Location=new Point(250,177);dialog.Controls.Add(save);
                var cancel=Button("Cancelar",(s,e)=>dialog.Close());cancel.Location=new Point(127,177);dialog.Controls.Add(cancel);
                dialog.AcceptButton=save;dialog.CancelButton=cancel;dialog.ShowDialog(this);
            }
        }
        // Mantém último site usado e permite URLs como "kahoot.com" sem exigir prefixo.
        void SaveLastSite()
        {
            try{if(!string.IsNullOrWhiteSpace(siteQuick.Text))File.WriteAllText(lastSitePath,siteQuick.Text.Trim());}catch{}
        }
        bool TrySiteUrl(string raw,out Uri uri)
        {
            uri=null;
            string site=(raw??"").Trim();
            if(site.Length==0||site.Any(char.IsWhiteSpace))return false;
            if(!site.Contains("://"))site="https://"+site;
            if(!Uri.TryCreate(site,UriKind.Absolute,out uri))return false;
            return (uri.Scheme==Uri.UriSchemeHttp||uri.Scheme==Uri.UriSchemeHttps)
                &&uri.Host.IndexOf('.')>0&&uri.Host.IndexOf('.')<uri.Host.Length-1;
        }
        async void OpenTypedSite(PcInfo[] pcs)
        {
            if(pcs.Length==0){ShowWarningDialog("Selecione pelo menos um computador.");return;}
            Uri uri;
            if(!TrySiteUrl(siteQuick.Text,out uri))
            {
                ShowWarningDialog("Digite um endereço válido, por exemplo: kahoot.com ou https://kahoot.com.","Endereço do site");
                siteQuick.Focus();siteQuick.SelectAll();return;
            }
            siteQuick.Text=uri.AbsoluteUri;
            SaveLastSite();
            // Preserva as quatro opções configuradas em Opções Chrome.
            await ExecuteOn(pcs,"browserurl",BrowserArgument(uri.AbsoluteUri));
        }
        async void OpenTypedProgram(PcInfo[] pcs)
        {
            if(pcs.Length==0){ShowWarningDialog("Selecione pelo menos um computador.");return;}
            string program=(programQuick.Text??"").Trim();
            string[] allowed={"notepad.exe","calc.exe","mspaint.exe","winword.exe","excel.exe"};
            if(!allowed.Contains(program,StringComparer.OrdinalIgnoreCase))
            {
                ShowWarningDialog("Informe um programa permitido: notepad.exe, calc.exe, mspaint.exe, winword.exe ou excel.exe.","Executar programa");
                programQuick.Focus();programQuick.SelectAll();return;
            }
            await ExecuteOn(pcs,"program",program);
        }
        void ResizeSectionStack(Panel container,FlowLayoutPanel stack,int top)
        {
            Action fit=()=>
            {
                stack.Left=20;stack.Top=top;
                stack.Width=Math.Max(250,container.ClientSize.Width-40);
                stack.Height=Math.Max(100,container.ClientSize.Height-top-18);
            };
            container.Resize+=(s,e)=>fit();fit();
        }
        void BuildActions()
        {
            var view=Section("Ações remotas","Os comandos são enviados aos computadores marcados na lista ou nos cartões.");
            actionsPage.Controls.Add(view);
            var stack=new FlowLayoutPanel{Top=104,Left=20,Width=740,Height=495,FlowDirection=FlowDirection.TopDown,WrapContents=false,
                AutoScroll=true,BackColor=Palette.Surface};view.Controls.Add(stack);stack.BringToFront();
            ResizeSectionStack(view,stack,104);
            stack.Controls.Add(Label("SITE / NAVEGADOR",550));
            var web=Strip();web.Controls.Add(Label("Endereço",80));Field(url,345);web.Controls.Add(url);
            var siteBtn=Button("Abrir site",(s,e)=>OpenTypedSite(SelectedPcs()),true);
            web.Controls.Add(siteBtn);web.Controls.Add(Button("Abrir Chrome",async(s,e)=>await Execute("browserchrome",BrowserArgument(""))));stack.Controls.Add(web);
            stack.Controls.Add(Label("PROGRAMAS",550));
            var launch=Strip();launch.Controls.Add(Label("Executável",80));Field(exe,345);exe.Text="notepad.exe";launch.Controls.Add(exe);
            launch.Controls.Add(Button("Executar",async(s,e)=>await Execute("program",exe.Text.Trim()),true));stack.Controls.Add(launch);
            stack.Controls.Add(Label("CONTROLE DO COMPUTADOR",550));
            var power=Strip();power.Controls.Add(Button("Fechar programas",async(s,e)=>await Execute("closeapps","")));
            power.Controls.Add(Button("Reiniciar",async(s,e)=>await Execute("restart","")));
            power.Controls.Add(Button("Desligar",async(s,e)=>await Execute("shutdown","")));stack.Controls.Add(power);
            stack.Controls.Add(Label("COMANDOS E TRANSFERÊNCIA",650));
            var remote=Strip();
            var cmdButton=Button("Comando CMD...",(s,e)=>OpenCmdDialog(SelectedPcs()),true);cmdButton.Width=168;
            var sendButton=Button("Enviar arquivos...",(s,e)=>OpenSendDialog(SelectedPcs()));sendButton.Width=171;
            remote.Controls.Add(cmdButton);remote.Controls.Add(sendButton);
            var updateButton=Button("Atualizar Cliente...",(s,e)=>OpenClientUpdateDialog(SelectedPcs()));updateButton.Width=168;
            remote.Controls.Add(updateButton);stack.Controls.Add(remote);
            var software=Strip();var uninstallAllButton=Button("Desinstalar em TODOS os PCs...",(s,e)=>OpenUninstallProgramsDialog(devices.Values.OrderBy(x=>x.DisplayName).ToArray()),true);uninstallAllButton.Width=230;software.Controls.Add(uninstallAllButton);stack.Controls.Add(software);
            stack.Controls.Add(new Label{Text="Os arquivos chegam em Documentos\\LabComandos\\Recebidos do usuário conectado. CMD executa com as permissões desse usuário.",Width=725,Height=47,ForeColor=Palette.Muted});
        }
        void BuildScreens()
        {
            var view=Section("Telas dos computadores","Visualização dos computadores selecionados. Clique em “Controlar este PC” para abrir mouse e teclado remotos.");
            screensPage.Controls.Add(view);
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Padding=new Padding(20,82,20,16),BackColor=Palette.Surface,Margin=Padding.Empty};
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,46));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            view.Controls.Add(layout);
            foreach(var label in view.Controls.OfType<Label>())label.BringToFront();
            var toolbar=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.LeftToRight,
                WrapContents=false,AutoScroll=true,BackColor=Palette.Surface,Margin=Padding.Empty,Padding=new Padding(2,2,2,0)};
            var update=Button("Atualizar seleção",(s,e)=>{RebuildScreenTiles();_ = RefreshSelectedScreens();},true);
            var capture=Button("Atualizar agora",async(s,e)=>await RefreshSelectedScreens());
            screensSummary=new Label{Text="Nenhum computador selecionado.",AutoSize=false,Width=300,Height=36,
                ForeColor=Palette.Muted,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(8,0,0,0)};
            var sizeLabel=new Label{Text="Tamanho dos computadores",AutoSize=false,Width=150,Height=36,
                ForeColor=Palette.Muted,TextAlign=ContentAlignment.MiddleRight,Padding=new Padding(4,0,4,0)};
            screenSizeSlider=new TrackBar{Minimum=150,Maximum=300,Value=screenTileWidth,TickFrequency=25,SmallChange=10,LargeChange=25,
                Width=142,Height=38,AutoSize=false,BackColor=Palette.Surface,Margin=new Padding(2,0,0,0)};
            screenSizeValue=new Label{Text=screenTileWidth+" px",AutoSize=false,Width=48,Height=36,
                ForeColor=Palette.Accent,TextAlign=ContentAlignment.MiddleLeft};
            screenSizeSlider.ValueChanged+=(s,e)=>{screenTileWidth=screenSizeSlider.Value;screenSizeValue.Text=screenTileWidth+" px";ResizeScreenTiles();};
            hints.SetToolTip(screenSizeSlider,"Arraste para aumentar ou diminuir os cartões e as prévias das telas.");
            toolbar.Controls.Add(update);toolbar.Controls.Add(capture);toolbar.Controls.Add(screensSummary);
            toolbar.Controls.Add(sizeLabel);toolbar.Controls.Add(screenSizeSlider);toolbar.Controls.Add(screenSizeValue);layout.Controls.Add(toolbar,0,0);
            screensGallery=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,WrapContents=true,
                BackColor=Palette.Background,Padding=new Padding(3),Margin=Padding.Empty};
            layout.Controls.Add(screensGallery,0,1);
            screensGallery.SizeChanged+=(s,e)=>ResizeScreenTiles();
            RebuildScreenTiles();
        }

        void ResizeScreenTiles()
        {
            if(screensGallery==null||screensGallery.IsDisposed)return;
            int available=Math.Max(170,screensGallery.ClientSize.Width-16);
            // O controle da barra superior define a largura real dos cartões.
            // O FlowLayoutPanel quebra as linhas conforme o espaço disponível.
            int tileWidth=Math.Max(150,Math.Min(screenTileWidth,available));
            foreach(var entry in screenCards)
            {
                var card=entry.Value;
                card.Width=tileWidth;
                var caption=card.Controls.OfType<Label>().FirstOrDefault(x=>x.Top<=8);
                var picture=card.Controls.OfType<PictureBox>().FirstOrDefault();
                var state=card.Controls.OfType<Label>().FirstOrDefault(x=>x.Top>100);
                var control=card.Controls.OfType<Button>().FirstOrDefault();
                int inner=Math.Max(130,tileWidth-16);
                int imageHeight=Math.Max(72,(inner*9)/16);
                if(caption!=null)caption.Width=inner;
                if(picture!=null){picture.SetBounds(8,29,inner,imageHeight);}
                if(state!=null)state.SetBounds(8,31+imageHeight,inner,18);
                if(control!=null)control.SetBounds(8,52+imageHeight,inner,29);
                card.Height=86+imageHeight;
            }
        }

        void RebuildScreenTiles()
        {
            if(screensGallery==null||screensGallery.IsDisposed)return;
            foreach(var tile in screenTiles.Values)if(tile.Item2.Image!=null)tile.Item2.Image.Dispose();
            foreach(Control oldCard in screensGallery.Controls.Cast<Control>().ToArray())oldCard.Dispose();
            screenTiles.Clear();screenCards.Clear();screensGallery.Controls.Clear();
            var targets=SelectedPcs();
            if(screensSummary!=null)screensSummary.Text=targets.Length+" computador(es) • atualização a cada "+(screensTimer.Interval/1000.0).ToString("0.#")+" s";
            if(targets.Length==0)
            {
                screensGallery.Controls.Add(new Label{Text="Nenhum computador selecionado. Volte à tela Computadores e marque os PCs que deseja acompanhar.",
                    ForeColor=Palette.Muted,AutoSize=true,Padding=new Padding(12),Font=new Font("Segoe UI",10f)});
                return;
            }
            foreach(var pc in targets)
            {
                var card=new Panel{Width=screenTileWidth,Height=180,Margin=new Padding(4),BackColor=Palette.Surface,Padding=new Padding(4)};
                var caption=new Label{Text=pc.DisplayName+"  •  "+pc.IP,Left=8,Top=4,Width=screenTileWidth-16,Height=21,
                    ForeColor=Palette.Text,Font=new Font("Segoe UI Semibold",9f),AutoEllipsis=true};
                var picture=new PictureBox{Left=8,Top=29,Width=screenTileWidth-16,Height=Math.Max(72,((screenTileWidth-16)*9)/16),BackColor=Color.Black,
                    SizeMode=PictureBoxSizeMode.Zoom,BorderStyle=BorderStyle.FixedSingle};
                var state=new Label{Text="Aguardando imagem...",Left=8,Top=31+Math.Max(72,((screenTileWidth-16)*9)/16),Width=screenTileWidth-16,Height=17,ForeColor=Palette.Muted,AutoEllipsis=true};
                var control=Button("Controlar este PC",(s,e)=>OpenRemoteControl(pc,key.Text.Trim()),true);
                control.Left=8;control.Top=52+Math.Max(72,((screenTileWidth-16)*9)/16);control.Width=screenTileWidth-16;control.Height=29;
                picture.Cursor=Cursors.Hand;picture.DoubleClick+=(s,e)=>OpenRemoteControl(pc,key.Text.Trim());
                card.Controls.Add(caption);card.Controls.Add(picture);card.Controls.Add(state);card.Controls.Add(control);
                screensGallery.Controls.Add(card);screenTiles[pc.IP]=Tuple.Create(state,picture);screenCards[pc.IP]=card;
            }
            ResizeScreenTiles();
        }

        async Task CaptureActivitySnapshots()
        {
            if(activityCaptureBusy||IsDisposed||key.Text.Trim().Length<20)return;
            // Só Clientes com a versão nova recebem a consulta; os demais computadores
            // (incluindo os que ainda não fazem parte do grupo de teste) não são acionados.
            var targets=devices.Values.Where(p=>p.Online&&(string.Equals(p.ClientVersion,"1.13.77.0",StringComparison.OrdinalIgnoreCase)||string.Equals(p.ClientVersion,"1.13.78.0",StringComparison.OrdinalIgnoreCase))).ToArray();
            if(targets.Length==0)return;
            activityCaptureBusy=true;
            string secret=key.Text.Trim();
            try
            {
                using(var gate=new System.Threading.SemaphoreSlim(4,4))
                {
                    var results=await Task.WhenAll(targets.Select(async pc=>
                    {
                        await gate.WaitAsync();
                        try{return new{Pc=pc,Response=await Task.Run(()=>Protocol.Send(pc.IP,Protocol.Make("activitysnapshot","",secret)))};}
                        catch{return new{Pc=pc,Response=(Response)null};}
                        finally{gate.Release();}
                    }));
                foreach(var item in results)
                {
                    var response=item.Response;
                    if(response==null||!response.Ok||string.IsNullOrWhiteSpace(response.ScreenImageBase64))continue;
                    try
                    {
                        byte[] bytes=Convert.FromBase64String(response.ScreenImageBase64);
                        if(bytes.Length==0||bytes.Length>300000)continue;
                        string computer=SafeSnapshotName(string.IsNullOrWhiteSpace(item.Pc.Name)?item.Pc.IP:item.Pc.Name);
                        string user=SafeSnapshotName(string.IsNullOrWhiteSpace(response.UserName)?"usuario-desconhecido":response.UserName);
                        DateTime capturedAt=DateTime.Now;
                        string folder=Path.Combine(configDir,"CapturasAtividade",computer,capturedAt.ToString("yyyy-MM-dd"));
                        Directory.CreateDirectory(folder);
                        string file=Path.Combine(folder,capturedAt.ToString("HHmmss_fff")+"_"+user+".jpg");
                        File.WriteAllBytes(file,bytes);
                    }
                    catch{}
                    }
                }
                if((DateTime.Now-lastActivityRetentionCleanup).TotalHours>=1)
                {CleanupActivitySnapshots();lastActivityRetentionCleanup=DateTime.Now;}
            }
            finally{activityCaptureBusy=false;}
        }

        static string SafeSnapshotName(string value)
        {
            string name=(value??"").Trim();if(name.Length==0)name="desconhecido";
            foreach(char c in Path.GetInvalidFileNameChars())name=name.Replace(c,'_');
            name=name.Replace('\\','_').Replace('/','_').Replace(':','_');
            return name.Length>60?name.Substring(0,60):name;
        }

        void CleanupActivitySnapshots()
        {
            try
            {
                string root=Path.Combine(configDir,"CapturasAtividade");if(!Directory.Exists(root))return;
                DateTime cutoff=DateTime.Now.AddDays(-7);
                foreach(string file in Directory.GetFiles(root,"*.jpg",SearchOption.AllDirectories))
                    try{if(File.GetLastWriteTime(file)<cutoff)File.Delete(file);}catch{}
                foreach(string dir in Directory.GetDirectories(root,"*",SearchOption.AllDirectories).OrderByDescending(x=>x.Length))
                    try{if(!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir,false);}catch{}
            }
            catch{}
        }

        async Task RefreshSelectedScreens()
        {
            if(screensBusy||screensPage==null||!screensPage.Visible||screensGallery==null||screensGallery.IsDisposed)return;
            string secret=key.Text.Trim();
            if(secret.Length<20)
            {
                if(screensSummary!=null)screensSummary.Text="Configure a chave compartilhada para visualizar as telas.";
                foreach(var tile in screenTiles.Values){tile.Item1.Text="Chave compartilhada não configurada";tile.Item1.ForeColor=Palette.Warning;}
                return;
            }
            var targets=SelectedPcs();
            var current=targets.Select(x=>x.IP).ToArray();
            if(current.Length!=screenTiles.Count||current.Any(x=>!screenTiles.ContainsKey(x)))RebuildScreenTiles();
            if(targets.Length==0)return;
            screensBusy=true;
            try
            {
                var results=await Task.WhenAll(targets.Select(async pc=>
                {
                    try{return new {Pc=pc,Response=await Task.Run(()=>Protocol.Send(pc.IP,Protocol.Make("screen","",secret))),Error=(string)null};}
                    catch(Exception ex){return new {Pc=pc,Response=(Response)null,Error=ex.Message};}
                }));
                foreach(var item in results)
                {
                    if(screensPage.IsDisposed||!screenTiles.ContainsKey(item.Pc.IP))continue;
                    var tile=screenTiles[item.Pc.IP];
                    if(item.Response!=null&&item.Response.Ok&&!string.IsNullOrEmpty(item.Response.ScreenImageBase64))
                    {
                        try
                        {
                            byte[] bytes=Convert.FromBase64String(item.Response.ScreenImageBase64);
                            using(var ms=new MemoryStream(bytes))using(var loaded=Image.FromStream(ms))
                            {
                                var copy=new Bitmap(loaded);var old=tile.Item2.Image;tile.Item2.Image=copy;if(old!=null)old.Dispose();
                            }
                            if(item.Response.SecureDesktopDetected)
                            {tile.Item1.Text="UAC / Área segura • "+DateTime.Now.ToString("HH:mm:ss");tile.Item1.ForeColor=Palette.Warning;}
                            else
                            {tile.Item1.Text="Online • "+(item.Response.DesktopName??"Desktop normal")+" • "+DateTime.Now.ToString("HH:mm:ss");tile.Item1.ForeColor=Palette.Green;}
                            item.Pc.Online=true;
                        }
                        catch(Exception ex){tile.Item1.Text="Falha ao carregar imagem: "+ex.Message;tile.Item1.ForeColor=Palette.Red;}
                    }
                    else
                    {
                        // A resposta do cliente chegou, mas a captura pode ter perdido acesso
                        // ao desktop durante a troca para Winlogon (UAC/tela segura).
                        // Não manter o último frame: ele pareceria uma imagem ao vivo.
                        if(item.Response!=null && string.Equals(item.Response.DesktopName,"Indisponível",StringComparison.OrdinalIgnoreCase))
                        {
                            string diagnostic=item.Response.DesktopStatus??item.Response.Message??"aguardando retorno do desktop normal";
                            tile.Item1.Text="Possível UAC / captura suspensa — "+diagnostic;
                            tile.Item1.ForeColor=Palette.Warning;
                            var stale=tile.Item2.Image;tile.Item2.Image=null;if(stale!=null)stale.Dispose();
                            item.Pc.Online=true; // o cliente respondeu; somente a captura está indisponível.
                        }
                        else
                        {
                            tile.Item1.Text=item.Response!=null?item.Response.Message:(item.Error??"Sem resposta");
                            tile.Item1.ForeColor=Palette.Warning;
                            if(item.Response==null)item.Pc.Online=false;
                            else item.Pc.Online=true;
                        }
                    }
                }
            }
            finally{screensBusy=false;}
        }

        void BuildTools()
        {
            var view=Section("Ferramentas","Cadastro, grupos, nomes e descoberta de computadores.");toolsPage.Controls.Add(view);
            var stack=new FlowLayoutPanel{Left=22,Top=105,Width=740,Height=500,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true};view.Controls.Add(stack);stack.BringToFront();
            ResizeSectionStack(view,stack,105);
            stack.Controls.Add(Label("DESCOBERTA DE CLIENTES",650));
            var find=Strip();scan=Button("Localizar computadores",async(s,e)=>await Discover(false),true);scan.Width=192;
            find.Controls.Add(scan);refresh=Button("Atualizar status",async(s,e)=>await RefreshStatus());refresh.Width=150;find.Controls.Add(refresh);stack.Controls.Add(find);
            stack.Controls.Add(Label("INVENTÁRIO AUTOMÁTICO DE HARDWARE",650));
            var inventory=Strip(48);
            var inventoryButton=Button("Abrir inventário de computadores",(s,e)=>OpenHardwareInventoryDialog(),true);
            inventoryButton.Width=260;inventory.Controls.Add(inventoryButton);stack.Controls.Add(inventory);
            stack.Controls.Add(new Label{Text="Consulte CPU, memória RAM, placa-mãe, discos e Windows de todos os computadores. Os resultados ficam salvos no Master para consulta posterior.",Width=695,Height=42,ForeColor=Palette.Muted});
            stack.Controls.Add(Label("RELÓGIO / AUTENTICAÇÃO",650));
            var timeTools=Strip(48);
            var timeHelp=Button("Diagnosticar / sincronizar horário",(s,e)=>OpenTimeSyncHelp());
            timeHelp.Width=286;timeTools.Controls.Add(timeHelp);stack.Controls.Add(timeTools);
            stack.Controls.Add(new Label{Text="Diferenças acima de 60 s bloqueiam os comandos. A sincronização exige ação administrativa no Windows do PC afetado.",Width=695,Height=42,ForeColor=Palette.Muted});
            stack.Controls.Add(Label("RENOMEAR PC SELECIONADO",650));
            var rename=Strip();Field(alias,270);rename.Controls.Add(alias);
            rename.Controls.Add(Button("Salvar nome",(s,e)=>{var pcs=SelectedPcs();if(pcs.Length!=1){ShowWarningDialog("Selecione exatamente um computador.");return;}pcs[0].Alias=alias.Text.Trim();SaveDevices();Render();}));stack.Controls.Add(rename);
            stack.Controls.Add(Label("ALTERAR GRUPO DOS SELECIONADOS",650));
            var grp=Strip();Field(group,270);group.Text="Laboratório";grp.Controls.Add(group);
            grp.Controls.Add(Button("Aplicar grupo",(s,e)=>{if(SelectedPcs().Length==0){ShowWarningDialog("Selecione os computadores.");return;}foreach(var pc in SelectedPcs())pc.Group=string.IsNullOrWhiteSpace(group.Text)?"Sem grupo":group.Text.Trim();SaveDevices();UpdateFilters();Render();}));stack.Controls.Add(grp);
            stack.Controls.Add(Label("INSTALAÇÃO E ATUALIZAÇÃO DOS CLIENTES",650));
            var deploy=Strip(48);
            var exportKit=Button("Exportar kit inicial",(s,e)=>ExportClientKit());exportKit.Width=172;
            var updateNow=Button("Atualizar selecionados",(s,e)=>OpenClientUpdateDialog(SelectedPcs()),true);updateNow.Width=191;
            deploy.Controls.Add(exportKit);deploy.Controls.Add(updateNow);stack.Controls.Add(deploy);
            var signing=Strip(48);
            var backup=Button("Backup assinatura",(s,e)=>BackupUpdateSigner());backup.Width=161;
            var restore=Button("Restaurar assinatura",(s,e)=>RestoreUpdateSigner());restore.Width=164;
            signing.Controls.Add(backup);signing.Controls.Add(restore);stack.Controls.Add(signing);
            stack.Controls.Add(new Label{Text="A primeira instalação requer UAC em cada PC. Depois, distribua versões assinadas remotamente pelo Master. O kit inclui uma chave de controle: mantenha-o restrito aos administradores.",Width=695,Height=58,ForeColor=Palette.Muted});
            stack.Controls.Add(new Label{Text="Dica: para alterar nome e grupo de um único computador, use o menu '...' na sua linha.",Width=700,Height=38,ForeColor=Palette.Muted});
        }
        void BuildHistory()
        {
            var tabs=new TabControl{Dock=DockStyle.Fill,Padding=new Point(12,5)};
            var activityTab=new TabPage("Atividade dos computadores"){BackColor=Palette.Background};
            var commandsTab=new TabPage("Comandos executados"){BackColor=Palette.Background};
            tabs.TabPages.Add(activityTab);tabs.TabPages.Add(commandsTab);historyPage.Controls.Add(tabs);

            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(12,10,12,8)};
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,48));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,27));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,36));activityTab.Controls.Add(layout);
            var filters=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,BackColor=Palette.Background,Padding=new Padding(0,3,0,0)};
            filters.Controls.Add(new Label{Text="Computador:",AutoSize=true,ForeColor=Palette.Text,Margin=new Padding(4,8,4,0)});
            activityPcChoice=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=230,Height=30,BackColor=Palette.Raised,ForeColor=Palette.Text};
            activityPcChoice.Items.Add("Todos os computadores");activityPcChoice.SelectedIndex=0;filters.Controls.Add(activityPcChoice);
            filters.Controls.Add(new Label{Text="Data:",AutoSize=true,ForeColor=Palette.Text,Margin=new Padding(12,8,4,0)});
            activityDateChoice=new DateTimePicker{Format=DateTimePickerFormat.Short,Width=120,Value=DateTime.Today,MaxDate=DateTime.Today};filters.Controls.Add(activityDateChoice);
            filters.Controls.Add(Button("Atualizar",(s,e)=>RefreshActivityHistory(),true));
            layout.Controls.Add(filters,0,0);
            activitySummary=new Label{Dock=DockStyle.Fill,ForeColor=Palette.Muted,Text="Selecione um computador e uma data para consultar as capturas.",TextAlign=ContentAlignment.MiddleLeft,Margin=new Padding(2,0,2,0)};
            layout.Controls.Add(activitySummary,0,1);

            // Navegação compacta centralizada no rodapé, sem ocupar a lateral direita.
            var navigationFooter=new Panel{Dock=DockStyle.Fill,BackColor=Palette.Background,Margin=Padding.Empty};
            var navigationGroup=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=false,FlowDirection=FlowDirection.LeftToRight,Margin=Padding.Empty,Padding=Padding.Empty};
            activityPreviousPage=Button("◀ Anterior",(s,e)=>{if(activityPageIndex>0){activityPageIndex--;RenderActivityPage();}},false);
            activityPreviousPage.Size=new Size(88,27);activityPreviousPage.Margin=new Padding(2,1,4,1);
            activityPageLabel=new Label{AutoSize=false,Size=new Size(82,27),TextAlign=ContentAlignment.MiddleCenter,ForeColor=Palette.Muted,Margin=new Padding(0,1,0,1),Text="Página 1/1"};
            activityNextPage=Button("Próxima ▶",(s,e)=>{if((activityPageIndex+1)*ActivityPageSize<activityFiles.Length){activityPageIndex++;RenderActivityPage();}},false);
            activityNextPage.Size=new Size(88,27);activityNextPage.Margin=new Padding(4,1,2,1);
            navigationGroup.Controls.Add(activityPreviousPage);navigationGroup.Controls.Add(activityPageLabel);navigationGroup.Controls.Add(activityNextPage);
            navigationFooter.Controls.Add(navigationGroup);
            navigationFooter.Resize+=(s,e)=>navigationGroup.Location=new Point(Math.Max(0,(navigationFooter.ClientSize.Width-navigationGroup.Width)/2),Math.Max(0,(navigationFooter.ClientSize.Height-navigationGroup.Height)/2));
            layout.Controls.Add(navigationFooter,0,3);

            var split=new SplitContainer{Dock=DockStyle.Fill,Orientation=Orientation.Vertical,BackColor=Palette.Background};
            split.SizeChanged+=(s,e)=>{if(split.Width>=410){split.Panel1MinSize=220;split.Panel2MinSize=180;int distance=Math.Max(220,Math.Min(500,split.Width-184));if(split.SplitterDistance!=distance)split.SplitterDistance=distance;}};
            activityItems=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,WrapContents=true,BackColor=Palette.Surface,Padding=new Padding(8)};
            split.Panel1.Controls.Add(activityItems);
            var previewPanel=new Panel{Dock=DockStyle.Fill,BackColor=Palette.Surface,Padding=new Padding(8)};
            activityPreview=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.Black};previewPanel.Controls.Add(activityPreview);
            split.Panel2.Controls.Add(previewPanel);layout.Controls.Add(split,0,2);
            activityPcChoice.SelectedIndexChanged+=(s,e)=>{if(!activityChoiceUpdating)RefreshActivityHistory();};
            activityDateChoice.ValueChanged+=(s,e)=>RefreshActivityHistory();

            history.Multiline=true;history.ReadOnly=true;history.ScrollBars=ScrollBars.Vertical;history.Dock=DockStyle.Fill;
            history.BackColor=Palette.Surface;history.ForeColor=Palette.Text;history.BorderStyle=BorderStyle.None;
            history.Font=new Font("Consolas",10);history.Margin=new Padding(8);
            commandsTab.Controls.Add(history);
            RefreshActivityComputerChoices();RefreshActivityHistory();
        }

        string ActivitySnapshotRoot(){return Path.Combine(configDir,"CapturasAtividade");}

        void RefreshActivityComputerChoices()
        {
            if(activityPcChoice==null||activityPcChoice.IsDisposed)return;
            string selected=activityPcChoice.SelectedItem as string;
            activityChoiceUpdating=true;activityPcChoice.BeginUpdate();
            try
            {
                activityPcChoice.Items.Clear();activityPcChoice.Items.Add("Todos os computadores");
                string root=ActivitySnapshotRoot();
                if(Directory.Exists(root))foreach(string dir in Directory.GetDirectories(root).OrderBy(x=>Path.GetFileName(x),StringComparer.OrdinalIgnoreCase))
                    activityPcChoice.Items.Add(Path.GetFileName(dir));
                int index=selected==null?-1:activityPcChoice.Items.IndexOf(selected);
                activityPcChoice.SelectedIndex=index>=0?index:0;
            }
            finally{activityPcChoice.EndUpdate();activityChoiceUpdating=false;}
        }

        async void RefreshActivityHistory()
        {
            if(activityItems==null||activityItems.IsDisposed)return;
            int generation=++activityLoadGeneration;
            RefreshActivityComputerChoices();
            foreach(Control c in activityItems.Controls){if(c is PictureBox pb && pb.Image!=null)pb.Image.Dispose();c.Dispose();}
            activityItems.Controls.Clear();
            if(activityPreview!=null&&activityPreview.Image!=null){var old=activityPreview.Image;activityPreview.Image=null;old.Dispose();}
            activityFiles=new string[0];activityPageIndex=0;
            if(activityPreviousPage!=null)activityPreviousPage.Enabled=false;
            if(activityNextPage!=null)activityNextPage.Enabled=false;
            string root=ActivitySnapshotRoot();
            if(!Directory.Exists(root)){activitySummary.Text="Ainda não existem capturas.";return;}
            string selected=activityPcChoice.SelectedItem as string;
            DateTime day=activityDateChoice.Value.Date;
            activitySummary.Text="Localizando capturas…";
            try
            {
                var files=await Task.Run(()=>{
                    IEnumerable<string> folders=string.IsNullOrWhiteSpace(selected)||selected=="Todos os computadores"?
                        Directory.GetDirectories(root):new[]{Path.Combine(root,selected)};
                    var found=new List<string>();
                    foreach(string folder in folders)
                    {
                        string dayFolder=Path.Combine(folder,day.ToString("yyyy-MM-dd"));
                        if(Directory.Exists(dayFolder))found.AddRange(Directory.GetFiles(dayFolder,"*.jpg"));
                    }
                    return found.OrderBy(x=>x,StringComparer.OrdinalIgnoreCase).ToArray();
                });
                if(generation!=activityLoadGeneration||activityItems.IsDisposed)return;
                activityFiles=files;RenderActivityPage();
            }
            catch(Exception ex){if(generation==activityLoadGeneration&&!activityItems.IsDisposed)activitySummary.Text="Erro ao consultar capturas: "+ex.Message;}
        }

        void RenderActivityPage()
        {
            if(activityItems==null||activityItems.IsDisposed)return;
            int generation=activityLoadGeneration;
            foreach(Control c in activityItems.Controls){if(c is PictureBox pb && pb.Image!=null)pb.Image.Dispose();c.Dispose();}
            activityItems.Controls.Clear();
            int total=activityFiles==null?0:activityFiles.Length;
            int pages=Math.Max(1,(total+ActivityPageSize-1)/ActivityPageSize);
            activityPageIndex=Math.Max(0,Math.Min(activityPageIndex,pages-1));
            int start=activityPageIndex*ActivityPageSize;
            var page=activityFiles.Skip(start).Take(ActivityPageSize).ToArray();
            DateTime day=activityDateChoice.Value.Date;
            activitySummary.Text=total+" captura(s) em "+day.ToString("dd/MM/yyyy")+" • exibindo até "+ActivityPageSize+" por vez";
            if(activityPageLabel!=null)activityPageLabel.Text="Página "+(activityPageIndex+1)+"/"+pages;
            if(activityPreviousPage!=null)activityPreviousPage.Enabled=activityPageIndex>0;
            if(activityNextPage!=null)activityNextPage.Enabled=(activityPageIndex+1)*ActivityPageSize<total;
            if(page.Length==0)
            {
                activityItems.Controls.Add(new Label{Text="Nenhuma captura encontrada para esta data. Isso pode significar ausência de movimento, PC desligado/desconectado ou Client ainda não atualizado.",AutoSize=true,MaximumSize=new Size(450,0),ForeColor=Palette.Muted,Padding=new Padding(8)});
                return;
            }
            foreach(string file in page)
            {
                string name=Path.GetFileNameWithoutExtension(file);int splitAt=name.IndexOf('_');if(splitAt>=0)name=name.Substring(splitAt+1);
                DateTime stamp=File.GetLastWriteTime(file);
                var card=new Panel{Width=190,Height=150,BackColor=Palette.Raised,Margin=new Padding(5),Padding=new Padding(5)};
                var thumb=new PictureBox{Left=5,Top=5,Width=170,Height=105,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.Black,Cursor=Cursors.Hand,Tag=file};
                var caption=new Label{Left=5,Top=113,Width=170,Height=28,ForeColor=Palette.Text,Text=stamp.ToString("HH:mm:ss")+" • "+name,AutoEllipsis=true};
                thumb.Click+=async(s,e)=>await ShowActivityPreviewAsync(file);
                card.Controls.Add(thumb);card.Controls.Add(caption);activityItems.Controls.Add(card);
            }
            // Decodifica somente as miniaturas da página atual, fora da thread da interface.
            var semaphore=new SemaphoreSlim(4);
            var loads=page.Select(async file=>{
                await semaphore.WaitAsync();
                try
                {
                    Bitmap image=await Task.Run(()=>{
                        if(!File.Exists(file))return null;
                        using(var source=Image.FromFile(file))
                        {
                            using(var thumb=source.GetThumbnailImage(170,105,()=>false,IntPtr.Zero))return new Bitmap(thumb);
                        }
                    });
                    if(image==null)return;
                    if(IsDisposed||activityItems.IsDisposed||generation!=activityLoadGeneration){image.Dispose();return;}
                    BeginInvoke((Action)(()=>{
                        if(IsDisposed||activityItems.IsDisposed||generation!=activityLoadGeneration){image.Dispose();return;}
                        foreach(Control card in activityItems.Controls)
                        {
                            var picture=card.Controls.OfType<PictureBox>().FirstOrDefault(x=>string.Equals(x.Tag as string,file,StringComparison.OrdinalIgnoreCase));
                            if(picture!=null){var old=picture.Image;picture.Image=image;if(old!=null)old.Dispose();break;}
                        }
                    }));
                }
                catch{ }
                finally{semaphore.Release();}
            });
            _=Task.WhenAll(loads);
            // Prévia inicial somente da última captura da página, carregada sob demanda.
            if(page.Length>0)_=ShowActivityPreviewAsync(page[page.Length-1]);
        }

        async Task ShowActivityPreviewAsync(string file)
        {
            if(activityPreview==null||activityPreview.IsDisposed||!File.Exists(file))return;
            try
            {
                var next=await Task.Run(()=>{using(var source=Image.FromFile(file))return new Bitmap(source);});
                if(activityPreview==null||activityPreview.IsDisposed){next.Dispose();return;}
                var old=activityPreview.Image;activityPreview.Image=next;if(old!=null)old.Dispose();
            }
            catch{}
        }

        void StartMasterPresence()
        {
            string secret=key.Text.Trim();
            if(secret.Length<20 || string.Equals(secret,activeMasterPresenceSecret,StringComparison.Ordinal))return;
            try{masterPresenceStop.Cancel();masterPresenceStop.Dispose();}catch{}
            masterPresenceStop=new CancellationTokenSource();activeMasterPresenceSecret=secret;
            CancellationToken presenceToken=masterPresenceStop.Token;
            Task.Run(()=>MasterDiscovery.BroadcastLoopAsync(secret,presenceToken,message=>
            {
                try
                {
                    if(IsDisposed || !IsHandleCreated) return;
                    BeginInvoke((Action)(()=>{if(!IsDisposed)Log(message);}));
                }
                catch { }
            }));
            Log("Descoberta automática do Master iniciada; aguardando diagnóstico do socket e dos envios UDP.");
        }

        void BuildSettings()
        {
            var view=Section("Configurações","Aparência, rede e descoberta automática do Master.");settingsPage.Controls.Add(view);
            var stack=new FlowLayoutPanel{Top=106,Left=20,Width=740,Height=505,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,BackColor=Palette.Surface};view.Controls.Add(stack);stack.BringToFront();
            ResizeSectionStack(view,stack,106);
            stack.Controls.Add(Label("APARÊNCIA DO SISTEMA",650));
            var themeRow=Strip(); themeRow.Width=700; themeRow.Height=43;
            var themeChoice=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=330,Height=30,
                Font=new Font("Segoe UI",9.5f),BackColor=Palette.Raised,ForeColor=Palette.Text};
            themeChoice.Items.Add("Padrão LabComandos — atual");
            themeChoice.Items.Add("Claro Profissional — visual claro");
            themeChoice.Items.Add("Azul Noturno — alto contraste");
            themeChoice.Items.Add("Grafite Âmbar — estilo industrial");
            themeChoice.SelectedIndex=Palette.ThemeId=="light"?1:Palette.ThemeId=="blue"?2:Palette.ThemeId=="amber"?3:0;
            themeRow.Controls.Add(themeChoice);
            var applyTheme=Button("Aplicar design",(s,e)=>
            {
                string[] ids={"default","light","blue","amber"};
                string chosen=ids[Math.Max(0,themeChoice.SelectedIndex)];
                if(chosen==Palette.ThemeId){AppDialog.Show(this,"Aparência","Este design já está ativo.");return;}
                if(AppDialog.Show(this,"Alterar aparência","O novo design será aplicado ao reiniciar o LabComandos. Deseja salvar e reiniciar agora?",MessageBoxButtons.YesNo,false,"info")!=DialogResult.Yes)return;
                try
                {
                    Directory.CreateDirectory(configDir);
                    File.WriteAllText(Path.Combine(configDir,"interface-theme.txt"),chosen);
                    Application.Restart();
                }
                catch(Exception ex){AppDialog.Show(this,"Não foi possível aplicar o design",ex.Message);}
            });
            applyTheme.Width=145;themeRow.Controls.Add(applyTheme);stack.Controls.Add(themeRow);
            stack.Controls.Add(new Label{Text="A paleta de cores é independente do modelo de organização da interface. A troca reinicia o programa para atualizar todas as janelas e controles.",Width=690,Height=42,ForeColor=Palette.Muted,Margin=new Padding(4,0,0,10)});
            stack.Controls.Add(Label("MODELO DE ORGANIZAÇÃO DA INTERFACE",650));
            var layoutRow=Strip();layoutRow.Width=700;layoutRow.Height=43;
            var layoutChoice=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=385,Height=30,
                Font=new Font("Segoe UI",9.5f),BackColor=Palette.Raised,ForeColor=Palette.Text};
            layoutChoice.Items.Add("Clássico LabComandos — padrão atual");
            layoutChoice.Items.Add("Navegação Superior — menus horizontais");
            layoutChoice.Items.Add("Central de Comandos — ações no topo");
            layoutChoice.Items.Add("Painel Compacto — navegação por ícones");
            layoutChoice.SelectedIndex=layoutModel=="topnav"?1:layoutModel=="command"?2:layoutModel=="compact"?3:0;
            layoutRow.Controls.Add(layoutChoice);
            var applyLayout=Button("Aplicar modelo",(s,e)=>
            {
                string[] ids={"classic","topnav","command","compact"};string chosen=ids[Math.Max(0,layoutChoice.SelectedIndex)];
                if(chosen==layoutModel){AppDialog.Show(this,"Organização da interface","Este modelo já está ativo.");return;}
                if(AppDialog.Show(this,"Alterar organização","O programa será reiniciado para reorganizar menus, barras de comandos e áreas de trabalho. Deseja continuar?",MessageBoxButtons.YesNo,false,"info")!=DialogResult.Yes)return;
                try{Directory.CreateDirectory(configDir);File.WriteAllText(layoutSettingsPath,chosen);Application.Restart();}
                catch(Exception ex){AppDialog.Show(this,"Não foi possível aplicar o modelo",ex.Message);}
            });
            applyLayout.Width=145;layoutRow.Controls.Add(applyLayout);stack.Controls.Add(layoutRow);
            stack.Controls.Add(new Label{Text="Os modelos alteram a posição e a hierarquia visual dos menus e comandos, sem mudar as funções, os computadores cadastrados ou a comunicação com os Clientes. O Clássico permanece como padrão de instalação.",Width=690,Height=46,ForeColor=Palette.Muted,Margin=new Padding(4,0,0,10)});
            stack.Controls.Add(new Label{Text="O Master anuncia seu endereço automaticamente na rede local. Os Clientes atualizam o endereço salvo quando recebem um anúncio autenticado.",Width=690,Height=42,ForeColor=Palette.Muted,Margin=new Padding(4,0,0,8)});
            stack.Controls.Add(Label("FAIXAS IP PARA DESCOBERTA (SEPARADAS POR VÍRGULA)",650));
            Field(subnet,440);subnet.Text="192.168.2.,192.168.3.";stack.Controls.Add(subnet);
            stack.Controls.Add(Label("CHAVE COMPARTILHADA",650));
            var secret=Strip();Field(key,410);key.UseSystemPasswordChar=true;secret.Controls.Add(key);
            var export=Button("Exportar chave",(s,e)=>ExportKey());export.Width=132;secret.Controls.Add(export);stack.Controls.Add(secret);
            stack.Controls.Add(Label("CADASTRAR PC POR IP",650));
            var manual=Strip();Field(ip,275);manual.Controls.Add(ip);
            var add=Button("Adicionar",(s,e)=>{IPAddress addr;if(IPAddress.TryParse(ip.Text.Trim(),out addr)){AddPc(addr.ToString());SaveDevices();}else ShowWarningDialog("IP inválido.");});manual.Controls.Add(add);stack.Controls.Add(manual);
            stack.Controls.Add(new Label{Text="Os Clientes v1.9.3.1/1.9.3.2 continuam compatíveis. A chave fica salva no perfil local do Master.\nMantenha a porta TCP 45980 restrita à rede administrativa.",
                Width=770,Height=65,ForeColor=Palette.Muted,Margin=new Padding(4,20,0,0)});
        }
        void BuildPrintCenter()
        {
            var view=Section("Central de Impressão","Gerencie a impressora compartilhada, solicitações, aprovações e histórico em uma tela própria.");
            printPage.Controls.Add(view);
            var stack=new FlowLayoutPanel{Left=22,Top=105,Width=750,Height=500,
                FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,BackColor=Palette.Surface};
            view.Controls.Add(stack);stack.BringToFront();ResizeSectionStack(view,stack,105);
            stack.Controls.Add(Label("COMPUTADOR CONECTADO À IMPRESSORA USB",680));
            stack.Controls.Add(new Label{Text="Escolha o computador que possui a impressora instalada. A identificação é salva pelo UUID do Cliente, portanto continua válida quando o endereço IP mudar.",Width=700,Height=43,ForeColor=Palette.Muted,Margin=new Padding(4,0,0,8)});
            AddPrinterSelectionControls(stack);
            stack.Controls.Add(new Label{Text="A fila permite aprovar ou cancelar solicitações. Para liberar impressão direta, marque a opção correspondente dentro da Central de Impressão; por padrão, toda solicitação aguarda aprovação.",Width=700,Height=52,ForeColor=Palette.Muted,Margin=new Padding(4,12,0,8)});
        }

        void AddPrinterSelectionControls(FlowLayoutPanel stack)
        {
            stack.Controls.Add(Label("IMPRESSORA CENTRALIZADA",650));
            var row=Strip();row.Width=700;row.Height=48;
            var choice=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=390,Height=30,
                Font=new Font("Segoe UI",9.5f),BackColor=Palette.Raised,ForeColor=Palette.Text};
            bool loadingPrinterChoices=false;
            Action reload=()=>
            {
                string keep=selectedPrinterClientId;loadingPrinterChoices=true;
                try
                {
                    choice.Items.Clear();choice.Items.Add(new PrinterChoice("Nenhum computador selecionado", ""));
                    foreach(var pc in devices.Values.Where(x=>x.Online && !string.IsNullOrWhiteSpace(x.ClientId)).OrderBy(x=>x.DisplayName))
                        choice.Items.Add(new PrinterChoice(pc.DisplayName+" — "+pc.IP,pc.ClientId));
                    if(!string.IsNullOrWhiteSpace(keep) && !choice.Items.Cast<PrinterChoice>().Any(x=>x.Id==keep))
                    {
                        var saved=devices.Values.FirstOrDefault(x=>x.ClientId==keep);
                        choice.Items.Add(new PrinterChoice((saved==null?"Impressora salva":"Impressora salva — "+saved.DisplayName)+" (offline)",keep));
                    }
                    int selected=0;for(int i=0;i<choice.Items.Count;i++)if(((PrinterChoice)choice.Items[i]).Id==keep)selected=i;
                    choice.SelectedIndex=selected;
                }
                finally{loadingPrinterChoices=false;}
            };
            choice.SelectedIndexChanged+=(s,e)=>
            {
                if(loadingPrinterChoices)return;
                var item=choice.SelectedItem as PrinterChoice;if(item==null)return;
                selectedPrinterClientId=item.Id;
                try{Directory.CreateDirectory(configDir);File.WriteAllText(printerClientIdPath,selectedPrinterClientId,new UTF8Encoding(false));
                    Log(string.IsNullOrEmpty(selectedPrinterClientId)?"Impressora central: não selecionada.":"Computador da impressora definido: "+item.Name+".");}
                catch(Exception ex){ShowWarningDialog("Não foi possível salvar o computador da impressora: "+ex.Message);}
            };
            var reloadButton=Button("Atualizar lista",(s,e)=>reload());reloadButton.Width=130;
            var queueButton=Button("Abrir fila de impressão",(s,e)=>
            {
                string shared=key.Text.Trim();
                if(shared.Length<20){ShowWarningDialog("Configure a chave compartilhada antes de abrir a central de impressão.");return;}
                using(var center=new PrintCenterForm(shared,id=>devices.Values.FirstOrDefault(x=>x.ClientId==id),()=>selectedPrinterClientId)) center.ShowDialog(this);
            });queueButton.Width=180;
            row.Controls.Add(choice);row.Controls.Add(reloadButton);row.Controls.Add(queueButton);stack.Controls.Add(row);reload();
            stack.Controls.Add(new Label{Text="Selecione o Cliente instalado no computador conectado à impressora USB. A seleção é salva pelo UUID persistente, não pelo IP, então continua válida quando o DHCP alterar o endereço.",Width=690,Height=48,ForeColor=Palette.Muted,Margin=new Padding(4,0,0,10)});
        }
        sealed class PrinterChoice
        {
            public readonly string Name,Id;
            public PrinterChoice(string name,string id){Name=name;Id=id;}
            public override string ToString(){return Name;}
        }

        void BuildAbout()
        {
            var view=Section("LabComandos", "Console de gerenciamento de computadores para a rede local.");aboutPage.Controls.Add(view);
            view.Controls.Add(new Label{Text="Master v1.13.98 — Central de impressão e inventário geral de hardware dos computadores\n\nInterface empresarial com lista, cartões e mapa.\nSalas, andares e computadores posicionados pelo usuário.\nUUID do Cliente disponível nos detalhes de cada computador.\n\nInventário de hardware disponível no Cliente v1.13.77 ou superior.",
                Left=24,Top=117,Width=760,Height=245,ForeColor=Palette.Text,Font=new Font("Segoe UI",11)});
        }
        void Log(string message){history.AppendText(DateTime.Now.ToString("HH:mm:ss")+"  "+message+Environment.NewLine);}
        const double InactiveAfterHours=72.0;
        static string ArchiveKey(PcInfo pc){return !string.IsNullOrWhiteSpace(pc.ClientId)?"ID:"+pc.ClientId:"IP:"+pc.IP;}
        static DateTime ParseStoredDate(string value){DateTime parsed;return DateTime.TryParse(value,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out parsed)?parsed:DateTime.MinValue;}
        void LoadDevices()
        {
            if(!File.Exists(configPath))return;
            foreach(var line in File.ReadAllLines(configPath))
            {
                var parts=line.Split('\t');IPAddress address;
                if(parts.Length>=1&&IPAddress.TryParse(parts[0],out address))
                {
                    var pc=new PcInfo{IP=address.ToString(),Name=parts.Length>1?parts[1]:"",Group=parts.Length>2?parts[2]:"Laboratório",Alias=parts.Length>3?parts[3]:""};
                    if(parts.Length>4)pc.LastSeenAt=ParseStoredDate(parts[4]);if(parts.Length>5)pc.ClientId=parts[5];if(parts.Length>6)pc.RegisteredAt=ParseStoredDate(parts[6]);
                    if(pc.RegisteredAt==DateTime.MinValue)pc.RegisteredAt=pc.LastSeenAt==DateTime.MinValue?DateTime.Now:pc.LastSeenAt;
                    devices[pc.IP]=pc;
                }
            }
        }
        void LoadArchivedDevices()
        {
            if(!File.Exists(archivedPath))return;
            foreach(var line in File.ReadAllLines(archivedPath))
            {
                var parts=line.Split('\t');IPAddress address;
                if(parts.Length>=1&&IPAddress.TryParse(parts[0],out address))
                {
                    var pc=new PcInfo{IP=address.ToString(),Name=parts.Length>1?parts[1]:"",Group=parts.Length>2?parts[2]:"Laboratório",Alias=parts.Length>3?parts[3]:""};
                    if(parts.Length>4)pc.LastSeenAt=ParseStoredDate(parts[4]);if(parts.Length>5)pc.ClientId=parts[5];if(parts.Length>6)pc.ArchivedAt=ParseStoredDate(parts[6]);if(parts.Length>7)pc.RegisteredAt=ParseStoredDate(parts[7]);
                    if(pc.RegisteredAt==DateTime.MinValue)pc.RegisteredAt=pc.LastSeenAt==DateTime.MinValue?pc.ArchivedAt:pc.LastSeenAt;
                    archivedDevices[ArchiveKey(pc)]=pc;
                }
            }
        }
        void LoadRevokedClientIds(){try{if(File.Exists(revokedPath))foreach(string id in File.ReadAllLines(revokedPath))if(!string.IsNullOrWhiteSpace(id))revokedClientIds.Add(id.Trim());}catch(Exception ex){Log("Erro ao carregar bloqueios de identidade: "+ex.Message);}}
        void SaveDevices()
        {
            try{File.WriteAllLines(configPath,devices.Values.OrderBy(x=>x.IP).Select(x=>string.Join("\t",x.IP,x.Name??"",x.Group??"Laboratório",x.Alias??"",
                x.LastSeenAt==DateTime.MinValue?"":x.LastSeenAt.ToString("o",CultureInfo.InvariantCulture),x.ClientId??"",x.RegisteredAt==DateTime.MinValue?"":x.RegisteredAt.ToString("o",CultureInfo.InvariantCulture))).ToArray());}
            catch(Exception ex){Log("Erro ao salvar lista: "+ex.Message);}
        }
        void SaveArchivedDevices()
        {
            try{File.WriteAllLines(archivedPath,archivedDevices.Values.OrderBy(x=>x.DisplayName).Select(x=>string.Join("\t",x.IP,x.Name??"",x.Group??"Laboratório",x.Alias??"",
                x.LastSeenAt==DateTime.MinValue?"":x.LastSeenAt.ToString("o",CultureInfo.InvariantCulture),x.ClientId??"",x.ArchivedAt==DateTime.MinValue?"":x.ArchivedAt.ToString("o",CultureInfo.InvariantCulture),x.RegisteredAt==DateTime.MinValue?"":x.RegisteredAt.ToString("o",CultureInfo.InvariantCulture))).ToArray());}
            catch(Exception ex){Log("Erro ao salvar computadores inativos: "+ex.Message);}
        }
        void SaveRevokedClientIds(){try{File.WriteAllLines(revokedPath,revokedClientIds.OrderBy(x=>x).ToArray());}catch(Exception ex){Log("Erro ao salvar identidades removidas: "+ex.Message);}}
        void ArchiveExpiredDevices()
        {
            DateTime now=DateTime.Now;var expired=devices.Values.Where(pc=>!pc.Online&&!pc.ClockIssue&&!pc.AuthenticationIssue&&pc.MissedChecks>=2&&((pc.LastSeenAt!=DateTime.MinValue?pc.LastSeenAt:pc.RegisteredAt)!=DateTime.MinValue)&&(now-(pc.LastSeenAt!=DateTime.MinValue?pc.LastSeenAt:pc.RegisteredAt)).TotalHours>=InactiveAfterHours).ToArray();
            if(expired.Length==0)return;
            foreach(var pc in expired){devices.Remove(pc.IP);selectedIps.Remove(pc.IP);pc.Online=false;pc.UserName="";pc.ArchivedAt=now;archivedDevices[ArchiveKey(pc)]=pc;}
            SaveDevices();SaveArchivedDevices();UpdateFilters();Log(expired.Length+" computador(es) movido(s) para Inativos após 72 horas sem comunicação.");
        }
        void RekeyDevice(string oldIp,string newIp,PcInfo pc)
        {
            if(string.Equals(oldIp,newIp,StringComparison.OrdinalIgnoreCase))return;
            PcInfo occupant;if(devices.TryGetValue(newIp,out occupant)&&!object.ReferenceEquals(occupant,pc))
            {devices.Remove(newIp);occupant.Online=false;occupant.UserName="";occupant.ArchivedAt=DateTime.Now;archivedDevices[ArchiveKey(occupant)]=occupant;}
            devices.Remove(oldIp);pc.IP=newIp;devices[newIp]=pc;
            if(selectedIps.Remove(oldIp))selectedIps.Add(newIp);
            Tuple<Label,PictureBox> screenTile;if(screenTiles.TryGetValue(oldIp,out screenTile)){screenTiles.Remove(oldIp);screenTiles[newIp]=screenTile;}
            Panel screenCard;if(screenCards.TryGetValue(oldIp,out screenCard)){screenCards.Remove(oldIp);screenCards[newIp]=screenCard;}
            if(mapData!=null)
            {
                foreach(var place in mapData.Computers.Where(x=>(!string.IsNullOrWhiteSpace(pc.ClientId)&&x.ClientId==pc.ClientId)||(string.IsNullOrWhiteSpace(x.ClientId)&&x.IP==oldIp))){place.IP=newIp;place.ClientId=pc.ClientId;}
                string cached;if(mapData.HardwareCache.TryGetValue(oldIp,out cached)){mapData.HardwareCache.Remove(oldIp);if(!mapData.HardwareCache.ContainsKey(newIp))mapData.HardwareCache[newIp]=cached;}
                if(mapFocusedIp==oldIp)mapFocusedIp=newIp;if(mapPendingIp==oldIp)mapPendingIp=newIp;SaveSchoolMap();
            }
        }
        PcInfo RegisterClient(string address,Response result)
        {
            string id=(result.ClientId??"").Trim();Guid parsedId;if(!Guid.TryParse(id,out parsedId))id="";else id=parsedId.ToString("D");
            if((id.Length>0&&revokedClientIds.Contains(id))||revokedClientIds.Contains("LEGACY|"+address+"|"+(result.Computer??"")))
            {PcInfo blockedAtAddress;if(devices.TryGetValue(address,out blockedAtAddress)){blockedAtAddress.Online=false;blockedAtAddress.UserName="";blockedAtAddress.MissedChecks=2;}Log("Cliente ignorado: identidade removida anteriormente ("+result.Computer+").");return null;}
            PcInfo pc=null;
            if(devices.TryGetValue(address,out pc)&&(!string.IsNullOrWhiteSpace(id)&&!string.IsNullOrWhiteSpace(pc.ClientId)&&!string.Equals(id,pc.ClientId,StringComparison.OrdinalIgnoreCase)))pc=null;
            if(pc==null&&id.Length>0)pc=devices.Values.FirstOrDefault(x=>string.Equals(x.ClientId,id,StringComparison.OrdinalIgnoreCase));
            if(pc==null)
            {
                var archived=archivedDevices.Values.FirstOrDefault(x=>(id.Length>0&&string.Equals(x.ClientId,id,StringComparison.OrdinalIgnoreCase))||
                    (string.IsNullOrWhiteSpace(x.ClientId)&&x.IP==address&&(string.IsNullOrWhiteSpace(x.Name)||string.Equals(x.Name,result.Computer,StringComparison.OrdinalIgnoreCase)))||
                    (id.Length==0&&string.IsNullOrWhiteSpace(x.ClientId)&&x.IP==address));
                if(archived!=null)
                {
                    archivedDevices.Remove(ArchiveKey(archived));
                    PcInfo collision;if(devices.TryGetValue(address,out collision)&&!object.ReferenceEquals(collision,archived)){devices.Remove(address);collision.ArchivedAt=DateTime.Now;archivedDevices[ArchiveKey(collision)]=collision;}
                    string old=archived.IP;string archivedId=archived.ClientId;archived.ArchivedAt=DateTime.MinValue;archived.Online=false;
                    if(old!=address)RekeyArchivedMapAddress(old,address,archivedId);
                    pc=archived;Log("Computador restaurado dos Inativos: "+(pc.Name??pc.IP)+".");
                }
            }
            if(pc==null)
            {
                PcInfo collision;if(devices.TryGetValue(address,out collision)&&id.Length>0&&!string.IsNullOrWhiteSpace(collision.ClientId)&&!string.Equals(collision.ClientId,id,StringComparison.OrdinalIgnoreCase))
                {devices.Remove(address);collision.Online=false;collision.ArchivedAt=DateTime.Now;archivedDevices[ArchiveKey(collision)]=collision;SaveArchivedDevices();}
                pc=new PcInfo{IP=address,Group="Laboratório",Name="",RegisteredAt=DateTime.Now};
            }
            string previousIp=pc.IP;if(!string.IsNullOrWhiteSpace(id))pc.ClientId=id;
            if(previousIp!=address)RekeyDevice(previousIp,address,pc);else devices[address]=pc;
            pc.Online=true;pc.MissedChecks=0;pc.LastSeenAt=DateTime.Now;if(pc.RegisteredAt==DateTime.MinValue)pc.RegisteredAt=DateTime.Now;pc.ArchivedAt=DateTime.MinValue;
            if(mapData!=null&&!string.IsNullOrWhiteSpace(pc.ClientId))foreach(var place in mapData.Computers.Where(x=>x.IP==pc.IP&&string.IsNullOrWhiteSpace(x.ClientId)))place.ClientId=pc.ClientId;
            SetPcAuthenticationStatus(pc,result);pc.Name=string.IsNullOrWhiteSpace(result.Computer)?pc.Name:result.Computer;pc.UserName=(result.UserName??"").Trim();pc.ClientVersion=result.ClientVersion??pc.ClientVersion;pc.ScreenLocked=result.ScreenLocked;pc.CheckedAt=DateTime.Now;
            return pc;
        }
        void RekeyArchivedMapAddress(string oldIp,string newIp,string clientId)
        {
            if(mapData==null)return;
            foreach(var place in mapData.Computers.Where(x=>(!string.IsNullOrWhiteSpace(clientId)&&x.ClientId==clientId)||(string.IsNullOrWhiteSpace(x.ClientId)&&x.IP==oldIp))){place.IP=newIp;place.ClientId=clientId;}
            string cached;if(mapData.HardwareCache.TryGetValue(oldIp,out cached)){mapData.HardwareCache.Remove(oldIp);if(!mapData.HardwareCache.ContainsKey(newIp))mapData.HardwareCache[newIp]=cached;}
            SaveSchoolMap();
        }
        void OpenArchivedDevicesDialog()
        {
            using(var dialog=new Form{Text="Computadores inativos",Size=new Size(760,440),StartPosition=FormStartPosition.CenterParent,BackColor=Palette.Surface,ForeColor=Palette.Text,MinimizeBox=false,MaximizeBox=true})
            {
                var gridInactive=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Palette.Surface,BorderStyle=BorderStyle.None,RowHeadersVisible=false};
                gridInactive.Columns.Add("name","Computador");gridInactive.Columns.Add("ip","Último IP");gridInactive.Columns.Add("last","Última comunicação");gridInactive.Columns.Add("id","Identificador");
                Action reload=()=>{gridInactive.Rows.Clear();foreach(var pc in archivedDevices.Values.OrderBy(x=>x.DisplayName)){int row=gridInactive.Rows.Add(pc.DisplayName,pc.IP,pc.LastSeenAt==DateTime.MinValue?"Desconhecida":pc.LastSeenAt.ToString("dd/MM/yyyy HH:mm"),string.IsNullOrWhiteSpace(pc.ClientId)?"Legado":pc.ClientId);gridInactive.Rows[row].Tag=ArchiveKey(pc);}};
                var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=54,Padding=new Padding(8),FlowDirection=FlowDirection.RightToLeft,BackColor=Palette.Background};
                var close=Button("Fechar",(s,e)=>dialog.Close());
                var remove=Button("Remover definitivamente",(s,e)=>{if(gridInactive.SelectedRows.Count==0)return;string k=Convert.ToString(gridInactive.SelectedRows[0].Tag);PcInfo pc;if(!archivedDevices.TryGetValue(k,out pc))return;if(AppDialog.Show(dialog,"Remover computador","O cadastro será excluído e o UUID será bloqueado para impedir que este Cliente volte a ser cadastrado automaticamente. Deseja continuar?",MessageBoxButtons.YesNo,false,"warning")!=DialogResult.Yes)return;if(!string.IsNullOrWhiteSpace(pc.ClientId))revokedClientIds.Add(pc.ClientId);else revokedClientIds.Add("LEGACY|"+pc.IP+"|"+(pc.Name??""));archivedDevices.Remove(k);if(mapData!=null){mapData.Computers.RemoveAll(x=>(!string.IsNullOrWhiteSpace(pc.ClientId)&&x.ClientId==pc.ClientId)||(string.IsNullOrWhiteSpace(x.ClientId)&&x.IP==pc.IP));if(!devices.ContainsKey(pc.IP))mapData.HardwareCache.Remove(pc.IP);SaveSchoolMap();}SaveArchivedDevices();SaveRevokedClientIds();reload();Log("Computador removido definitivamente: "+pc.DisplayName+".");});
                var restore=Button("Reativar selecionado",(s,e)=>{if(gridInactive.SelectedRows.Count==0)return;string k=Convert.ToString(gridInactive.SelectedRows[0].Tag);PcInfo pc;if(!archivedDevices.TryGetValue(k,out pc))return;archivedDevices.Remove(k);PcInfo collision;if(devices.TryGetValue(pc.IP,out collision)){collision.Online=false;collision.ArchivedAt=DateTime.Now;archivedDevices[ArchiveKey(collision)]=collision;devices.Remove(pc.IP);}pc.ArchivedAt=DateTime.MinValue;pc.Online=false;pc.MissedChecks=0;if(pc.RegisteredAt==DateTime.MinValue)pc.RegisteredAt=DateTime.Now;devices[pc.IP]=pc;SaveDevices();SaveArchivedDevices();UpdateFilters();Render();reload();Log("Computador reativado manualmente: "+pc.DisplayName+".");});
                buttons.Controls.Add(close);buttons.Controls.Add(remove);buttons.Controls.Add(restore);dialog.Controls.Add(gridInactive);dialog.Controls.Add(buttons);reload();dialog.ShowDialog(this);
            }
        }
        void UpdateFilters()
        {
            string current=filter.SelectedItem as string??"Todos";
            filter.Items.Clear();filter.Items.Add("Todos");
            foreach(var g in devices.Values.Select(x=>x.Group??"Laboratório").Distinct().OrderBy(x=>x))filter.Items.Add(g);
            filter.SelectedItem=filter.Items.Contains(current)?current:"Todos";
        }
        void AddPc(string address)
        {
            if(!devices.ContainsKey(address))devices[address]=new PcInfo{IP=address,Group="Laboratório",Name="",RegisteredAt=DateTime.Now};
            UpdateFilters();Render();
        }
        static bool ValidPrefix(string prefix)
        {
            if(!prefix.EndsWith("."))return false;
            var parts=prefix.Substring(0,prefix.Length-1).Split('.');
            return parts.Length==3&&parts.All(x=>{byte n;return byte.TryParse(x,out n);});
        }
        async Task Discover(bool automatic=false)
        {
            if(key.Text.Trim().Length<20){if(!automatic)ShowWarningDialog("Configure uma chave com pelo menos 20 caracteres.");return;}
            var prefixes=subnet.Text.Split(new[]{',',';'},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).Distinct().ToArray();
            if(prefixes.Length==0||prefixes.Any(p=>!ValidPrefix(p))){if(!automatic)ShowWarningDialog("Prefixos inválidos.");return;}
            if(discovering||checking)return;discovering=true;scan.Enabled=false;if(!automatic){refreshTimer.Stop();status.Text="Procurando Clientes...";}
            int found=0;string secret=key.Text.Trim();
            try
            {
                foreach(var prefix in prefixes)
                {
                    for(int start=1;start<=254;start+=32)
                    {
                        var jobs=Enumerable.Range(start,Math.Min(32,255-start)).Select(async i=>
                        {
                            string address=prefix+i;
                            try
                            {
                                var result=await Task.Run(()=>Protocol.Send(address,Protocol.Make("ping","",secret)));
                                if(result.Ok)
                                {
                                    lock(devices)
                                    {
                                        var pc=RegisterClient(address,result);
                                        if(pc!=null)System.Threading.Interlocked.Increment(ref found);
                                    }
                                }
                                else
                                {
                                    lock(devices)
                                    {
                                        PcInfo known;
                                        if(devices.TryGetValue(address,out known))
                                        {
                                            SetPcAuthenticationStatus(known,result);
                                            if(known.ClockIssue||known.AuthenticationIssue){known.MissedChecks=0;known.Online=false;}
                                            else{known.MissedChecks++;if(known.MissedChecks>=2)known.Online=false;}
                                            known.CheckedAt=DateTime.Now;
                                        }
                                    }
                                }
                            }
                            catch{}
                        });
                        await Task.WhenAll(jobs);
                    }
                }
                ArchiveExpiredDevices();SaveDevices();SaveArchivedDevices();UpdateFilters();Render();if(!automatic)Log("Descoberta concluída: "+found+" respostas.");else if(found>0)Log("Redescoberta automática: "+found+" Cliente(s) localizado(s).");
            }
            finally{discovering=false;scan.Enabled=true;if(!automatic)refreshTimer.Start();}
        }
        async Task RefreshStatus()
        {
            if(checking||discovering||key.Text.Trim().Length<20||devices.Count==0)return;
            checking=true;refresh.Enabled=false;
            try
            {
                string secret=key.Text.Trim();var targets=devices.Values.ToArray();
                await Task.WhenAll(targets.Select(async pc=>
                {
                    try
                    {
                        var result=await Task.Run(()=>Protocol.Send(pc.IP,Protocol.Make("ping","",secret)));
                        bool wasClockIssue=pc.ClockIssue;
                        SetPcAuthenticationStatus(pc,result);
                        if(result.Ok)
                        {
                            lock(devices){RegisterClient(pc.IP,result);}
                        }
                        else
                        {
                            // Respostas explícitas de autenticação/relógio são problemas reais,
                            // não simples perda de pacote; não as mascarar como instabilidade.
                            pc.Online=false;pc.MissedChecks=0;pc.UserName="";
                        }
                        if(pc.ClockIssue&&!wasClockIssue)
                            Log("Relógio fora de sincronização — "+pc.IP+" — "+ClockStatusHint(pc));
                    }
                    catch
                    {
                        pc.MissedChecks++;
                        if(pc.MissedChecks>=2){pc.Online=false;pc.UserName="";}
                        SetPcAuthenticationStatus(pc,null);
                    }
                    pc.CheckedAt=DateTime.Now;
                }));
                ArchiveExpiredDevices();SaveDevices();SaveArchivedDevices();Render();
            }
            finally{checking=false;refresh.Enabled=true;}
        }
        string BrowserArgument(string target)
        {
            return Protocol.Json.Serialize(new BrowserRequest{Url=target,Incognito=browserIncognito,
                Maximized=browserMaximized,NewWindow=browserNewWindow,SeparateProfile=browserSeparateProfile});
        }
        void LoadBrowserSettings()
        {
            try
            {
                if(!File.Exists(browserSettingsPath))return;
                var v=File.ReadAllText(browserSettingsPath).Split('|');
                if(v.Length==4){browserIncognito=v[0]=="1";browserMaximized=v[1]=="1";
                    browserNewWindow=v[2]=="1";browserSeparateProfile=v[3]=="1";}
            }
            catch{}
        }
        void BrowserOptions()
        {
            using(var dlg=new Form{Text="Opções do navegador — Chrome",Size=new Size(485,345),MinimumSize=new Size(455,325),
                StartPosition=FormStartPosition.CenterParent,BackColor=Palette.Surface,ForeColor=Palette.Text,
                FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false})
            {
                dlg.Controls.Add(new Label{Text="Configurações enviadas para os Clientes selecionados",Left=19,Top=17,Width=426,Height=32,ForeColor=Palette.Muted});
                var inc=new CheckBox{Text="Navegação anônima",Checked=browserIncognito,Left=22,Top=62,Width=423,Height=28};
                var max=new CheckBox{Text="Abrir maximizado",Checked=browserMaximized,Left=22,Top=100,Width=423,Height=28};
                var nw=new CheckBox{Text="Abrir em nova janela",Checked=browserNewWindow,Left=22,Top=138,Width=423,Height=28};
                var profile=new CheckBox{Text="Usar perfil separado (evitar seleção de perfil)",Checked=browserSeparateProfile,Left=22,Top=176,Width=423,Height=28};
                dlg.Controls.AddRange(new Control[]{inc,max,nw,profile});
                var save=Button("Salvar",(s,e)=>
                {
                    browserIncognito=inc.Checked;browserMaximized=max.Checked;browserNewWindow=nw.Checked;browserSeparateProfile=profile.Checked;
                    try{File.WriteAllText(browserSettingsPath,string.Join("|",new[]{browserIncognito,browserMaximized,browserNewWindow,browserSeparateProfile}.Select(v=>v?"1":"0")));}
                    catch(Exception ex){ShowErrorDialog("Não foi possível salvar: "+ex.Message,"Opções do navegador");return;}
                    dlg.DialogResult=DialogResult.OK;dlg.Close();
                },true);
                save.Left=330;save.Top=231;save.Width=114;dlg.Controls.Add(save);
                var cancel=Button("Cancelar",(s,e)=>dlg.Close());cancel.Left=209;cancel.Top=231;cancel.Width=111;dlg.Controls.Add(cancel);
                dlg.AcceptButton=save;dlg.CancelButton=cancel;dlg.ShowDialog(this);
            }
        }
        void ExportKey()
        {
            var secret=key.Text.Trim();if(secret.Length<20){ShowWarningDialog("Configure uma chave com pelo menos 20 caracteres.");return;}
            if(!ConfirmDialog("O arquivo exportado contém a chave em texto legível. Apague cópias após a instalação. Continuar?","Exportar chave"))return;
            using(var dlg=new SaveFileDialog{Filter="Chave LabComandos (*.labkey)|*.labkey",FileName="LabComandos-Chave.labkey"})
            {
                if(dlg.ShowDialog()!=DialogResult.OK)return;
                try{File.WriteAllText(dlg.FileName,secret,new System.Text.UTF8Encoding(false));ShowInfoDialog("Chave exportada.","Exportar chave");}
                catch(Exception ex){ShowErrorDialog(ex.Message);}
            }
        }
        async Task Execute(string action,string arg){await ExecuteOn(SelectedPcs(),action,arg);}
        async Task ExecuteOn(PcInfo[] targets,string action,string arg)
        {
            if(key.Text.Trim().Length<20){ShowWarningDialog("Configure a chave compartilhada.");return;}
            if(targets.Length==0){ShowWarningDialog("Selecione pelo menos um computador.");return;}
            if((action=="shutdown"||action=="restart"||action=="closeapps")&&
               !ConfirmDialog("Confirmar "+(action=="closeapps"?"fechamento dos aplicativos (dados não salvos podem ser perdidos)":action)+
                   " em "+targets.Length+" computador(es)?","Confirmação"))return;
            status.Text="Enviando comando...";string secret=key.Text.Trim();
            var results=await Task.WhenAll(targets.Select(async pc=>
            {
                try
                {
                    var response=await Task.Run(()=>Protocol.Send(pc.IP,Protocol.Make(action,arg,secret)));
                    // Uma resposta negativa ao comando ainda comprova que o Cliente está acessível.
                    SetPcAuthenticationStatus(pc,response);
                    pc.Online=!pc.ClockIssue&&!pc.AuthenticationIssue;
                    if(!string.IsNullOrWhiteSpace(response.Computer))pc.Name=response.Computer;
                    if(response.Ok&&action=="lockscreen")pc.ScreenLocked=true;
                    if(response.Ok&&action=="unlockscreen")pc.ScreenLocked=false;
                    return pc.IP+" ("+pc.DisplayName+"): "+(response.Ok?"OK - ":"ERRO - ")+DescribeAuthenticationError(response);
                }
                catch(Exception ex){pc.Online=false;SetPcAuthenticationStatus(pc,null);return pc.IP+": FALHA - "+ex.Message;}
            }));
            foreach(var result in results)Log(action+" — "+result);
            SaveDevices();Render();ShowResultsDialog(string.Join(Environment.NewLine,results),"Resultados");
        }
    }
}
