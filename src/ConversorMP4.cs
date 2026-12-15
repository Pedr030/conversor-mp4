// Conversor MP4 - interface grafica para ffmpeg
// Compilar: csc /target:winexe /win32icon:app.ico /out:ConversorMP4.exe ConversorMP4.cs
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Conversor MP4")]
[assembly: System.Reflection.AssemblyProduct("Conversor MP4")]
[assembly: System.Reflection.AssemblyVersion("1.3.1.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.3.1.0")]

namespace ConversorMP4
{
    static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(22, 24, 29);
        public static readonly Color Card = Color.FromArgb(32, 35, 42);
        public static readonly Color CardHover = Color.FromArgb(38, 42, 50);
        public static readonly Color Border = Color.FromArgb(52, 57, 68);
        public static readonly Color Text = Color.FromArgb(232, 234, 237);
        public static readonly Color Muted = Color.FromArgb(150, 156, 166);
        public static readonly Color Accent = Color.FromArgb(79, 140, 255);
        public static readonly Color AccentHover = Color.FromArgb(104, 158, 255);
        public static readonly Color Green = Color.FromArgb(61, 214, 140);
        public static readonly Color Amber = Color.FromArgb(255, 184, 77);
        public static readonly Color Red = Color.FromArgb(255, 99, 99);
        public static readonly Color Off = Color.FromArgb(62, 67, 79);
        public static float Scale = 1f;
        public static int S(float v) { return (int)Math.Round(v * Scale); }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = rad * 2;
            if (d > r.Height) d = r.Height;
            if (d > r.Width) d = r.Width;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // ---------- Controles visuais ----------

    class Toggle : Control
    {
        bool _checked;
        public event EventHandler CheckedChanged;
        public bool Checked
        {
            get { return _checked; }
            set { if (_checked != value) { _checked = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
        }
        public Toggle()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand; ForeColor = Theme.Text; BackColor = Theme.Card;
        }
        protected override void OnClick(EventArgs e) { if (Enabled) Checked = !Checked; base.OnClick(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(BackColor);
            int sw = Theme.S(38), sh = Theme.S(22);
            int y = (Height - sh) / 2;
            var track = new RectangleF(0.5f, y + 0.5f, sw - 1, sh - 1);
            Color tc = _checked ? Theme.Accent : Theme.Off;
            if (!Enabled) tc = Color.FromArgb(120, tc);
            using (var path = Theme.Round(track, sh / 2f)) using (var b = new SolidBrush(tc)) g.FillPath(b, path);
            int k = sh - Theme.S(6);
            float kx = _checked ? sw - k - Theme.S(3) : Theme.S(3);
            using (var b = new SolidBrush(Enabled ? Color.White : Color.FromArgb(170, 170, 170))) g.FillEllipse(b, kx, y + Theme.S(3), k, k);
            var tr = new Rectangle(sw + Theme.S(10), 0, Width - sw - Theme.S(10), Height);
            TextRenderer.DrawText(g, Text, Font, tr, Enabled ? ForeColor : Theme.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }
    }

    class FlatButton : Control
    {
        public bool Primary;
        bool hover, down;
        public FlatButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand; ForeColor = Theme.Text;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            Color fill = Primary ? (hover ? Theme.AccentHover : Theme.Accent) : (hover ? Theme.CardHover : Theme.Card);
            if (down) fill = ControlPaint.Dark(fill, 0.05f);
            if (!Enabled) fill = Color.FromArgb(90, fill);
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            using (var p = Theme.Round(r, Theme.S(9)))
            {
                using (var b = new SolidBrush(fill)) g.FillPath(b, p);
                if (!Primary) using (var pen = new Pen(Theme.Border)) g.DrawPath(pen, p);
            }
            Color fc = Primary ? Color.White : Theme.Text;
            if (!Enabled) fc = Theme.Muted;
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fc, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    // Campo numerico escuro (o NumericUpDown do Windows ignora cores escuras)
    class NumBox : Control
    {
        readonly TextBox tb;
        public decimal Minimum = 1, Maximum = 100000, Increment = 5;
        public NumBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            tb = new TextBox { BorderStyle = BorderStyle.None, BackColor = Theme.Bg, ForeColor = Theme.Text, TextAlign = HorizontalAlignment.Center, Text = "25" };
            Controls.Add(tb);
            tb.KeyPress += (s, e) => { if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar)) e.Handled = true; };
            tb.KeyDown += (s, e) => { if (e.KeyCode == Keys.Up) { Value += Increment; e.Handled = true; } else if (e.KeyCode == Keys.Down) { Value -= Increment; e.Handled = true; } };
            tb.MouseWheel += (s, e) => { Value += e.Delta > 0 ? Increment : -Increment; };
            tb.Leave += delegate { Value = Value; };
            tb.GotFocus += delegate { Invalidate(); }; tb.LostFocus += delegate { Invalidate(); };
        }
        public decimal Value
        {
            get { decimal d; return decimal.TryParse(tb.Text, out d) ? Math.Max(Minimum, Math.Min(Maximum, d)) : Minimum; }
            set { decimal v = Math.Max(Minimum, Math.Min(Maximum, value)); tb.Text = v.ToString("0"); tb.SelectionStart = tb.Text.Length; }
        }
        protected override void OnFontChanged(EventArgs e) { tb.Font = Font; base.OnFontChanged(e); OnResize(e); }
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (tb == null) return;
            tb.Width = Width - Theme.S(16);
            tb.Location = new Point(Theme.S(8), (Height - tb.Height) / 2);
        }
        protected override void OnEnabledChanged(EventArgs e) { tb.Enabled = Enabled; tb.ForeColor = Enabled ? Theme.Text : Theme.Muted; Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnMouseDown(MouseEventArgs e) { tb.Focus(); base.OnMouseDown(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Theme.Card);
            using (var p = Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), Theme.S(7)))
            {
                using (var b = new SolidBrush(Theme.Bg)) g.FillPath(b, p);
                using (var pen = new Pen(tb.Focused ? Theme.Accent : Theme.Border)) g.DrawPath(pen, p);
            }
        }
    }

    // Seletor com opcoes lado a lado (estilo "abas")
    class Segmented : Control
    {
        public string[] Options = new string[0]; public Color Backdrop = Theme.Card;
        int _sel, hover = -1;
        public event EventHandler SelectedChanged;
        public int Selected
        {
            get { return _sel; }
            set { if (_sel != value) { _sel = value; Invalidate(); if (SelectedChanged != null) SelectedChanged(this, EventArgs.Empty); } }
        }
        public Segmented()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }
        int IndexAt(Point p)
        {
            if (Options.Length == 0) return -1;
            int i = p.X * Options.Length / Math.Max(1, Width);
            return i < 0 || i >= Options.Length ? -1 : i;
        }
        protected override void OnMouseMove(MouseEventArgs e) { int i = IndexAt(e.Location); if (i != hover) { hover = i; Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (Enabled) { int i = IndexAt(e.Location); if (i >= 0) Selected = i; } base.OnMouseDown(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Backdrop);
            using (var p = Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), Theme.S(9)))
            {
                using (var b = new SolidBrush(Theme.Bg)) g.FillPath(b, p);
                using (var pen = new Pen(Theme.Border)) g.DrawPath(pen, p);
            }
            if (Options.Length == 0) return;
            float sw = (Width - 1f) / Options.Length; int inset = Theme.S(3);
            for (int i = 0; i < Options.Length; i++)
            {
                var r = new RectangleF(0.5f + i * sw, 0.5f, sw, Height - 1);
                var seg = new RectangleF(r.X + inset, r.Y + inset, r.Width - 2 * inset, r.Height - 2 * inset);
                bool sel = i == _sel;
                if (sel)
                {
                    using (var p = Theme.Round(seg, Theme.S(7)))
                    using (var b = new SolidBrush(Enabled ? Theme.Accent : Color.FromArgb(110, Theme.Accent))) g.FillPath(b, p);
                }
                else if (i == hover && Enabled)
                {
                    using (var p = Theme.Round(seg, Theme.S(7)))
                    using (var b = new SolidBrush(Theme.CardHover)) g.FillPath(b, p);
                }
                Color tc = sel ? Color.White : (Enabled ? (i == hover ? Theme.Text : Theme.Muted) : Color.FromArgb(110, Theme.Muted));
                TextRenderer.DrawText(g, Options[i], Font, Rectangle.Round(r), tc, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }

    class Fmt
    {
        public string Key, Name, Ext, Desc;
        public bool Video, Lossy;
        public Fmt(string key, string name, string ext, bool video, bool lossy, string desc)
        { Key = key; Name = name; Ext = ext; Video = video; Lossy = lossy; Desc = desc; }
    }

    static class Formats
    {
        public static readonly Fmt[] All = new Fmt[] {
            new Fmt("mp4",  "MP4",  ".mp4",  true,  true,  "compatÃ­vel com tudo (celular, TV, WhatsApp)"),
            new Fmt("mkv",  "MKV",  ".mkv",  true,  true,  "aceita de tudo, Ã³timo para filmes"),
            new Fmt("mov",  "MOV",  ".mov",  true,  true,  "padrÃ£o da Apple"),
            new Fmt("webm", "WEBM", ".webm", true,  true,  "para a web, arquivo menor (mais lento)"),
            new Fmt("gif",  "GIF",  ".gif",  true,  true,  "animaÃ§Ã£o sem som (Ã³timo para memes)"),
            new Fmt("mp3",  "MP3",  ".mp3",  false, true,  "compatÃ­vel com tudo"),
            new Fmt("m4a",  "M4A",  ".m4a",  false, true,  "AAC, mais nÃ­tido que o MP3 no mesmo tamanho"),
            new Fmt("ogg",  "OGG",  ".ogg",  false, true,  "Vorbis, aberto e leve"),
            new Fmt("flac", "FLAC", ".flac", false, false, "sem perda de qualidade, comprimido"),
            new Fmt("wav",  "WAV",  ".wav",  false, false, "sem compressÃ£o (arquivo grande)")
        };
        public static Fmt Get(string key) { foreach (var f in All) if (f.Key == key) return f; return All[0]; }
    }

    // Caixa de escolha do formato: mostra o formato atual e abre um menu escuro com a lista
    class FormatPicker : Control
    {
        Fmt _sel = Formats.All[0];
        bool hover, open;
        public event EventHandler SelectedChanged;
        public Fmt Selected
        {
            get { return _sel; }
            set { if (value != null && _sel != value) { _sel = value; Invalidate(); if (SelectedChanged != null) SelectedChanged(this, EventArgs.Empty); } }
        }
        public FormatPicker()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand; Text = "Formato"; SetStyle(ControlStyles.Selectable, true); TabStop = true;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnClick(EventArgs e) { if (Enabled) ShowMenu(); base.OnClick(e); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Down || k == Keys.Up || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter || e.KeyCode == Keys.Down || e.KeyCode == Keys.Up)) { ShowMenu(); e.Handled = true; }
            base.OnKeyDown(e);
        }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        void ShowMenu()
        {
            var menu = new ContextMenuStrip();
            menu.Renderer = new ToolStripProfessionalRenderer(new DarkColors());
            menu.BackColor = Theme.Card; menu.ForeColor = Theme.Text;
            menu.Font = new Font("Segoe UI", 9.5f);
            bool first = true, lastVideo = true;
            foreach (var f in Formats.All)
            {
                if (first || f.Video != lastVideo)
                {
                    if (!first) menu.Items.Add(new ToolStripSeparator());
                    menu.Items.Add(new ToolStripLabel(f.Video ? "VÃDEO" : "ÃUDIO") { ForeColor = Theme.Muted, Font = new Font("Segoe UI Semibold", 8f) });
                }
                first = false; lastVideo = f.Video;
                var fm = f;
                var item = new ToolStripMenuItem(f.Name + "   â€”   " + f.Desc) { ForeColor = Theme.Text, Checked = f == _sel };
                item.Click += delegate { Selected = fm; };
                menu.Items.Add(item);
            }
            open = true; Invalidate();
            menu.Closed += delegate { open = false; Invalidate(); };
            menu.MinimumSize = new Size(Width, 0);
            menu.Show(this, new Point(0, Height + 4));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Theme.Card);
            using (var p = Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), Theme.S(9)))
            {
                using (var b = new SolidBrush(hover || open ? Theme.CardHover : Theme.Bg)) g.FillPath(b, p);
                using (var pen = new Pen(open || Focused ? Theme.Accent : Theme.Border)) g.DrawPath(pen, p);
            }
            using (var fb = new Font("Segoe UI Semibold", 9.5f))
            {
                var sz = TextRenderer.MeasureText(g, _sel.Name, fb, new Size(1000, 100), TextFormatFlags.NoPadding);
                var chip = new RectangleF(Theme.S(8), (Height - Theme.S(24)) / 2f, sz.Width + Theme.S(18), Theme.S(24));
                using (var p = Theme.Round(chip, Theme.S(6)))
                using (var b = new SolidBrush(Enabled ? Theme.Accent : Color.FromArgb(110, Theme.Accent))) g.FillPath(b, p);
                TextRenderer.DrawText(g, _sel.Name, fb, Rectangle.Round(chip), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                var tr = new Rectangle((int)chip.Right + Theme.S(12), 0, Math.Max(10, Width - (int)chip.Right - Theme.S(44)), Height);
                TextRenderer.DrawText(g, (_sel.Video ? "VÃ­deo" : "Ãudio") + "  Â·  " + _sel.Desc, Font, tr, Enabled ? Theme.Muted : Color.FromArgb(110, Theme.Muted), TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            using (var pen = new Pen(Enabled ? Theme.Muted : Theme.Off, Theme.S(1.8f)))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                float cx = Width - Theme.S(20), cy = Height / 2f;
                g.DrawLines(pen, new PointF[] { new PointF(cx - Theme.S(5), cy - Theme.S(2)), new PointF(cx, cy + Theme.S(3)), new PointF(cx + Theme.S(5), cy - Theme.S(2)) });
            }
        }
    }

    class CardPanel : Panel
    {
        public CardPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);
            using (var p = Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), Theme.S(12)))
            {
                using (var b = new SolidBrush(Theme.Card)) g.FillPath(b, p);
                using (var pen = new Pen(Theme.Border)) g.DrawPath(pen, p);
            }
        }
    }

    class DropZone : Control
    {
        public bool Highlight;
        bool hover;
        public string Title = "Arraste seus vÃ­deos aqui";
        public string Sub = "ou clique para escolher  Â·  MOV, MKV, AVI, WEBM, WMV, MP4â€¦";
        public DropZone()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand; AllowDrop = true;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.Bg);
            bool on = Highlight || hover;
            var r = new RectangleF(1, 1, Width - 2, Height - 2);
            using (var p = Theme.Round(r, Theme.S(14)))
            {
                using (var b = new SolidBrush(on ? Color.FromArgb(28, 79, 140, 255) : Color.FromArgb(26, 28, 34))) g.FillPath(b, p);
                using (var pen = new Pen(on ? Theme.Accent : Theme.Border, Theme.S(1.6f)))
                {
                    pen.DashStyle = DashStyle.Dash; pen.DashPattern = new float[] { 4f, 3f };
                    g.DrawPath(pen, p);
                }
            }
            // icone: seta para baixo numa bandeja
            float cx = Width / 2f, top = Height / 2f - Theme.S(40);
            Color ic = on ? Theme.Accent : Theme.Muted;
            using (var pen = new Pen(ic, Theme.S(2.4f)))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                g.DrawLine(pen, cx, top, cx, top + Theme.S(20));
                g.DrawLines(pen, new PointF[] { new PointF(cx - Theme.S(8), top + Theme.S(12)), new PointF(cx, top + Theme.S(20)), new PointF(cx + Theme.S(8), top + Theme.S(12)) });
                g.DrawLines(pen, new PointF[] { new PointF(cx - Theme.S(16), top + Theme.S(18)), new PointF(cx - Theme.S(16), top + Theme.S(26)), new PointF(cx + Theme.S(16), top + Theme.S(26)), new PointF(cx + Theme.S(16), top + Theme.S(18)) });
            }
            using (var f1 = new Font("Segoe UI Semibold", 12f))
                TextRenderer.DrawText(g, Title, f1, new Rectangle(0, (int)(top + Theme.S(34)), Width, Theme.S(26)), Theme.Text, TextFormatFlags.HorizontalCenter);
            using (var f2 = new Font("Segoe UI", 9f))
                TextRenderer.DrawText(g, Sub, f2, new Rectangle(0, (int)(top + Theme.S(60)), Width, Theme.S(22)), Theme.Muted, TextFormatFlags.HorizontalCenter);
        }
    }

    enum ItemState { Waiting, Working, Done, Warning, Error, Canceled }

    class QueueItem
    {
        public string Path, Name, OutPath;
        public long SrcSize;
        public ItemState State = ItemState.Waiting;
        public string Status = "Aguardando";
        public double Progress; public bool Cut; public double CutStart, CutDur; public object Tag;
    }

    class QueueView : Control
    {
        public List<QueueItem> Items;
        public object Lock; public string EmptyText = "A fila estÃ¡ vazia. Os vÃ­deos que vocÃª adicionar aparecem aqui.";
        int scroll;
        int hoverIdx = -1;
        public event Action<QueueItem, MouseEventArgs> ItemClicked;
        public event Action<QueueItem> ItemDoubleClicked;
        int ItemH { get { return Theme.S(60); } }
        int Gap { get { return Theme.S(8); } }

        public QueueView()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            AllowDrop = true;
        }
        int ContentH { get { int n; lock (Lock) n = Items.Count; return n == 0 ? 0 : n * (ItemH + Gap) - Gap; } }
        void Clamp() { int max = Math.Max(0, ContentH - Height); if (scroll > max) scroll = max; if (scroll < 0) scroll = 0; }
        protected override void OnMouseWheel(MouseEventArgs e) { scroll -= e.Delta / 120 * Theme.S(50); Clamp(); Invalidate(); base.OnMouseWheel(e); }
        protected override void OnResize(EventArgs e) { Clamp(); base.OnResize(e); }
        protected override void OnMouseEnter(EventArgs e) { Focus(); base.OnMouseEnter(e); }
        int IndexAt(Point p)
        {
            int y = p.Y + scroll; int i = y / (ItemH + Gap);
            if (y % (ItemH + Gap) >= ItemH) return -1;
            int n; lock (Lock) n = Items.Count;
            return i >= 0 && i < n ? i : -1;
        }
        QueueItem At(int i) { lock (Lock) return i >= 0 && i < Items.Count ? Items[i] : null; }
        protected override void OnMouseMove(MouseEventArgs e) { int i = IndexAt(e.Location); if (i != hoverIdx) { hoverIdx = i; Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { hoverIdx = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseUp(MouseEventArgs e) { var it = At(IndexAt(e.Location)); if (it != null && ItemClicked != null) ItemClicked(it, e); base.OnMouseUp(e); }
        protected override void OnMouseDoubleClick(MouseEventArgs e) { var it = At(IndexAt(e.Location)); if (it != null && ItemDoubleClicked != null) ItemDoubleClicked(it); base.OnMouseDoubleClick(e); }
        public void ScrollToBottom() { scroll = int.MaxValue; Clamp(); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Theme.Bg);
            QueueItem[] snap; lock (Lock) snap = Items.ToArray();
            Clamp();
            if (snap.Length == 0)
            {
                using (var f = new Font("Segoe UI", 9.5f))
                    TextRenderer.DrawText(g, EmptyText, f, ClientRectangle, Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            bool overflow = ContentH > Height;
            int w = Width - (overflow ? Theme.S(12) : 0);
            using (var fName = new Font("Segoe UI Semibold", 10f))
            using (var fSmall = new Font("Segoe UI", 8.75f))
            using (var fPct = new Font("Segoe UI Semibold", 10f))
            {
                for (int i = 0; i < snap.Length; i++)
                {
                    int y = i * (ItemH + Gap) - scroll;
                    if (y + ItemH < 0 || y > Height) continue;
                    var it = snap[i];
                    var r = new RectangleF(0.5f, y + 0.5f, w - 1, ItemH - 1);
                    using (var p = Theme.Round(r, Theme.S(10)))
                    {
                        using (var b = new SolidBrush(i == hoverIdx ? Theme.CardHover : Theme.Card)) g.FillPath(b, p);
                        using (var pen = new Pen(Theme.Border)) g.DrawPath(pen, p);
                    }
                    Color sc = Theme.Muted;
                    switch (it.State)
                    {
                        case ItemState.Working: sc = Theme.Accent; break;
                        case ItemState.Done: sc = Theme.Green; break;
                        case ItemState.Warning: sc = Theme.Amber; break;
                        case ItemState.Error: sc = Theme.Red; break;
                    }
                    // icone de estado
                    float d = Theme.S(30), ix = Theme.S(15), iy = y + (ItemH - d) / 2f;
                    using (var pen = new Pen(Color.FromArgb(60, sc), Theme.S(3))) g.DrawEllipse(pen, ix, iy, d, d);
                    if (it.State == ItemState.Working)
                    {
                        float sweep = (float)Math.Max(4, it.Progress * 360);
                        using (var pen = new Pen(sc, Theme.S(3))) { pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; g.DrawArc(pen, ix, iy, d, d, -90, sweep); }
                    }
                    else if (it.State == ItemState.Done || it.State == ItemState.Warning)
                    {
                        using (var b = new SolidBrush(sc)) g.FillEllipse(b, ix, iy, d, d);
                        using (var pen = new Pen(Theme.Bg, Theme.S(2.6f)))
                        {
                            pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                            g.DrawLines(pen, new PointF[] { new PointF(ix + d * 0.28f, iy + d * 0.52f), new PointF(ix + d * 0.44f, iy + d * 0.67f), new PointF(ix + d * 0.72f, iy + d * 0.36f) });
                        }
                    }
                    else if (it.State == ItemState.Error || it.State == ItemState.Canceled)
                    {
                        using (var pen = new Pen(sc, Theme.S(2.6f)))
                        {
                            pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                            float a = d * 0.34f, c1 = ix + d / 2, c2 = iy + d / 2;
                            g.DrawLine(pen, c1 - a / 2, c2 - a / 2, c1 + a / 2, c2 + a / 2);
                            g.DrawLine(pen, c1 + a / 2, c2 - a / 2, c1 - a / 2, c2 + a / 2);
                        }
                    }
                    int tx = Theme.S(58), rightW = Theme.S(90);
                    TextRenderer.DrawText(g, it.Name, fName, new Rectangle(tx, y + Theme.S(10), w - tx - rightW, Theme.S(22)), Theme.Text, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(g, it.Status, fSmall, new Rectangle(tx, y + Theme.S(32), w - tx - Theme.S(16), Theme.S(20)), it.State == ItemState.Error ? Theme.Red : (it.State == ItemState.Warning ? Theme.Amber : Theme.Muted), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    string right = it.State == ItemState.Working ? ((int)(it.Progress * 100)).ToString() + "%" : (it.State == ItemState.Waiting && it.SrcSize > 0 ? MainForm.FmtSize(it.SrcSize) : "");
                    TextRenderer.DrawText(g, right, it.State == ItemState.Working ? fPct : fSmall, new Rectangle(w - rightW - Theme.S(14), y + Theme.S(10), rightW, Theme.S(22)), it.State == ItemState.Working ? Theme.Accent : Theme.Muted, TextFormatFlags.Right);
                    if (it.State == ItemState.Working)
                    {
                        float bx = tx, bw = w - tx - Theme.S(16), by = y + ItemH - Theme.S(7);
                        using (var b = new SolidBrush(Theme.Off)) using (var p = Theme.Round(new RectangleF(bx, by, bw, Theme.S(3)), Theme.S(1.5f))) g.FillPath(b, p);
                        if (it.Progress > 0.005)
                            using (var b = new SolidBrush(Theme.Accent)) using (var p = Theme.Round(new RectangleF(bx, by, (float)(bw * it.Progress), Theme.S(3)), Theme.S(1.5f))) g.FillPath(b, p);
                    }
                }
            }
            if (overflow)
            {
                float trackH = Height, thumbH = Math.Max(Theme.S(30), trackH * Height / ContentH);
                float thumbY = (trackH - thumbH) * scroll / Math.Max(1, ContentH - Height);
                using (var b = new SolidBrush(Theme.Border)) using (var p = Theme.Round(new RectangleF(Width - Theme.S(5), thumbY, Theme.S(4), thumbH), Theme.S(2))) g.FillPath(b, p);
            }
        }
    }

    // ---------- Informacoes do video ----------

    class Probe
    {
        public double Duration;
        public string VCodec = "", ACodec = "", Transfer = "";
        public int W, H;
        public double Fps = 30;
        public bool HasVideo, HasAudio;
        public bool IsHdr { get { return Transfer == "smpte2084" || Transfer == "arib-std-b67"; } }
    }

    // ---------- Janela principal ----------

    class MainForm : Form
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);

        static readonly string[] MediaExt = { ".mov", ".mp4", ".m4v", ".mkv", ".avi", ".wmv", ".flv", ".webm", ".3gp", ".mts", ".m2ts", ".mpg", ".mpeg", ".ts", ".vob", ".ogv", ".mp3", ".wav", ".m4a", ".aac", ".flac", ".ogg", ".opus", ".wma", ".aiff", ".amr" };

        readonly List<QueueItem> items = new List<QueueItem>();
        readonly object lk = new object();
        DropZone drop; CardPanel card; QueueView queue;
        Toggle tgLimit, tgGpu, tgRes; NumBox numMB; Label lblMB, lblOutTitle, lblOut, lblSummary;
        Segmented segQ, segG, segPar, tabs; FormatPicker fmtPick; Label lblQ, lblFmt, lblPar, lblStart, lblEnd; bool showBadge = true;
        LinkLabel lnkVer; UpdateInfo upd; bool updBusy; Toggle tgCut; FlatButton btnTl; InputBox tbStart, tbEnd; DownloadPage dlPage;
        bool optCut; double optCutStart, optCutEnd; int optPar, optG;
        LinkLabel lnkOut, lnkOutReset;
        FlatButton btnGo, btnClear;
        ToolTip tips = new ToolTip();

        string ffmpeg, ffprobe;
        string gpuEncoder; string gpuLabel = "Detectando GPUâ€¦";
        string outDir = "";
        volatile bool running, cancelAll, autoStart, autoUpdate;
        readonly List<Process> procs = new List<Process>(); int activeWorkers;
        DateTime lastPaint = DateTime.MinValue;

        // opcoes congeladas ao iniciar
        bool optLimit, optGpu, optRes; decimal optMB; int optQ; Fmt optFmt = Formats.All[0];

        static string ConfigPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ConversorMP4", "config.ini"); } }

        public MainForm()
        {
            Text = "Conversor MP4";
            BackColor = Theme.Bg; ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(Theme.S(780), Theme.S(720));
            MinimumSize = new Size(Theme.S(760), Theme.S(640));
            DoubleBuffered = true;
            AllowDrop = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            drop = new DropZone();
            drop.Click += delegate { PickFiles(); };

            card = new CardPanel();
            tgLimit = new Toggle { Text = "Limitar tamanho do arquivo final" };
            numMB = new NumBox { Font = new Font("Segoe UI", 10f) };
            lblMB = new Label { Text = "MB", ForeColor = Theme.Muted, BackColor = Theme.Card, AutoSize = true };
            tgGpu = new Toggle { Text = "Acelerar com a placa de vÃ­deo (GPU)", Checked = true, Enabled = false };
            tgRes = new Toggle { Text = "Reduzir resoluÃ§Ã£o se o limite for apertado", Checked = true };
            lblOutTitle = new Label { Text = "Salvar em:", ForeColor = Theme.Muted, BackColor = Theme.Card, AutoSize = true };
            lblOut = new Label { ForeColor = Theme.Text, BackColor = Theme.Card, AutoEllipsis = true };
            lnkOut = MakeLink("alterar"); lnkOut.LinkClicked += delegate { PickOutDir(); };
            lnkOutReset = MakeLink("usar a pasta do original"); lnkOutReset.LinkClicked += delegate { outDir = ""; UpdateOut(); };
            tgLimit.CheckedChanged += delegate { numMB.Enabled = tgLimit.Checked; tgRes.Enabled = tgLimit.Checked; };
            fmtPick = new FormatPicker { Font = new Font("Segoe UI", 9.5f) };
            lblFmt = new Label { Text = "Converter para:", ForeColor = Theme.Muted, BackColor = Theme.Card, AutoSize = true };
            segQ = new Segmented { Font = new Font("Segoe UI", 9.25f), Options = new[] { "128 kbps", "192 kbps", "256 kbps", "320 kbps" }, Selected = 1 };
            lblQ = new Label { Text = "Qualidade do Ã¡udio:", ForeColor = Theme.Muted, BackColor = Theme.Card, AutoSize = true };
            tips.SetToolTip(segQ, "Com o limite de tamanho ligado, esta Ã© a qualidade mÃ¡xima: o programa sÃ³ reduz se precisar para caber no limite.\n128 kbps = boa para voz  Â·  192 kbps = boa para mÃºsica  Â·  320 kbps = mÃ¡xima");
            card.Controls.AddRange(new Control[] { lblFmt, fmtPick, tgLimit, numMB, lblMB, tgGpu, tgRes, lblQ, segQ, lblOutTitle, lblOut, lnkOut, lnkOutReset });

            tips.SetToolTip(tgLimit, "O programa calcula a melhor qualidade possÃ­vel para o vÃ­deo caber no tamanho escolhido.\nÃštil para WhatsApp (atÃ© 100 MB em vÃ­deo), Discord (10 MB), e-mail (25 MB)â€¦");
            tips.SetToolTip(tgRes, "Com pouco espaÃ§o, um vÃ­deo 720p nÃ­tido fica melhor do que um 1080p cheio de blocos.\nO programa sÃ³ reduz quando realmente compensa.");
            tips.SetToolTip(tgGpu, "Usa o codificador de vÃ­deo da placa (NVIDIA NVENC, Intel Quick Sync ou AMD).\nBem mais rÃ¡pido. Se falhar, o programa usa a CPU automaticamente.");

            tgCut = new Toggle { Text = "Cortar trecho" };
            lblStart = new Label { Text = "de", ForeColor = Theme.Muted, BackColor = Theme.Card, AutoSize = true };
            tbStart = new InputBox { Font = new Font("Segoe UI", 10f), Centered = true, AllowedChars = "0123456789:.,", Cue = "0:00" };
            lblEnd = new Label { Text = "atÃ©", ForeColor = Theme.Muted, BackColor = Theme.Card, AutoSize = true };
            tbEnd = new InputBox { Font = new Font("Segoe UI", 10f), Centered = true, AllowedChars = "0123456789:.,", Cue = "o fim" };
            lblPar = new Label { Text = "Ao mesmo tempo:", ForeColor = Theme.Muted, BackColor = Theme.Card, AutoSize = true };
            segPar = new Segmented { Font = new Font("Segoe UI Semibold", 9.5f), Options = new[] { "1", "2", "3" } };
            segG = new Segmented { Font = new Font("Segoe UI", 9.25f), Options = new[] { "Leve", "Normal", "Alta" }, Selected = 1 };
            tbStart.Enabled = tbEnd.Enabled = false;
            btnTl = new FlatButton { Text = "Linha do tempoâ€¦", Font = new Font("Segoe UI", 9.5f), Enabled = false };
            btnTl.Click += delegate { OpenTimeline(); };
            tgCut.CheckedChanged += delegate { tbStart.Enabled = tbEnd.Enabled = btnTl.Enabled = tgCut.Checked; };
            tips.SetToolTip(tgCut, "Converte sÃ³ um pedaÃ§o do arquivo. Escreva os tempos como 1:30 (minutos:segundos), 0:01:30 ou sÃ³ em segundos.\nO corte vale para todos os arquivos da fila.");
            tips.SetToolTip(segPar, "Quantos arquivos converter ao mesmo tempo. Ajuda com a GPU ou com arquivos pequenos; sÃ³ na CPU nÃ£o deixa mais rÃ¡pido.");
            tips.SetToolTip(segG, "Leve: 320 px, 10 quadros/s  Â·  Normal: 480 px, 12 quadros/s  Â·  Alta: 640 px, 15 quadros/s");
            card.Controls.AddRange(new Control[] { btnTl, tgCut, lblStart, tbStart, lblEnd, tbEnd, lblPar, segPar, segG });
            tabs = new Segmented { Font = new Font("Segoe UI Semibold", 10f), Options = new[] { "Converter", "Baixar da internet" }, Backdrop = Theme.Bg };
            tabs.SelectedChanged += delegate { ShowTab(); };
            dlPage = new DownloadPage { Visible = false };
            lnkVer = new LinkLabel { Text = "v" + Updater.Version + "  Â·  verificar atualizaÃ§Ã£o", AutoSize = true, BackColor = Theme.Bg, ForeColor = Theme.Muted, LinkColor = Theme.Muted, ActiveLinkColor = Theme.Accent, VisitedLinkColor = Theme.Muted, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 8.75f) };
            lnkVer.LinkClicked += delegate { OnUpdateClick(); };
            queue = new QueueView { Items = items, Lock = lk };
            queue.ItemDoubleClicked += OpenItemFolder;
            queue.ItemClicked += QueueClick;

            btnClear = new FlatButton { Text = "Limpar concluÃ­dos", Font = new Font("Segoe UI", 9.5f) };
            btnClear.Click += delegate { ClearFinished(); };
            btnGo = new FlatButton { Text = "Converter", Primary = true, Font = new Font("Segoe UI Semibold", 10.5f) };
            btnGo.Click += delegate { if (running) Cancel(); else StartWork(); };
            lblSummary = new Label { ForeColor = Theme.Muted, BackColor = Theme.Bg, TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true };

            Controls.AddRange(new Control[] { drop, card, queue, btnClear, btnGo, lblSummary, dlPage, tabs, lnkVer });

            foreach (Control c in new Control[] { this, drop, queue, card })
            {
                c.AllowDrop = true;
                c.DragEnter += OnDragEnter; c.DragLeave += OnDragLeave; c.DragDrop += OnDragDrop;
            }

            LoadConfig();
            numMB.Enabled = tgLimit.Checked; tgRes.Enabled = tgLimit.Checked;
            dlPage.ApplySettings(); ApplyMode(); fmtPick.SelectedChanged += delegate { ApplyMode(); };
            UpdateOut(); UpdateSummary();
            DoLayout();
        }

        void ApplyMode()
        {
            var f = fmtPick.Selected;
            bool gif = f.Key == "gif";
            showBadge = f.Video && f.Key != "webm" && !gif;
            tgRes.Visible = f.Video && !gif; tgGpu.Visible = showBadge;
            lblQ.Visible = !f.Video || gif; segQ.Visible = !f.Video && f.Lossy; segG.Visible = gif;
            lblQ.Text = gif ? "Qualidade do GIF:" : (f.Lossy ? "Qualidade do Ã¡udio:" : "Sem perda de qualidade (o arquivo fica grande).");
            tgLimit.Text = f.Lossy ? "Limitar tamanho do arquivo final" : "Limite de tamanho indisponÃ­vel neste formato";
            tgLimit.Enabled = f.Lossy; numMB.Enabled = f.Lossy && tgLimit.Checked; tgRes.Enabled = f.Lossy && tgLimit.Checked;
            drop.Title = f.Video ? "Arraste seus vÃ­deos aqui" : "Arraste vÃ­deos ou Ã¡udios aqui";
            drop.Sub = gif ? "ou clique para escolher  Â·  cada vÃ­deo vira um GIF animado (sem som)"
                           : (f.Video ? "ou clique para escolher  Â·  MOV, MKV, AVI, WEBM, WMV, MP4â€¦" : "ou clique para escolher  Â·  extrai o Ã¡udio de vÃ­deos ou converte WAV, M4A, FLACâ€¦");
            drop.Invalidate(); Invalidate();
        }

void PlaceVer() { lnkVer.Location = new Point(ClientSize.Width - Theme.S(28) - lnkVer.Width, Theme.S(98)); }

        void SetUpdate(UpdateInfo u)
        {
            upd = u;
            if (u.Newer) { lnkVer.Text = "v" + Updater.Version + "  Â·  nova versÃ£o " + u.Tag + " disponÃ­vel: atualizar"; lnkVer.LinkColor = Theme.Green; lnkVer.ForeColor = Theme.Green; }
            else { lnkVer.Text = "v" + Updater.Version + "  Â·  vocÃª estÃ¡ na versÃ£o mais recente"; }
            PlaceVer();
        }

        void OnUpdateClick()
        {
            if (updBusy) return;
            if (upd == null || !upd.Newer)
            {
                updBusy = true; lnkVer.Text = "verificandoâ€¦"; PlaceVer();
                ThreadPool.QueueUserWorkItem(delegate
                {
                    string er; var u = Updater.Check(out er);
                    BeginInvoke((MethodInvoker)delegate
                    {
                        updBusy = false;
                        if (u == null) { lnkVer.Text = "v" + Updater.Version + "  Â·  verificar atualizaÃ§Ã£o"; PlaceVer(); MessageBox.Show(this, er, "AtualizaÃ§Ã£o", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                        SetUpdate(u);
                        if (!u.Newer) MessageBox.Show(this, "VocÃª jÃ¡ estÃ¡ na versÃ£o mais recente (v" + Updater.Version + ").", "AtualizaÃ§Ã£o", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        else OnUpdateClick();
                    });
                });
                return;
            }
            if (running || dlPage.IsBusy)
            {
                MessageBox.Show(this, "HÃ¡ conversÃµes ou downloads em andamento. Espere terminarem para atualizar.", "AtualizaÃ§Ã£o", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!autoUpdate && MessageBox.Show(this, "Atualizar da versÃ£o " + Updater.Version + " para " + upd.Tag + "?\n\nO programa baixa a versÃ£o nova, troca o arquivo e abre de novo sozinho. Suas configuraÃ§Ãµes sÃ£o mantidas.", "AtualizaÃ§Ã£o", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            updBusy = true; var u2 = upd;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string er;
                var file = Updater.Download(u2, delegate(int pc) { BeginInvoke((MethodInvoker)delegate { lnkVer.Text = "baixando atualizaÃ§Ã£oâ€¦ " + pc + "%"; PlaceVer(); }); }, out er);
                BeginInvoke((MethodInvoker)delegate
                {
                    if (file == null || !Updater.Apply(file, out er))
                    {
                        updBusy = false; SetUpdate(u2);
                        MessageBox.Show(this, er, "AtualizaÃ§Ã£o", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    SaveConfig(); Environment.Exit(0);
                });
            });
        }

        void OpenTimeline()
        {
            QueueItem it;
            lock (lk) it = items.FirstOrDefault(x => x.State == ItemState.Waiting) ?? items.FirstOrDefault();
            if (it == null || !File.Exists(it.Path))
            {
                MessageBox.Show(this, "Adicione um vÃ­deo ou Ã¡udio Ã  fila primeiro. A linha do tempo mostra o arquivo para vocÃª escolher o trecho.", "Cortar trecho", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (ffmpeg == null || ffprobe == null) { MessageBox.Show(this, "O ffmpeg ainda nÃ£o foi encontrado.", "Cortar trecho", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            Cursor = Cursors.WaitCursor;
            Probe pr;
            try { pr = ProbeFile(it.Path); } finally { Cursor = Cursors.Default; }
            if (pr == null || pr.Duration <= 0.5) { MessageBox.Show(this, "NÃ£o consegui ler a duraÃ§Ã£o deste arquivo.", "Cortar trecho", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            double cs, ce;
            if (!ParseTime(tbStart.Value, out cs, true)) cs = 0;
            if (!ParseTime(tbEnd.Value, out ce, true)) ce = 0;
            using (var dlg = new TrimDialog(ffmpeg, it.Path, pr.Duration, pr.HasVideo, cs, ce))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                tbStart.Value = dlg.ResStart < 0.05 ? "" : dlg.ResStart.ToString("0.0", CultureInfo.InvariantCulture);
                tbEnd.Value = dlg.ResEnd >= pr.Duration - 0.05 ? "" : dlg.ResEnd.ToString("0.0", CultureInfo.InvariantCulture);
            }
        }

        void ShowTab()
        {
            bool dl = tabs.Selected == 1;
            foreach (Control c in new Control[] { drop, card, queue, btnClear, btnGo, lblSummary }) c.Visible = !dl;
            dlPage.Visible = dl;
            Invalidate();
        }

        public static bool ParseTime(string s, out double v, bool emptyIsZero)
        {
            v = 0; s = (s ?? "").Trim().Replace(',', '.');
            if (s == "") return emptyIsZero;
            var parts = s.Split(':');
            if (parts.Length > 3) return false;
            double total = 0;
            foreach (var part in parts)
            {
                double d;
                if (!double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out d) || d < 0) return false;
                total = total * 60 + d;
            }
            v = total; return true;
        }

        LinkLabel MakeLink(string t)
        {
            return new LinkLabel { Text = t, AutoSize = true, BackColor = Theme.Card, LinkColor = Theme.Accent, ActiveLinkColor = Theme.AccentHover, VisitedLinkColor = Theme.Accent, LinkBehavior = LinkBehavior.HoverUnderline };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int on = 1;
            try { if (DwmSetWindowAttribute(Handle, 20, ref on, 4) != 0) DwmSetWindowAttribute(Handle, 19, ref on, 4); } catch { }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Updater.Cleanup();
            ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(2500); string er; var u = Updater.Check(out er); if (u != null) BeginInvoke((MethodInvoker)delegate { SetUpdate(u); }); });
            ffmpeg = FindTool("ffmpeg"); ffprobe = FindTool("ffprobe");
            if (ffmpeg == null || ffprobe == null)
            {
                gpuLabel = "ffmpeg ausente"; Invalidate();
                var r = MessageBox.Show(this, "Este programa usa o ffmpeg (gratuito) para converter os vÃ­deos, mas ele nÃ£o foi encontrado.\n\nQuer instalar agora pelo winget? Uma janela vai abrir e, quando terminar, Ã© sÃ³ abrir o Conversor de novo.", "ffmpeg nÃ£o encontrado", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (r == DialogResult.Yes)
                {
                    try { Process.Start("cmd.exe", "/c winget install --id Gyan.FFmpeg -e --accept-source-agreements --accept-package-agreements & pause"); } catch { }
                }
                return;
            }
            var t = new Thread(DetectGpu) { IsBackground = true }; t.Start();
            // arquivos passados na linha de comando (arrastar sobre o .exe)
            var all = Environment.GetCommandLineArgs().Skip(1).ToArray();
            var args = all.Where(a => !a.StartsWith("--")).ToArray();
            autoStart = all.Contains("--iniciar") && args.Length > 0; // abre e ja converte (usado em testes e atalhos)
            foreach (var a in all)
            {
                if (a == "--atualizar") { autoUpdate = true; var tu = new System.Windows.Forms.Timer { Interval = 6000 }; tu.Tick += delegate { tu.Stop(); OnUpdateClick(); }; tu.Start(); }
                if (a == "--linhadotempo") { var tm = new System.Windows.Forms.Timer { Interval = 2500 }; tm.Tick += delegate { tm.Stop(); tgCut.Checked = true; OpenTimeline(); }; tm.Start(); }
                if (a.StartsWith("--corte=")) { var cp = a.Substring(8).Split(','); tgCut.Checked = true; tbStart.Value = cp[0]; if (cp.Length > 1) tbEnd.Value = cp[1]; }
                if (a.StartsWith("--baixar=")) { tabs.Selected = 1; dlPage.Enqueue(a.Substring(9)); }
            }
            if (args.Length > 0) AddPaths(args);
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); DoLayout(); Invalidate(); }

        void DoLayout()
        {
            if (drop == null || tabs == null || dlPage == null) return;
            int W = ClientSize.Width, H = ClientSize.Height, m = Theme.S(28);
            lnkVer.Location = new Point(W - m - lnkVer.Width, Theme.S(98));
            tabs.Bounds = new Rectangle(m, Theme.S(80), Theme.S(340), Theme.S(38));
            int top = Theme.S(128);
            dlPage.Bounds = new Rectangle(0, top, W, Math.Max(10, H - top));
            drop.Bounds = new Rectangle(m, top, W - 2 * m, Theme.S(88));
            card.Bounds = new Rectangle(m, top + Theme.S(98), W - 2 * m, Theme.S(216));
            int cw = card.Width, pad = Theme.S(18);
            // linha 0: formato de saida
            lblFmt.Location = new Point(pad, Theme.S(12) + (Theme.S(38) - lblFmt.Height) / 2);
            fmtPick.Bounds = new Rectangle(lblFmt.Right + Theme.S(14), Theme.S(12), Math.Max(Theme.S(200), cw - lblFmt.Right - Theme.S(14) - pad), Theme.S(38));
            // linha 1: limite de tamanho + conversoes simultaneas
            int r1 = Theme.S(58), r2 = Theme.S(98), r3 = Theme.S(138);
            tgLimit.Bounds = new Rectangle(pad, r1, Theme.S(290), Theme.S(30));
            numMB.Bounds = new Rectangle(pad + Theme.S(296), r1 + Theme.S(1), Theme.S(80), Theme.S(28));
            lblMB.Location = new Point(numMB.Right + Theme.S(6), r1 + (Theme.S(30) - lblMB.Height) / 2);
            segPar.Bounds = new Rectangle(cw - pad - Theme.S(120), r1, Theme.S(120), Theme.S(30));
            lblPar.Location = new Point(segPar.Left - lblPar.Width - Theme.S(10), r1 + (Theme.S(30) - lblPar.Height) / 2);
            // linha 2: opcoes do formato
            tgRes.Bounds = new Rectangle(pad, r2, Math.Min(Theme.S(340), cw / 2 - pad), Theme.S(30));
            tgGpu.Bounds = new Rectangle(Math.Max(pad + Theme.S(350), cw / 2), r2, cw - Math.Max(pad + Theme.S(350), cw / 2) - pad, Theme.S(30));
            lblQ.Location = new Point(pad, r2 + (Theme.S(30) - lblQ.Height) / 2);
            segQ.Bounds = new Rectangle(lblQ.Right + Theme.S(14), r2, Theme.S(340), Theme.S(30));
            segG.Bounds = new Rectangle(lblQ.Right + Theme.S(14), r2, Theme.S(260), Theme.S(30));
            // linha 3: cortar trecho
            tgCut.Bounds = new Rectangle(pad, r3, Theme.S(180), Theme.S(30));
            lblStart.Location = new Point(tgCut.Right + Theme.S(14), r3 + (Theme.S(30) - lblStart.Height) / 2);
            tbStart.Bounds = new Rectangle(lblStart.Right + Theme.S(8), r3 + Theme.S(1), Theme.S(84), Theme.S(28));
            lblEnd.Location = new Point(tbStart.Right + Theme.S(14), r3 + (Theme.S(30) - lblEnd.Height) / 2);
            tbEnd.Bounds = new Rectangle(lblEnd.Right + Theme.S(8), r3 + Theme.S(1), Theme.S(84), Theme.S(28));
            btnTl.Bounds = new Rectangle(tbEnd.Right + Theme.S(16), r3, Theme.S(150), Theme.S(30));
            // linha 4: pasta de destino
            int y3 = Theme.S(182);
            lblOutTitle.Location = new Point(pad, y3);
            int linksW = lnkOut.Width + (lnkOutReset.Visible ? lnkOutReset.Width + Theme.S(10) : 0);
            lblOut.Bounds = new Rectangle(lblOutTitle.Right + Theme.S(4), y3, Math.Max(Theme.S(60), cw - lblOutTitle.Right - Theme.S(4) - linksW - pad - Theme.S(10)), lblOutTitle.Height);
            lnkOut.Location = new Point(lblOut.Right + Theme.S(8), y3);
            lnkOutReset.Location = new Point(lnkOut.Right + Theme.S(10), y3);

            int qy = card.Bottom + Theme.S(12);
            queue.Bounds = new Rectangle(m, qy, W - 2 * m, Math.Max(Theme.S(60), H - qy - Theme.S(78)));
            int by = H - Theme.S(60);
            btnClear.Bounds = new Rectangle(m, by, Theme.S(150), Theme.S(42));
            btnGo.Bounds = new Rectangle(W - m - Theme.S(170), by, Theme.S(170), Theme.S(42));
            lblSummary.Bounds = new Rectangle(btnClear.Right + Theme.S(10), by, btnGo.Left - btnClear.Right - Theme.S(20), Theme.S(42));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            int m = Theme.S(28);
            // logo
            var logo = new RectangleF(m, Theme.S(24), Theme.S(44), Theme.S(44));
            using (var p = Theme.Round(logo, Theme.S(11)))
            using (var b = new LinearGradientBrush(logo, Color.FromArgb(94, 150, 255), Color.FromArgb(124, 92, 255), 45f)) g.FillPath(b, p);
            using (var b = new SolidBrush(Color.White))
            {
                float cx = logo.X + logo.Width / 2 + Theme.S(2), cy = logo.Y + logo.Height / 2, s = Theme.S(10);
                g.FillPolygon(b, new PointF[] { new PointF(cx - s * 0.8f, cy - s), new PointF(cx + s, cy), new PointF(cx - s * 0.8f, cy + s) });
            }
            using (var f = new Font("Segoe UI Semibold", 16f))
                TextRenderer.DrawText(g, "Conversor de VÃ­deo e Ãudio", f, new Point(m + Theme.S(56), Theme.S(18)), Theme.Text);
            using (var f = new Font("Segoe UI", 9.5f))
                TextRenderer.DrawText(g, "Converta vÃ­deos e Ã¡udios para vÃ¡rios formatos, com controle de tamanho", f, new Point(m + Theme.S(58), Theme.S(50)), Theme.Muted);
            // selo da GPU
            if (showBadge && tabs.Selected == 0) using (var f = new Font("Segoe UI Semibold", 8.75f))
            {
                string t = gpuLabel;
                var sz = TextRenderer.MeasureText(t, f);
                var r = new RectangleF(ClientSize.Width - m - sz.Width - Theme.S(30), Theme.S(32), sz.Width + Theme.S(30), Theme.S(28));
                Color c = gpuEncoder != null ? Theme.Green : Theme.Muted;
                using (var p = Theme.Round(r, r.Height / 2))
                {
                    using (var b = new SolidBrush(Color.FromArgb(30, c))) g.FillPath(b, p);
                    using (var pen = new Pen(Color.FromArgb(90, c))) g.DrawPath(pen, p);
                }
                using (var b = new SolidBrush(c)) g.FillEllipse(b, r.X + Theme.S(11), r.Y + r.Height / 2 - Theme.S(3.5f), Theme.S(7), Theme.S(7));
                TextRenderer.DrawText(g, t, f, new Rectangle((int)r.X + Theme.S(22), (int)r.Y, sz.Width + Theme.S(4), (int)r.Height), c, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            }
        }

        // ---------- arquivos ----------

        void OnDragEnter(object s, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) { e.Effect = DragDropEffects.Copy; drop.Highlight = true; drop.Invalidate(); }
        }
        void OnDragLeave(object s, EventArgs e) { drop.Highlight = false; drop.Invalidate(); }
        void OnDragDrop(object s, DragEventArgs e)
        {
            drop.Highlight = false; drop.Invalidate();
            var files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null) AddPaths(files);
        }

        void PickFiles()
        {
            using (var d = new OpenFileDialog())
            {
                d.Multiselect = true; d.Title = "Escolha os arquivos";
                d.Filter = "VÃ­deos e Ã¡udios|" + string.Join(";", MediaExt.Select(x => "*" + x)) + "|Todos os arquivos|*.*";
                if (d.ShowDialog(this) == DialogResult.OK) AddPaths(d.FileNames);
            }
        }

        void PickOutDir()
        {
            using (var d = new FolderBrowserDialog())
            {
                d.Description = "Onde salvar os vÃ­deos convertidos?";
                if (outDir != "" && Directory.Exists(outDir)) d.SelectedPath = outDir;
                if (d.ShowDialog(this) == DialogResult.OK) { outDir = d.SelectedPath; UpdateOut(); }
            }
        }

        void UpdateOut()
        {
            lblOut.Text = outDir == "" ? "a mesma pasta de cada vÃ­deo original" : outDir;
            lnkOutReset.Visible = outDir != "";
            DoLayout();
        }

        void AddPaths(IEnumerable<string> paths)
        {
            int added = 0;
            foreach (var p in paths)
            {
                IEnumerable<string> files;
                if (Directory.Exists(p))
                {
                    try { files = Directory.EnumerateFiles(p, "*", SearchOption.AllDirectories).Where(f => MediaExt.Contains(Path.GetExtension(f).ToLowerInvariant())).ToList(); }
                    catch { continue; }
                }
                else if (File.Exists(p)) files = new[] { p };
                else continue;
                foreach (var f in files)
                {
                    lock (lk)
                    {
                        if (items.Any(x => string.Equals(x.Path, f, StringComparison.OrdinalIgnoreCase) && (x.State == ItemState.Waiting || x.State == ItemState.Working))) continue;
                        long sz = 0; try { sz = new FileInfo(f).Length; } catch { }
                        items.Add(new QueueItem { Path = f, Name = Path.GetFileName(f), SrcSize = sz });
                        added++;
                    }
                }
            }
            if (added > 0) queue.ScrollToBottom();
            UpdateSummary(); queue.Invalidate();
        }

        void ClearFinished()
        {
            lock (lk)
            {
                int removed = items.RemoveAll(x => x.State != ItemState.Waiting && x.State != ItemState.Working);
                if (removed == 0 && !running) items.Clear(); // nada concluido: limpa a fila inteira
            }
            UpdateSummary(); queue.Invalidate();
        }

        void QueueClick(QueueItem it, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right) return;
            var menu = new ContextMenuStrip();
            menu.Renderer = new ToolStripProfessionalRenderer(new DarkColors());
            menu.BackColor = Theme.Card; menu.ForeColor = Theme.Text;
            if (it.OutPath != null && File.Exists(it.OutPath))
            {
                menu.Items.Add("Abrir arquivo convertido", null, delegate { try { Process.Start(it.OutPath); } catch { } });
                menu.Items.Add("Mostrar na pasta", null, delegate { OpenItemFolder(it); });
            }
            menu.Items.Add("Mostrar original na pasta", null, delegate { try { Process.Start("explorer.exe", "/select,\"" + it.Path + "\""); } catch { } });
            if (it.State != ItemState.Working)
                menu.Items.Add("Remover da fila", null, delegate { lock (lk) items.Remove(it); UpdateSummary(); queue.Invalidate(); });
            if (it.State == ItemState.Error || it.State == ItemState.Canceled || it.State == ItemState.Done || it.State == ItemState.Warning)
                menu.Items.Add("Converter de novo", null, delegate { it.State = ItemState.Waiting; it.Status = "Aguardando"; it.Progress = 0; UpdateSummary(); queue.Invalidate(); });
            foreach (ToolStripItem mi in menu.Items) mi.ForeColor = Theme.Text;
            menu.Show(queue, e.Location);
        }

        void OpenItemFolder(QueueItem it)
        {
            string p = it.OutPath != null && File.Exists(it.OutPath) ? it.OutPath : it.Path;
            try { Process.Start("explorer.exe", "/select,\"" + p + "\""); } catch { }
        }

        void UpdateSummary()
        {
            int wait, done, err;
            lock (lk)
            {
                wait = items.Count(x => x.State == ItemState.Waiting);
                done = items.Count(x => x.State == ItemState.Done || x.State == ItemState.Warning);
                err = items.Count(x => x.State == ItemState.Error);
            }
            var parts = new List<string>();
            if (wait > 0) parts.Add(wait + (wait == 1 ? " na fila" : " na fila"));
            if (done > 0) parts.Add(done + (done == 1 ? " concluÃ­do" : " concluÃ­dos"));
            if (err > 0) parts.Add(err + (err == 1 ? " com erro" : " com erro"));
            lblSummary.Text = string.Join("  Â·  ", parts);
            if (!running) btnGo.Enabled = wait > 0 && ffmpeg != null;
        }

        // ---------- conversao ----------

        void StartWork()
        {
            if (ffmpeg == null) return;
            optLimit = tgLimit.Checked; optMB = numMB.Value; optGpu = tgGpu.Checked && gpuEncoder != null; optRes = tgRes.Checked;
            optFmt = fmtPick.Selected; optQ = new[] { 128, 192, 256, 320 }[segQ.Selected];
            optLimit = optLimit && optFmt.Lossy; optGpu = optGpu && optFmt.Video && optFmt.Key != "webm";
            optPar = segPar.Selected + 1; optG = segG.Selected;
            optCut = tgCut.Checked; optCutStart = 0; optCutEnd = 0;
            if (optCut)
            {
                double cs, ce = 0;
                if (!ParseTime(tbStart.Value, out cs, true) || !ParseTime(tbEnd.Value, out ce, true))
                {
                    MessageBox.Show(this, "NÃ£o entendi o tempo do corte. Use o formato 1:30 (minutos:segundos), 0:01:30 (com horas) ou sÃ³ os segundos, como 90.", "Cortar trecho", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (ce > 0 && ce <= cs)
                {
                    MessageBox.Show(this, "O fim do corte precisa ser depois do inÃ­cio.", "Cortar trecho", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                optCutStart = cs; optCutEnd = ce;
            }
            if (outDir != "" && !Directory.Exists(outDir))
            {
                MessageBox.Show(this, "A pasta de destino nÃ£o existe mais:\n" + outDir, "Conversor MP4", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            SaveConfig();
            running = true; cancelAll = false;
            btnGo.Text = "Cancelar"; btnGo.Primary = false; btnGo.Enabled = true; btnGo.Invalidate();
            SetOptionsEnabled(false);
            activeWorkers = optPar;
            for (int wi = 0; wi < optPar; wi++) { var t = new Thread(Worker) { IsBackground = true }; t.Start(); }
        }

        void SetOptionsEnabled(bool on)
        {
            tgLimit.Enabled = on && fmtPick.Selected.Lossy; numMB.Enabled = on && fmtPick.Selected.Lossy && tgLimit.Checked; tgRes.Enabled = on && fmtPick.Selected.Lossy && tgLimit.Checked;
            fmtPick.Enabled = on; segQ.Enabled = on;
            tgGpu.Enabled = on && gpuEncoder != null; lnkOut.Enabled = on; lnkOutReset.Enabled = on;
        }

        void Cancel()
        {
            cancelAll = true;
            lock (procs) { foreach (var pr in procs.ToArray()) { try { if (!pr.HasExited) pr.Kill(); } catch { } } }
        }

        void Worker()
        {
            while (!cancelAll)
            {
                QueueItem it;
                lock (lk) { it = items.FirstOrDefault(x => x.State == ItemState.Waiting); if (it != null) { it.State = ItemState.Working; it.Progress = 0; } }
                if (it == null) break;
                try { ProcessItem(it); }
                catch (Exception ex) { it.State = ItemState.Error; it.Status = "Erro: " + ex.Message; }
                Ui(delegate { UpdateSummary(); queue.Invalidate(); });
            }
            if (Interlocked.Decrement(ref activeWorkers) > 0) return;
            running = false;
            Ui(delegate
            {
                btnGo.Text = "Converter"; btnGo.Primary = true; btnGo.Invalidate();
                SetOptionsEnabled(true); UpdateSummary(); queue.Invalidate();
                if (!cancelAll) { try { System.Media.SystemSounds.Asterisk.Play(); } catch { } FlashWindow(); }
            });
        }

        [DllImport("user32.dll")] static extern bool FlashWindow(IntPtr hwnd, bool invert);
        void FlashWindow() { if (!ContainsFocus) FlashWindow(Handle, true); }

        void Ui(MethodInvoker a) { try { if (IsHandleCreated) BeginInvoke(a); } catch { } }
        void Refresh(QueueItem it, bool force)
        {
            if (!force && (DateTime.Now - lastPaint).TotalMilliseconds < 100) return;
            lastPaint = DateTime.Now;
            Ui(delegate { queue.Invalidate(); });
        }
        void SetStatus(QueueItem it, string s) { it.Status = s; Refresh(it, true); }

        void ProcessItem(QueueItem it)
        {
            var sw = Stopwatch.StartNew();
            it.State = ItemState.Working; it.Progress = 0; it.OutPath = null;
            SetStatus(it, "Analisando o arquivoâ€¦");
            if (!File.Exists(it.Path)) { Fail(it, "Arquivo nÃ£o encontrado"); return; }
            it.SrcSize = new FileInfo(it.Path).Length;
            var pr = ProbeFile(it.Path);
            if (pr == null || (!pr.HasVideo && !pr.HasAudio)) { Fail(it, "NÃ£o foi possÃ­vel ler este arquivo como vÃ­deo ou Ã¡udio"); return; }
            if (pr.Duration <= 0) { Fail(it, "NÃ£o foi possÃ­vel descobrir a duraÃ§Ã£o do arquivo"); return; }
            it.Cut = false;
            if (optCut)
            {
                double cs = optCutStart, ce = optCutEnd > 0 ? Math.Min(optCutEnd, pr.Duration) : pr.Duration;
                if (cs >= pr.Duration - 0.2) { Fail(it, "O inÃ­cio do corte (" + FmtTime(cs) + ") passa da duraÃ§Ã£o do arquivo (" + FmtTime(pr.Duration) + ")"); return; }
                if (ce - cs < 0.2) { Fail(it, "O trecho escolhido Ã© curto demais"); return; }
                it.Cut = true; it.CutStart = cs; it.CutDur = ce - cs; pr.Duration = ce - cs;
            }
            if (!optFmt.Video) { ProcessAudio(it, pr, sw); return; }
            if (!pr.HasVideo) { Fail(it, "Este arquivo nÃ£o tem vÃ­deo. Escolha um formato de Ã¡udio (MP3, M4Aâ€¦) para converter sÃ³ o Ã¡udio."); return; }
            if (optFmt.Key == "gif") { ProcessGif(it, pr, sw); return; }

            long limitBytes = optLimit ? (long)(optMB * 1024 * 1024) : 0;
            bool isMp4 = Path.GetExtension(it.Path).ToLowerInvariant() == optFmt.Ext;
            bool compatible = VideoCopyOk(pr) && (!pr.HasAudio || AudioCopyOk(pr));
            if (isMp4 && compatible && !it.Cut && (!optLimit || it.SrcSize <= limitBytes))
            {
                it.State = ItemState.Done; it.Status = optLimit ? "JÃ¡ Ã© " + optFmt.Name + " e jÃ¡ cabe no limite, nada a fazer" : "JÃ¡ Ã© " + optFmt.Name + " compatÃ­vel, nada a fazer"; it.Progress = 1; return;
            }

            string dir = outDir != "" ? outDir : Path.GetDirectoryName(it.Path);
            string outPath = UniquePath(dir, Path.GetFileNameWithoutExtension(it.Path), optFmt.Ext);
            it.OutPath = outPath;
            string err;

            // 1) copia direta: instantaneo e sem perda
            //    (se so o audio for incompativel, copia o video e converte apenas o audio)
            if (!it.Cut && VideoCopyOk(pr) && !pr.IsHdr && (!optLimit || it.SrcSize <= limitBytes))
            {
                SetStatus(it, "Convertendo (cÃ³pia rÃ¡pida, sem perda)â€¦");
                string ca = compatible ? "-c copy" : "-c:v copy " + AudioEnc(192);
                int r = RunFfmpeg("-i " + Q(it.Path) + " -map 0:v:0 -map 0:a:0? " + ca + " -map_metadata 0 " + MovFlags + " " + Q(outPath), pr.Duration, it, 0, 1, out err);
                if (r == 0 && !cancelAll && (!optLimit || new FileInfo(outPath).Length <= limitBytes))
                { Finish(it, pr, sw, compatible ? "cÃ³pia sem perda" : "vÃ­deo sem perda, Ã¡udio convertido", 0, false); return; }
                TryDelete(outPath);
                if (cancelAll) { Canceled(it); return; }
                // se falhar, cai para recodificacao
            }

            string enc = optFmt.Key == "webm" ? "libvpx-vp9" : (optGpu ? gpuEncoder : "libx264");
            bool hdr = pr.IsHdr;

            if (!optLimit)
            {
                string audio = pr.HasAudio ? (AudioCopyOk(pr) ? "-c:a copy" : AudioEnc(192)) : "";
                int r = EncodeWithFallback(it, pr, outPath, ref enc, ref hdr, 0, audio, 0, out err);
                if (cancelAll) { TryDelete(outPath); Canceled(it); return; }
                if (r != 0) { TryDelete(outPath); Fail(it, "Falhou: " + err); return; }
                Finish(it, pr, sw, EncLabel(enc), 0, false); return;
            }

            // 2) com limite de tamanho
            double totalKbps = limitBytes * 8.0 * 0.965 / pr.Duration / 1000.0; // ~3,5% de margem para o container
            int audioK = !pr.HasAudio ? 0 : totalKbps < 400 ? 48 : totalKbps < 1000 ? 80 : totalKbps < 2500 ? 112 : 128;
            double videoK = totalKbps - audioK;
            if (videoK < 60)
            {
                double needMB = (60 + audioK) * 1000.0 * pr.Duration / 8 / 0.965 / 1024 / 1024;
                Fail(it, string.Format("Limite pequeno demais para {0} de vÃ­deo. Use pelo menos {1:0} MB.", FmtTime(pr.Duration), Math.Ceiling(needMB)));
                return;
            }
            string audioArgs = pr.HasAudio ? AudioEnc(audioK) + " -ac 2" : "";

            // reduz resolucao quando os bits por pixel ficariam baixos demais
            int shortSide = Math.Min(pr.W, pr.H), longSide = Math.Max(pr.W, pr.H);
            int targetShort = 0;
            if (optRes && shortSide > 0)
            {
                double fps = pr.Fps > 0 && pr.Fps < 240 ? pr.Fps : 30;
                int cur = shortSide;
                foreach (int cand in new[] { 1080, 720, 540, 480, 360 })
                {
                    if (cand >= cur) continue;
                    double px = (double)cur * cur * longSide / shortSide;
                    double bpp = videoK * 1000 / (px * fps);
                    if (bpp >= 0.06) break;
                    cur = cand;
                }
                if (cur < shortSide) targetShort = cur;
            }

            long vbps = (long)(videoK * 1000);
            bool firstQuality = it.SrcSize <= limitBytes && !it.Cut; // o original ja cabe: tenta qualidade maxima primeiro
            string note = targetShort > 0 ? "reduzido para " + targetShort + "p" : null;
            for (int attempt = 1; attempt <= 4; attempt++)
            {
                long useBps = (attempt == 1 && firstQuality) ? 0 : vbps;
                int r = EncodeWithFallback(it, pr, outPath, ref enc, ref hdr, useBps, audioArgs, targetShort, out err);
                if (cancelAll) { TryDelete(outPath); Canceled(it); return; }
                if (r != 0) { TryDelete(outPath); Fail(it, "Falhou: " + err); return; }
                long got = new FileInfo(outPath).Length;
                if (got <= limitBytes) { Finish(it, pr, sw, EncLabel(enc) + (note != null ? " Â· " + note : ""), limitBytes, false); return; }
                if (attempt == 4)
                {
                    Finish(it, pr, sw, "nÃ£o coube no limite (ficou " + FmtSize(got) + ")", limitBytes, true); return;
                }
                if (useBps == 0) { SetStatus(it, "Ajustando para caber em " + optMB + " MBâ€¦"); continue; }
                vbps = (long)(vbps * ((double)limitBytes / got) * 0.95);
                SetStatus(it, "Ficou um pouco acima, refazendo para caber em " + optMB + " MBâ€¦");
            }
        }

        string Cut(QueueItem it)
        {
            if (!it.Cut) return "";
            return "-ss " + it.CutStart.ToString("0.###", CultureInfo.InvariantCulture) + " -t " + it.CutDur.ToString("0.###", CultureInfo.InvariantCulture) + " ";
        }

        void ProcessGif(QueueItem it, Probe pr, Stopwatch sw)
        {
            if (pr.Duration > 120)
            {
                Fail(it, "GIFs com mais de 2 minutos ficam gigantes. Use \"Cortar trecho\" para escolher sÃ³ a parte que interessa.");
                return;
            }
            long limitBytes = optLimit ? (long)(optMB * 1024 * 1024) : 0;
            int width = new[] { 320, 480, 640 }[optG], fps = new[] { 10, 12, 15 }[optG];
            if (pr.W > 0 && width > pr.W) width = Math.Max(16, pr.W / 2 * 2);
            if (pr.Fps > 1 && fps > pr.Fps) fps = Math.Max(5, (int)Math.Floor(pr.Fps));
            string dir = outDir != "" ? outDir : Path.GetDirectoryName(it.Path);
            string outPath = UniquePath(dir, Path.GetFileNameWithoutExtension(it.Path), ".gif");
            it.OutPath = outPath;
            string pal = Path.Combine(Path.GetTempPath(), "convmp4_" + Guid.NewGuid().ToString("N") + ".png");
            try
            {
                for (int attempt = 1; attempt <= 5; attempt++)
                {
                    SetStatus(it, "Criando GIF (" + width + " px, " + fps + " quadros/s)â€¦");
                    string err;
                    string vf = "fps=" + fps + ",scale=" + width + ":-1:flags=lanczos";
                    int r = RunFfmpeg(Cut(it) + "-i " + Q(it.Path) + " -an -vf " + Q(vf + ",palettegen=stats_mode=diff") + " -frames:v 1 -update 1 " + Q(pal), pr.Duration, it, 0, 0.35, out err);
                    if (cancelAll) { TryDelete(outPath); Canceled(it); return; }
                    if (r != 0) { TryDelete(outPath); Fail(it, "Falhou: " + err); return; }
                    r = RunFfmpeg(Cut(it) + "-i " + Q(it.Path) + " -i " + Q(pal) + " -an -lavfi " + Q(vf + "[x];[x][1:v]paletteuse=dither=bayer:bayer_scale=5:diff_mode=rectangle") + " -loop 0 " + Q(outPath), pr.Duration, it, 0.35, 0.65, out err);
                    if (cancelAll) { TryDelete(outPath); Canceled(it); return; }
                    if (r != 0) { TryDelete(outPath); Fail(it, "Falhou: " + err); return; }
                    long got = new FileInfo(outPath).Length;
                    string label = "GIF " + width + " px Â· " + fps + " quadros/s";
                    if (!optLimit || got <= limitBytes) { Finish(it, pr, sw, label, limitBytes, false); return; }
                    if (attempt == 5 || width <= 160) { Finish(it, pr, sw, "nÃ£o coube no limite (ficou " + FmtSize(got) + ")", limitBytes, true); return; }
                    width = Math.Max(160, (int)(width * Math.Sqrt((double)limitBytes / got) * 0.95) / 2 * 2);
                    if (attempt >= 2 && fps > 8) fps = Math.Max(8, fps - 2);
                    it.Progress = 0;
                }
            }
            finally { TryDelete(pal); }
        }

        string AudioEnc(int k)
        {
            return optFmt.Key == "webm" ? "-c:a libopus -b:a " + k + "k" : "-c:a aac -b:a " + k + "k";
        }

        string MovFlags { get { return optFmt.Key == "mp4" || optFmt.Key == "mov" ? "-movflags +faststart" : ""; } }

        bool VideoCopyOk(Probe pr)
        {
            if (optFmt.Key == "webm") return pr.VCodec == "vp9" || pr.VCodec == "vp8" || pr.VCodec == "av1";
            return pr.VCodec == "h264";
        }

        bool AudioCopyOk(Probe pr)
        {
            if (optFmt.Key == "webm") return pr.ACodec == "opus" || pr.ACodec == "vorbis";
            return pr.ACodec == "aac";
        }

        string AudioFmtArgs(int kbps)
        {
            string ch = kbps < 64 ? " -ac 1" : " -ac 2";
            switch (optFmt.Key)
            {
                case "mp3": return "-c:a libmp3lame -b:a " + kbps + "k" + (optLimit ? " -abr 1" : "") + " -ar 44100" + ch + " -id3v2_version 3";
                case "m4a": return "-c:a aac -b:a " + kbps + "k" + ch + " -movflags +faststart";
                case "ogg": return "-c:a libvorbis -b:a " + kbps + "k" + ch;
                case "flac": return "-c:a flac -compression_level 8";
                default: return "-c:a pcm_s16le";
            }
        }

        void ProcessAudio(QueueItem it, Probe pr, Stopwatch sw)
        {
            if (!pr.HasAudio) { Fail(it, "Este arquivo nÃ£o tem faixa de Ã¡udio"); return; }
            long limitBytes = optLimit ? (long)(optMB * 1024 * 1024) : 0;
            bool same = Path.GetExtension(it.Path).ToLowerInvariant() == optFmt.Ext;
            if (same && !it.Cut && (!optLimit || it.SrcSize <= limitBytes))
            {
                it.State = ItemState.Done; it.Progress = 1;
                it.Status = optLimit ? "JÃ¡ Ã© " + optFmt.Name + " e jÃ¡ cabe no limite, nada a fazer" : "JÃ¡ Ã© " + optFmt.Name + ", nada a fazer";
                return;
            }
            int kbps = optQ;
            if (optLimit)
            {
                double fit = limitBytes * 8.0 * 0.97 / pr.Duration / 1000.0; // ~3% de margem
                if (fit < 32)
                {
                    double needMB = 32 * 1000.0 * pr.Duration / 8 / 0.97 / 1024 / 1024;
                    Fail(it, string.Format("Limite pequeno demais para {0} de Ã¡udio. Use pelo menos {1:0} MB.", FmtTime(pr.Duration), Math.Ceiling(needMB)));
                    return;
                }
                kbps = (int)Math.Min(kbps, Math.Floor(fit));
            }
            string dir = outDir != "" ? outDir : Path.GetDirectoryName(it.Path);
            string outPath = UniquePath(dir, Path.GetFileNameWithoutExtension(it.Path), optFmt.Ext);
            it.OutPath = outPath;
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                string label = optFmt.Lossy ? optFmt.Name + " " + kbps + " kbps" : optFmt.Name + " sem perda";
                SetStatus(it, "Convertendo para " + label + "â€¦");
                string err;
                string a = Cut(it) + "-i " + Q(it.Path) + " -map 0:a:0 -vn " + AudioFmtArgs(kbps) + " -map_metadata 0 " + Q(outPath);
                int r = RunFfmpeg(a, pr.Duration, it, 0, 1, out err);
                if (cancelAll) { TryDelete(outPath); Canceled(it); return; }
                if (r != 0) { TryDelete(outPath); Fail(it, "Falhou: " + err); return; }
                long got = new FileInfo(outPath).Length;
                if (!optLimit || got <= limitBytes) { Finish(it, pr, sw, label, limitBytes, false); return; }
                if (attempt == 3 || kbps <= 32) { Finish(it, pr, sw, "nÃ£o coube no limite (ficou " + FmtSize(got) + ")", limitBytes, true); return; }
                kbps = Math.Max(32, (int)(kbps * ((double)limitBytes / got) * 0.97));
                it.Progress = 0;
            }
        }

        int EncodeWithFallback(QueueItem it, Probe pr, string outPath, ref string enc, ref bool hdr, long vbps, string audioArgs, int scaleShort, out string err)
        {
            while (true)
            {
                SetStatus(it, (vbps > 0 ? "Comprimindo" : "Convertendo") + " com " + EncLabel(enc) + (scaleShort > 0 ? " em " + scaleShort + "p" : "") + "â€¦");
                int r = Encode(it, pr, outPath, enc, hdr, vbps, audioArgs, scaleShort, out err);
                if (r == 0 || cancelAll) return r;
                TryDelete(outPath);
                if (hdr) { hdr = false; continue; }
                if (enc != "libx264" && enc != "libvpx-vp9") { enc = "libx264"; continue; }
                return r;
            }
        }

        int Encode(QueueItem it, Probe pr, string outPath, string enc, bool hdr, long vbps, string audioArgs, int scaleShort, out string err)
        {
            var vf = new List<string>();
            if (hdr) vf.Add("zscale=t=linear:npl=100,format=gbrpf32le,zscale=p=bt709,tonemap=tonemap=hable:desat=0,zscale=t=bt709:m=bt709:r=tv");
            if (scaleShort > 0) vf.Add(string.Format("scale='if(gte(iw,ih),-2,{0})':'if(gte(iw,ih),{0},-2)':flags=lanczos", scaleShort));
            string common = Cut(it) + "-i " + Q(it.Path) + " -map 0:v:0 -map 0:a:0?" + (vf.Count > 0 ? " -vf " + Q(string.Join(",", vf)) : "");
            string tail = " -map_metadata 0 " + MovFlags + " " + Q(outPath);
            if ((enc == "libx264" || enc == "libvpx-vp9") && vbps > 0)
            {
                string log = Path.Combine(Path.GetTempPath(), "convmp4_" + Guid.NewGuid().ToString("N"));
                try
                {
                    int r = RunFfmpeg(common + " " + VArgs(enc, vbps, 1, log) + " -an -f null -", pr.Duration, it, 0, 0.45, out err);
                    if (r != 0 || cancelAll) return r;
                    return RunFfmpeg(common + " " + VArgs(enc, vbps, 2, log) + " " + audioArgs + tail, pr.Duration, it, 0.45, 0.55, out err);
                }
                finally
                {
                    foreach (var f in new[] { log + "-0.log", log + "-0.log.mbtree", log + "-0.log.temp", log + "-0.log.mbtree.temp" }) TryDelete(f);
                }
            }
            return RunFfmpeg(common + " " + VArgs(enc, vbps, 0, null) + " " + audioArgs + tail, pr.Duration, it, 0, 1, out err);
        }

        static string VArgs(string enc, long vbps, int pass, string passlog)
        {
            string b = (vbps / 1000) + "k", mx = (vbps * 3 / 2 / 1000) + "k", bf = (vbps * 2 / 1000) + "k";
            bool q = vbps <= 0;
            switch (enc)
            {
                case "h264_nvenc":
                    return q ? "-c:v h264_nvenc -preset p6 -tune hq -rc vbr -cq 21 -b:v 0 -spatial_aq 1 -temporal_aq 1 -pix_fmt yuv420p"
                             : "-c:v h264_nvenc -preset p6 -tune hq -rc vbr -b:v " + b + " -maxrate " + mx + " -bufsize " + bf + " -spatial_aq 1 -temporal_aq 1 -pix_fmt yuv420p";
                case "h264_qsv":
                    return q ? "-c:v h264_qsv -preset slow -global_quality 22 -pix_fmt nv12"
                             : "-c:v h264_qsv -preset slow -b:v " + b + " -maxrate " + mx + " -bufsize " + bf + " -pix_fmt nv12";
                case "h264_amf":
                    return q ? "-c:v h264_amf -quality quality -rc cqp -qp_i 21 -qp_p 23 -qp_b 25 -pix_fmt yuv420p"
                             : "-c:v h264_amf -quality quality -rc vbr_peak -b:v " + b + " -maxrate " + mx + " -pix_fmt yuv420p";
                default:
                    if (enc == "libvpx-vp9")
                        return q ? "-c:v libvpx-vp9 -crf 31 -b:v 0 -row-mt 1 -deadline good -cpu-used 2 -pix_fmt yuv420p"
                                 : "-c:v libvpx-vp9 -b:v " + b + " -maxrate " + mx + " -row-mt 1 -deadline good -cpu-used 2 -pix_fmt yuv420p -pass " + pass + " -passlogfile " + Q(passlog);
                    return q ? "-c:v libx264 -preset medium -crf 20 -pix_fmt yuv420p"
                             : "-c:v libx264 -preset medium -b:v " + b + " -maxrate " + mx + " -bufsize " + bf + " -pass " + pass + " -passlogfile " + Q(passlog) + " -pix_fmt yuv420p";
            }
        }

        string EncLabel(string enc)
        {
            switch (enc)
            {
                case "h264_nvenc": return "GPU NVIDIA";
                case "h264_qsv": return "GPU Intel";
                case "h264_amf": return "GPU AMD";
                default: return "CPU";
            }
        }

        void Finish(QueueItem it, Probe pr, Stopwatch sw, string how, long limit, bool warn)
        {
            long got = File.Exists(it.OutPath) ? new FileInfo(it.OutPath).Length : 0;
            it.Progress = 1;
            it.State = warn ? ItemState.Warning : ItemState.Done;
            string pct = it.SrcSize > 0 ? string.Format(" ({0:+0;-0}%)", (got - it.SrcSize) * 100.0 / it.SrcSize) : "";
            it.Status = FmtSize(it.SrcSize) + "  â†’  " + FmtSize(got) + pct + "   Â·   " + how + "   Â·   " + FmtTime(sw.Elapsed.TotalSeconds) + "   Â·   " + Path.GetFileName(it.OutPath);
            Refresh(it, true);
        }
        void Fail(QueueItem it, string msg) { it.State = ItemState.Error; it.Status = msg; it.OutPath = null; Refresh(it, true); }
        void Canceled(QueueItem it) { it.State = ItemState.Canceled; it.Status = "Cancelado"; it.OutPath = null; it.Progress = 0; Refresh(it, true); }

        int RunFfmpeg(string args, double duration, QueueItem it, double pStart, double pSpan, out string errTail)
        {
            var psi = new ProcessStartInfo(ffmpeg, "-hide_banner -nostdin -y -loglevel error -nostats -progress pipe:1 " + args);
            psi.UseShellExecute = false; psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8; psi.StandardErrorEncoding = Encoding.UTF8;
            var errs = new List<string>();
            using (var p = new Process { StartInfo = psi })
            {
                p.ErrorDataReceived += (s, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) lock (errs) errs.Add(e.Data.Trim()); };
                p.Start(); lock (procs) procs.Add(p);
                if (cancelAll) { try { p.Kill(); } catch { } }
                try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
                p.BeginErrorReadLine();
                string line;
                while ((line = p.StandardOutput.ReadLine()) != null)
                {
                    if (line.StartsWith("out_time_us=") || line.StartsWith("out_time_ms="))
                    {
                        long us;
                        if (long.TryParse(line.Substring(12), out us) && us > 0 && duration > 0)
                        {
                            it.Progress = pStart + pSpan * Math.Min(1, us / 1e6 / duration);
                            Refresh(it, false);
                        }
                    }
                }
                p.WaitForExit();
                lock (procs) procs.Remove(p);
                lock (errs) errTail = errs.Count > 0 ? errs[errs.Count - 1] : "erro desconhecido do ffmpeg (cÃ³digo " + p.ExitCode + ")";
                return p.ExitCode;
            }
        }

        Probe ProbeFile(string path)
        {
            string outp = RunCapture(ffprobe, "-v error -show_entries format=duration:stream=codec_type,codec_name,width,height,avg_frame_rate,color_transfer:stream_disposition=attached_pic -of flat " + Q(path));
            if (outp == null) return null;
            var kv = new Dictionary<string, string>();
            foreach (var raw in outp.Split('\n'))
            {
                var line = raw.Trim(); int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                kv[line.Substring(0, eq)] = line.Substring(eq + 1).Trim('"');
            }
            var pr = new Probe();
            string v;
            if (kv.TryGetValue("format.duration", out v)) double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out pr.Duration);
            for (int i = 0; i < 32; i++)
            {
                string pre = "streams.stream." + i + ".";
                string type;
                if (!kv.TryGetValue(pre + "codec_type", out type)) break;
                string cover; kv.TryGetValue(pre + "disposition.attached_pic", out cover);
                if (type == "video" && !pr.HasVideo && cover != "1")
                {
                    pr.HasVideo = true;
                    kv.TryGetValue(pre + "codec_name", out pr.VCodec);
                    if (kv.TryGetValue(pre + "width", out v)) int.TryParse(v, out pr.W);
                    if (kv.TryGetValue(pre + "height", out v)) int.TryParse(v, out pr.H);
                    if (kv.TryGetValue(pre + "color_transfer", out v)) pr.Transfer = v;
                    if (kv.TryGetValue(pre + "avg_frame_rate", out v))
                    {
                        var parts = v.Split('/'); double a, b;
                        if (parts.Length == 2 && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out a) && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out b) && b > 0 && a > 0) pr.Fps = a / b;
                    }
                }
                else if (type == "audio" && !pr.HasAudio)
                {
                    pr.HasAudio = true; kv.TryGetValue(pre + "codec_name", out pr.ACodec);
                }
            }
            if (pr.VCodec == null) pr.VCodec = ""; if (pr.ACodec == null) pr.ACodec = ""; if (pr.Transfer == null) pr.Transfer = "";
            return pr;
        }

        static string RunCapture(string exe, string args)
        {
            try
            {
                var psi = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8 };
                using (var p = Process.Start(psi))
                {
                    p.ErrorDataReceived += delegate { }; p.BeginErrorReadLine();
                    string o = p.StandardOutput.ReadToEnd(); p.WaitForExit();
                    return p.ExitCode == 0 ? o : null;
                }
            }
            catch { return null; }
        }

        void DetectGpu()
        {
            var cands = new[] { new[] { "h264_nvenc", "NVIDIA" }, new[] { "h264_qsv", "Intel" }, new[] { "h264_amf", "AMD" } };
            foreach (var c in cands)
            {
                string test = "-hide_banner -loglevel error -f lavfi -i color=c=black:s=320x240:r=30 -t 0.3 -pix_fmt " + (c[0] == "h264_qsv" ? "nv12" : "yuv420p") + " -c:v " + c[0] + " -f null -";
                if (RunCapture(ffmpeg, test) != null) { gpuEncoder = c[0]; gpuLabel = "GPU " + c[1] + " pronta"; break; }
            }
            if (gpuEncoder == null) gpuLabel = "Sem GPU compatÃ­vel Â· usando CPU";
            Ui(delegate { tgGpu.Enabled = gpuEncoder != null && !running; if (gpuEncoder == null) tgGpu.Checked = false; else tgGpu.Text = "Acelerar com a GPU " + gpuLabel.Replace("GPU ", "").Replace(" pronta", ""); Invalidate(); UpdateSummary(); if (autoStart && !running) { autoStart = false; StartWork(); } });
        }

        // ---------- utilitarios ----------

        static string Q(string s) { return "\"" + s + "\""; }
        static void TryDelete(string f) { try { if (f != null && File.Exists(f)) File.Delete(f); } catch { } }

        static string UniquePath(string dir, string baseName, string ext = ".mp4")
        {
            string p = Path.Combine(dir, baseName + ext);
            int n = 1;
            while (File.Exists(p)) { p = Path.Combine(dir, baseName + " (" + n + ")" + ext); n++; }
            return p;
        }

        public static string FmtSize(long b)
        {
            if (b >= 1L << 30) return (b / (double)(1L << 30)).ToString("0.00") + " GB";
            if (b >= 1L << 20) return (b / (double)(1L << 20)).ToString("0.0") + " MB";
            return Math.Max(1, b / 1024) + " KB";
        }
        static string FmtTime(double s)
        {
            var t = TimeSpan.FromSeconds(Math.Max(0, s));
            return t.TotalHours >= 1 ? string.Format("{0}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds) : string.Format("{0}:{1:00}", t.Minutes, t.Seconds);
        }

        public static string FindTool(string name)
        {
            string exe = name + ".exe";
            string local = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, exe);
            if (File.Exists(local)) return local;
            string bin = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg", exe);
            if (File.Exists(bin)) return bin;
            foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
            {
                try { var p = Path.Combine(d.Trim().Trim('"'), exe); if (d.Trim() != "" && File.Exists(p)) return p; } catch { }
            }
            string winget = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WinGet");
            try
            {
                var link = Path.Combine(winget, "Links", exe);
                if (File.Exists(link)) return link;
                var pk = Path.Combine(winget, "Packages");
                if (Directory.Exists(pk))
                    foreach (var dir in Directory.GetDirectories(pk, name == "yt-dlp" ? "*yt-dlp*" : "*FFmpeg*"))
                    {
                        var f = Directory.GetFiles(dir, exe, SearchOption.AllDirectories).FirstOrDefault();
                        if (f != null) return f;
                    }
            }
            catch { }
            return null;
        }

        void LoadConfig()
        {
            try
            {
                if (!File.Exists(ConfigPath)) return;
                foreach (var line in File.ReadAllLines(ConfigPath))
                {
                    int eq = line.IndexOf('='); if (eq <= 0) continue;
                    string k = line.Substring(0, eq), v = line.Substring(eq + 1);
                    decimal d;
                    switch (k)
                    {
                        case "limit": tgLimit.Checked = v == "1"; break;
                        case "mb": if (decimal.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out d) && d >= numMB.Minimum && d <= numMB.Maximum) numMB.Value = d; break;
                        case "gpu": tgGpu.Checked = v == "1"; break;
                        case "res": tgRes.Checked = v == "1"; break;
                        case "out": outDir = Directory.Exists(v) ? v : ""; break;
                        case "fmt": fmtPick.Selected = Formats.Get(v); break;
                        case "par": int pi; if (int.TryParse(v, out pi) && pi >= 0 && pi < 3) segPar.Selected = pi; break;
                        case "gq": int gi; if (int.TryParse(v, out gi) && gi >= 0 && gi < 3) segG.Selected = gi; break;
                        default: if (dlPage != null) dlPage.LoadSetting(k, v); break;
                        case "q": int qi; if (int.TryParse(v, out qi) && qi >= 0 && qi < 4) segQ.Selected = qi; break;
                    }
                }
            }
            catch { }
        }

        void SaveConfig()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
                File.WriteAllLines(ConfigPath, new string[0].Concat(dlPage.SaveSettings()).Concat(new[] {
                    "limit=" + (tgLimit.Checked ? "1" : "0"),
                    "mb=" + numMB.Value.ToString(CultureInfo.InvariantCulture),
                    "gpu=" + (tgGpu.Checked || gpuEncoder == null ? "1" : "0"),
                    "res=" + (tgRes.Checked ? "1" : "0"),
                    "out=" + outDir,
                    "fmt=" + fmtPick.Selected.Key,
                    "par=" + segPar.Selected,
                    "gq=" + segG.Selected,
                    "q=" + segQ.Selected }).ToArray());
            }
            catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (running)
            {
                var r = MessageBox.Show(this, "Ainda hÃ¡ uma conversÃ£o em andamento. Cancelar e sair?", "Conversor MP4", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) { e.Cancel = true; return; }
                Cancel();
                var curs = items.Where(x => x.State == ItemState.Working).ToArray();
                Thread.Sleep(300);
                foreach (var cur in curs) if (cur.OutPath != null) TryDelete(cur.OutPath);
            }
            SaveConfig();
            if (dlPage != null && dlPage.IsBusy)
            {
                var r2 = MessageBox.Show(this, "HÃ¡ downloads em andamento. Cancelar e sair?", "Conversor MP4", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r2 != DialogResult.Yes) { e.Cancel = true; return; }
                dlPage.CancelAll();
            }
            base.OnFormClosing(e);
        }
    }

    class DarkColors : ProfessionalColorTable
    {
        public override Color MenuItemSelected { get { return Theme.CardHover; } }
        public override Color MenuItemBorder { get { return Theme.Border; } }
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.Border; } }
        public override Color CheckBackground { get { return Color.FromArgb(60, 79, 140, 255); } }
        public override Color CheckSelectedBackground { get { return Color.FromArgb(80, 79, 140, 255); } }
        public override Color CheckPressedBackground { get { return Color.FromArgb(80, 79, 140, 255); } }
        public override Color ToolStripDropDownBackground { get { return Theme.Card; } }
        public override Color ImageMarginGradientBegin { get { return Theme.Card; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.Card; } }
        public override Color ImageMarginGradientEnd { get { return Theme.Card; } }
    }

    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => MessageBox.Show("Ocorreu um erro inesperado:\n\n" + e.Exception.Message, "Conversor MP4", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show("Ocorreu um erro inesperado:\n\n" + e.ExceptionObject, "Conversor MP4", MessageBoxButtons.OK, MessageBoxIcon.Error);
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) Theme.Scale = g.DpiX / 96f;
            Application.Run(new MainForm());
        }
    }
}
