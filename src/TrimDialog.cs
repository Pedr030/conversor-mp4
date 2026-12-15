// Janela "Cortar na linha do tempo": previa do quadro + barra com duas alcas (inicio e fim)
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace ConversorMP4
{
    class TimelineBar : Control
    {
        public double Duration = 1, Start = 0, End = 1, Head = 0;
        public event Action<int> Changed;   // 0 = inicio, 1 = fim (arrastando)
        public event Action Released;
        int drag = -1;

        public TimelineBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        float PadX { get { return Theme.S(12); } }
        float XOf(double t) { return PadX + (float)(t / Duration) * (Width - 2 * PadX); }
        double TOf(float x) { return Math.Max(0, Math.Min(Duration, (x - PadX) / (Width - 2 * PadX) * Duration)); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            float xs = XOf(Start), xe = XOf(End);
            drag = Math.Abs(e.X - xs) <= Math.Abs(e.X - xe) ? 0 : 1;
            if (Math.Abs(xs - xe) < 1 && e.X > xs) drag = 1;
            Capture = true; Move(e.X);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (drag >= 0) Move(e.X);
            else Cursor = (Math.Abs(e.X - XOf(Start)) < Theme.S(9) || Math.Abs(e.X - XOf(End)) < Theme.S(9)) ? Cursors.SizeWE : Cursors.Hand;
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (drag < 0) return;
            drag = -1; Capture = false; if (Released != null) Released();
        }
        void Move(float x)
        {
            double t = TOf(x), gap = Math.Min(0.2, Duration / 2);
            if (drag == 0) { Start = Math.Min(t, End - gap); Head = Start; }
            else { End = Math.Max(t, Start + gap); Head = End; }
            Invalidate(); if (Changed != null) Changed(drag);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);
            float cy = Height * 0.5f, th = Theme.S(10);
            float xs = XOf(Start), xe = XOf(End);
            using (var p = Theme.Round(new RectangleF(PadX, cy - th / 2, Width - 2 * PadX, th), th / 2))
            using (var b = new SolidBrush(Theme.Off)) g.FillPath(b, p);
            using (var b = new SolidBrush(Theme.Accent)) g.FillRectangle(b, xs, cy - th / 2, Math.Max(1, xe - xs), th);
            // marcas de tempo
            double step = 1; double[] steps = { 1, 2, 5, 10, 15, 30, 60, 120, 300, 600, 900, 1800, 3600 };
            foreach (var s in steps) { step = s; if (Duration / s <= 8) break; }
            using (var f = new Font("Segoe UI", 8f)) using (var br = new SolidBrush(Theme.Muted))
                for (double t = 0; t <= Duration + 0.01; t += step)
                {
                    float x = XOf(t);
                    g.DrawLine(Pens.DimGray, x, cy + th / 2 + 2, x, cy + th / 2 + Theme.S(6));
                    string s = TimeSpan.FromSeconds(t).TotalHours >= 1 ? TimeSpan.FromSeconds(t).ToString(@"h\:mm\:ss") : TimeSpan.FromSeconds(t).ToString(@"m\:ss");
                    var sz = g.MeasureString(s, f);
                    g.DrawString(s, f, br, Math.Min(Width - sz.Width, Math.Max(0, x - sz.Width / 2)), cy + th / 2 + Theme.S(7));
                }
            // alcas
            foreach (var x in new[] { xs, xe })
            {
                var r = new RectangleF(x - Theme.S(5), cy - Theme.S(17), Theme.S(10), Theme.S(34));
                using (var p = Theme.Round(r, Theme.S(4))) { using (var b = new SolidBrush(Color.White)) g.FillPath(b, p); using (var pen = new Pen(Theme.Accent, 2)) g.DrawPath(pen, p); }
            }
        }
    }

    class TrimDialog : Form
    {
        readonly string path, ffmpeg; readonly double dur; readonly bool hasVideo;
        public double ResStart, ResEnd;
        PictureBox pic; TimelineBar bar; InputBox tbA, tbB; Label lblA, lblB, lblLen, lblHint, lblAudio;
        FlatButton ok, cancel, btnAt;
        bool syncing; double pending = -1; bool busy; readonly object pl = new object();
        string tmp = Path.Combine(Path.GetTempPath(), "convmp4_prev_" + Guid.NewGuid().ToString("N") + ".jpg");

        public TrimDialog(string ffmpegPath, string file, double duration, bool video, double start, double end)
        {
            path = file; ffmpeg = ffmpegPath; dur = Math.Max(0.5, duration); hasVideo = video;
            Text = "Cortar na linha do tempo - " + Path.GetFileName(file);
            BackColor = Theme.Bg; ForeColor = Theme.Text; Font = new Font("Segoe UI", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(Theme.S(660), Theme.S(600));
            int m = Theme.S(22), w = ClientSize.Width - 2 * m;

            pic = new PictureBox { Bounds = new Rectangle(m, m, w, Theme.S(330)), BackColor = Color.Black, SizeMode = PictureBoxSizeMode.Zoom };
            lblAudio = new Label { Text = "Arquivo de áudio (sem imagem)\nArraste as alças para escolher o trecho", ForeColor = Theme.Muted, BackColor = Color.Black, TextAlign = ContentAlignment.MiddleCenter, Bounds = pic.Bounds, Visible = !video };
            bar = new TimelineBar { Bounds = new Rectangle(m, pic.Bottom + Theme.S(10), w, Theme.S(64)), Duration = dur };
            bar.Start = Math.Max(0, Math.Min(start, dur - 0.2)); bar.End = (end <= 0 || end > dur) ? dur : Math.Max(end, bar.Start + 0.2); bar.Head = bar.Start;
            int ry = bar.Bottom + Theme.S(10);
            lblA = new Label { Text = "Início", ForeColor = Theme.Muted, AutoSize = true, Location = new Point(m, ry + Theme.S(8)) };
            tbA = new InputBox { Font = new Font("Segoe UI", 10.5f), Centered = true, AllowedChars = "0123456789:.,", Bounds = new Rectangle(lblA.Right + Theme.S(8), ry, Theme.S(100), Theme.S(36)) };
            lblB = new Label { Text = "Fim", ForeColor = Theme.Muted, AutoSize = true, Location = new Point(tbA.Right + Theme.S(24), ry + Theme.S(8)) };
            tbB = new InputBox { Font = new Font("Segoe UI", 10.5f), Centered = true, AllowedChars = "0123456789:.,", Bounds = new Rectangle(lblB.Right + Theme.S(8), ry, Theme.S(100), Theme.S(36)) };
            lblLen = new Label { ForeColor = Theme.Text, Font = new Font("Segoe UI Semibold", 10f), AutoSize = true, Location = new Point(tbB.Right + Theme.S(24), ry + Theme.S(8)) };
            lblHint = new Label { Text = "Arraste as alças azuis. Também dá para digitar os tempos (1:30, 0:01:30 ou segundos).", ForeColor = Theme.Muted, AutoSize = true, Location = new Point(m, ry + Theme.S(50)) };
            ok = new FlatButton { Text = "Usar este trecho", Primary = true, Font = new Font("Segoe UI Semibold", 10f), Bounds = new Rectangle(ClientSize.Width - m - Theme.S(180), ClientSize.Height - Theme.S(62), Theme.S(180), Theme.S(42)) };
            cancel = new FlatButton { Text = "Cancelar", Font = new Font("Segoe UI", 10f), Bounds = new Rectangle(ok.Left - Theme.S(10) - Theme.S(120), ok.Top, Theme.S(120), Theme.S(42)) };
            ok.Click += delegate { ResStart = bar.Start; ResEnd = bar.End; DialogResult = DialogResult.OK; Close(); };
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.AddRange(new Control[] { pic, lblAudio, bar, lblA, tbA, lblB, tbB, lblLen, lblHint, ok, cancel });

            bar.Changed += delegate(int which) { SyncText(); if (hasVideo) Request(which == 0 ? bar.Start : Math.Max(0, bar.End - 0.1)); };
            tbA.ValueChanged += delegate { FromText(0); };
            tbB.ValueChanged += delegate { FromText(1); };
            SyncText();
            Shown += delegate { if (hasVideo) Request(bar.Start); };
            FormClosed += delegate { try { if (File.Exists(tmp)) File.Delete(tmp); } catch { } };
        }

        static string T(double s)
        {
            var t = TimeSpan.FromSeconds(Math.Max(0, s));
            string f = t.Hours > 0 ? string.Format("{0}:{1:00}:{2:00}", t.Hours, t.Minutes, t.Seconds) : string.Format("{0}:{1:00}", t.Minutes, t.Seconds);
            return f + "." + ((int)Math.Round(t.Milliseconds / 100.0) % 10);
        }

        void SyncText()
        {
            syncing = true;
            if (!tbA.Focused) { }
            tbA.Value = T(bar.Start); tbB.Value = T(bar.End);
            lblLen.Text = "Duração: " + T(bar.End - bar.Start);
            syncing = false;
        }

        void FromText(int which)
        {
            if (syncing) return;
            double v; if (!MainForm.ParseTime((which == 0 ? tbA : tbB).Value, out v, false)) return;
            double gap = Math.Min(0.2, dur / 2);
            if (which == 0) { if (v < 0 || v > bar.End - gap) return; bar.Start = v; }
            else { if (v > dur || v < bar.Start + gap) return; bar.End = v; }
            lblLen.Text = "Duração: " + T(bar.End - bar.Start);
            bar.Invalidate();
            if (hasVideo) Request(which == 0 ? bar.Start : Math.Max(0, bar.End - 0.1));
        }

        void Request(double t)
        {
            lock (pl) { pending = t; if (busy) return; busy = true; }
            new Thread(delegate()
            {
                while (true)
                {
                    double t2;
                    lock (pl) { if (pending < 0) { busy = false; return; } t2 = pending; pending = -1; }
                    Image img = null;
                    try
                    {
                        var psi = new ProcessStartInfo(ffmpeg, "-hide_banner -loglevel error -y -ss " + t2.ToString("0.###", CultureInfo.InvariantCulture) + " -i \"" + path + "\" -frames:v 1 -vf scale=720:-2 \"" + tmp + "\"");
                        psi.UseShellExecute = false; psi.CreateNoWindow = true;
                        using (var p = Process.Start(psi)) { if (!p.WaitForExit(15000)) { try { p.Kill(); } catch { } } }
                        if (File.Exists(tmp)) using (var ms = new MemoryStream(File.ReadAllBytes(tmp))) img = new Bitmap(Image.FromStream(ms));
                    }
                    catch { }
                    if (img != null)
                    {
                        try { BeginInvoke((MethodInvoker)delegate { var old = pic.Image; pic.Image = img; if (old != null) old.Dispose(); }); } catch { }
                    }
                }
            }) { IsBackground = true }.Start();
        }
    }
}
