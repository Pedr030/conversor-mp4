// Aba "Baixar da internet": baixa videos (YouTube e outros sites) como MP4 ou MP3 usando o yt-dlp
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace ConversorMP4
{
    // Campo de texto escuro com cantos arredondados e dica ("placeholder")
    class InputBox : Control
    {
        readonly TextBox tb;
        string _cue = "";
        public string AllowedChars;               // se definido, so aceita estes caracteres
        public event EventHandler Submitted;      // Enter
        public event EventHandler ValueChanged;
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);

        public InputBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            tb = new TextBox { BorderStyle = BorderStyle.None, BackColor = Theme.Bg, ForeColor = Theme.Text };
            Controls.Add(tb);
            tb.KeyPress += OnTbKeyPress;
            tb.GotFocus += delegate { Invalidate(); };
            tb.LostFocus += delegate { Invalidate(); };
            tb.TextChanged += delegate { if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); };
            tb.HandleCreated += delegate { ApplyCue(); };
        }

        void OnTbKeyPress(object s, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Return) { e.Handled = true; if (Submitted != null) Submitted(this, EventArgs.Empty); return; }
            if (AllowedChars != null && !char.IsControl(e.KeyChar) && AllowedChars.IndexOf(e.KeyChar) < 0) e.Handled = true;
        }

        public bool Centered { set { tb.TextAlign = value ? HorizontalAlignment.Center : HorizontalAlignment.Left; } }
        public string Cue { get { return _cue; } set { _cue = value ?? ""; ApplyCue(); } }
        void ApplyCue() { if (tb.IsHandleCreated) SendMessage(tb.Handle, 0x1501, (IntPtr)1, _cue); } // EM_SETCUEBANNER
        public string Value { get { return tb.Text; } set { tb.Text = value ?? ""; } }

        protected override void OnFontChanged(EventArgs e) { tb.Font = Font; base.OnFontChanged(e); Relayout(); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Relayout(); }
        void Relayout()
        {
            if (tb == null) return;
            tb.Width = Math.Max(10, Width - Theme.S(20));
            tb.Location = new Point(Theme.S(10), Math.Max(0, (Height - tb.Height) / 2));
        }
        protected override void OnEnabledChanged(EventArgs e) { tb.Enabled = Enabled; tb.ForeColor = Enabled ? Theme.Text : Theme.Muted; Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnMouseDown(MouseEventArgs e) { tb.Focus(); base.OnMouseDown(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Card);
            using (var p = Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), Theme.S(9)))
            {
                using (var b = new SolidBrush(Theme.Bg)) g.FillPath(b, p);
                using (var pen = new Pen(tb.Focused ? Theme.Accent : Theme.Border)) g.DrawPath(pen, p);
            }
        }
    }

    class DlOpts { public int Kind, Q; public string Dir; }

    class DownloadPage : Panel
    {
        static readonly int[] VideoH = { 1080, 720, 480, 360 };
        static readonly int[] AudioK = { 128, 192, 256, 320 };
        static readonly string[] VideoQ = { "1080p", "720p", "480p", "360p" };
        static readonly string[] AudioQ = { "128 kbps", "192 kbps", "256 kbps", "320 kbps" };

        readonly List<QueueItem> items = new List<QueueItem>();
        readonly object lk = new object();
        CardPanel card; InputBox urlBox; FlatButton btnPaste, btnGo, btnStop, btnClear;
        Segmented segKind, segQ; Label lblKind, lblQ, lblOutTitle, lblOut, lblNote, lblSummary;
        LinkLabel lnkOut, lnkUpdate; QueueView queue;
        ToolTip tips = new ToolTip();

        string outDir;
        int qVideo = 0, qAudio = 1, savedKind = 0;
        string ytdlp, nodePath; bool jsChecked, jsOk;
        volatile bool running, cancel;
        Process cur;
        DateTime lastPaint = DateTime.MinValue;

        public DownloadPage()
        {
            BackColor = Theme.Bg;
            outDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

            card = new CardPanel();
            urlBox = new InputBox { Font = new Font("Segoe UI", 10.5f), Cue = "Cole aqui o link do vídeo (YouTube, Instagram, TikTok, X…)" };
            urlBox.Submitted += delegate { StartFromBox(); };
            btnPaste = new FlatButton { Text = "Colar", Font = new Font("Segoe UI", 9.5f) };
            btnPaste.Click += delegate
            {
                try { if (Clipboard.ContainsText()) urlBox.Value = Clipboard.GetText().Trim(); } catch { }
            };
            lblKind = new Label { Text = "Baixar como:", ForeColor = Theme.Muted, BackColor = Theme.Card, AutoSize = true };
            segKind = new Segmented { Font = new Font("Segoe UI Semibold", 9.5f), Options = new[] { "Vídeo MP4", "Áudio MP3" } };
            lblQ = new Label { Text = "Qualidade:", ForeColor = Theme.Muted, BackColor = Theme.Card, AutoSize = true };
            segQ = new Segmented { Font = new Font("Segoe UI", 9.25f), Options = VideoQ };
            lblOutTitle = new Label { Text = "Salvar em:", ForeColor = Theme.Muted, BackColor = Theme.Card, AutoSize = true };
            lblOut = new Label { ForeColor = Theme.Text, BackColor = Theme.Card, AutoEllipsis = true };
            lnkOut = MakeLink("alterar"); lnkOut.LinkClicked += delegate { PickDir(); };
            lnkUpdate = MakeLink("atualizar yt-dlp"); lnkUpdate.LinkClicked += delegate { UpdateTool(); };
            lblNote = new Label { Text = "Funciona com YouTube, Instagram, TikTok, X e outros (vídeos públicos). Baixe só o que você tem permissão.", ForeColor = Theme.Muted, BackColor = Theme.Card, AutoSize = true, Font = new Font("Segoe UI", 8.75f) };
            card.Controls.AddRange(new Control[] { urlBox, btnPaste, lblKind, segKind, lblQ, segQ, lblOutTitle, lblOut, lnkOut, lnkUpdate, lblNote });

            tips.SetToolTip(segQ, "Vídeo: resolução máxima. Se o vídeo não tiver essa resolução, baixa a mais próxima.\nÁudio: qualidade do MP3.");
            tips.SetToolTip(lnkUpdate, "Se um site mudar e o download parar de funcionar, atualizar o yt-dlp costuma resolver.");

            queue = new QueueView { Items = items, Lock = lk, EmptyText = "Os links que você baixar aparecem aqui." };
            queue.ItemClicked += QueueClick;
            queue.ItemDoubleClicked += OpenFolder;

            btnClear = new FlatButton { Text = "Limpar concluídos", Font = new Font("Segoe UI", 9.5f) };
            btnClear.Click += delegate
            {
                lock (lk) items.RemoveAll(x => x.State != ItemState.Waiting && x.State != ItemState.Working);
                UpdateSummary(); queue.Invalidate();
            };
            btnStop = new FlatButton { Text = "Parar", Font = new Font("Segoe UI", 9.5f), Visible = false };
            btnStop.Click += delegate { CancelAll(); };
            btnGo = new FlatButton { Text = "Baixar", Primary = true, Font = new Font("Segoe UI Semibold", 10.5f) };
            btnGo.Click += delegate { StartFromBox(); };
            lblSummary = new Label { ForeColor = Theme.Muted, BackColor = Theme.Bg, TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true };

            Controls.AddRange(new Control[] { card, queue, btnClear, btnStop, btnGo, lblSummary });
            segKind.SelectedChanged += delegate { ApplyKind(); };
            segQ.SelectedChanged += delegate { if (segKind.Selected == 0) qVideo = segQ.Selected; else qAudio = segQ.Selected; };
            ApplyKind(); UpdateOut(); UpdateSummary();
            LayoutAll();
        }

        LinkLabel MakeLink(string t)
        {
            return new LinkLabel { Text = t, AutoSize = true, BackColor = Theme.Card, LinkColor = Theme.Accent, ActiveLinkColor = Theme.AccentHover, VisitedLinkColor = Theme.Accent, LinkBehavior = LinkBehavior.HoverUnderline };
        }

        // ---------- configuracao salva ----------

        public void LoadSetting(string k, string v)
        {
            int n;
            switch (k)
            {
                case "dlkind": if (int.TryParse(v, out n) && n >= 0 && n < 2) savedKind = n; break;
                case "dlqv": if (int.TryParse(v, out n) && n >= 0 && n < 4) qVideo = n; break;
                case "dlqa": if (int.TryParse(v, out n) && n >= 0 && n < 4) qAudio = n; break;
                case "dlout": if (Directory.Exists(v)) outDir = v; break;
            }
        }
        public void ApplySettings() { segKind.Selected = savedKind; ApplyKind(); UpdateOut(); }
        public string[] SaveSettings()
        {
            return new[] { "dlkind=" + segKind.Selected, "dlqv=" + qVideo, "dlqa=" + qAudio, "dlout=" + outDir };
        }

        void ApplyKind()
        {
            bool video = segKind.Selected == 0;
            segQ.Options = video ? VideoQ : AudioQ;
            segQ.Selected = video ? qVideo : qAudio;
            segQ.Invalidate();
            lblQ.Text = video ? "Resolução máxima:" : "Qualidade do áudio:";
            LayoutAll();
        }

        void UpdateOut() { lblOut.Text = outDir; LayoutAll(); }

        void PickDir()
        {
            using (var d = new FolderBrowserDialog())
            {
                d.Description = "Onde salvar os vídeos baixados?";
                if (Directory.Exists(outDir)) d.SelectedPath = outDir;
                if (d.ShowDialog(FindForm()) == DialogResult.OK) { outDir = d.SelectedPath; UpdateOut(); }
            }
        }

        // ---------- layout ----------

        protected override void OnResize(EventArgs eventargs) { base.OnResize(eventargs); LayoutAll(); }

        void LayoutAll()
        {
            if (card == null || queue == null) return;
            int W = Width, H = Height, m = Theme.S(28);
            card.Bounds = new Rectangle(m, 0, W - 2 * m, Theme.S(224));
            int cw = card.Width, pad = Theme.S(18);
            btnPaste.Bounds = new Rectangle(cw - pad - Theme.S(96), Theme.S(14), Theme.S(96), Theme.S(40));
            urlBox.Bounds = new Rectangle(pad, Theme.S(14), btnPaste.Left - pad - Theme.S(8), Theme.S(40));
            int sx = pad + Theme.S(150), r1 = Theme.S(70), r2 = Theme.S(112);
            lblKind.Location = new Point(pad, r1 + (Theme.S(32) - lblKind.Height) / 2);
            segKind.Bounds = new Rectangle(sx, r1, Theme.S(280), Theme.S(32));
            lblQ.Location = new Point(pad, r2 + (Theme.S(32) - lblQ.Height) / 2);
            segQ.Bounds = new Rectangle(sx, r2, Theme.S(380), Theme.S(32));
            lnkUpdate.Location = new Point(cw - pad - lnkUpdate.Width, r2 + (Theme.S(32) - lnkUpdate.Height) / 2);
            int y3 = Theme.S(158);
            lblOutTitle.Location = new Point(pad, y3);
            lblOut.Bounds = new Rectangle(lblOutTitle.Right + Theme.S(4), y3, Math.Max(Theme.S(60), cw - lblOutTitle.Right - Theme.S(4) - lnkOut.Width - pad - Theme.S(14)), lblOutTitle.Height);
            lnkOut.Location = new Point(lblOut.Right + Theme.S(8), y3);
            lblNote.Location = new Point(pad, Theme.S(192));
            int qy = card.Bottom + Theme.S(12);
            queue.Bounds = new Rectangle(m, qy, W - 2 * m, Math.Max(Theme.S(60), H - qy - Theme.S(78)));
            int by = H - Theme.S(60);
            btnClear.Bounds = new Rectangle(m, by, Theme.S(150), Theme.S(42));
            btnGo.Bounds = new Rectangle(W - m - Theme.S(170), by, Theme.S(170), Theme.S(42));
            btnStop.Bounds = new Rectangle(btnGo.Left - Theme.S(10) - Theme.S(110), by, Theme.S(110), Theme.S(42));
            int sumRight = btnStop.Visible ? btnStop.Left : btnGo.Left;
            lblSummary.Bounds = new Rectangle(btnClear.Right + Theme.S(10), by, Math.Max(10, sumRight - btnClear.Right - Theme.S(20)), Theme.S(42));
        }

        // ---------- fila ----------

        void StartFromBox()
        {
            if (!EnsureTool()) return;
            int n = AddUrls(urlBox.Value, true);
            if (n > 0) urlBox.Value = "";
        }

        public int AddUrls(string text, bool startNow)
        {
            var urls = Regex.Split((text ?? "").Trim(), @"[\s,;]+").Where(s => s.Length > 0).ToList();
            if (urls.Count == 0) return 0;
            foreach (var u in urls)
            {
                if (!Regex.IsMatch(u, @"^https?://[^\s""<>]+$"))
                {
                    MessageBox.Show(FindForm(), "Isto não parece um link de vídeo:\n\n" + u + "\n\nCole o endereço completo, começando com https://", "Baixar da internet", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return -1;
                }
            }
            lock (lk)
            {
                foreach (var u in urls)
                    items.Add(new QueueItem { Path = u, Name = u, Tag = new DlOpts { Kind = segKind.Selected, Q = segQ.Selected, Dir = outDir } });
            }
            queue.ScrollToBottom();
            UpdateSummary(); queue.Invalidate();
            if (startNow) EnsureWorker();
            return urls.Count;
        }

        public void Enqueue(string url) { if (EnsureTool()) AddUrls(url, true); }

        bool EnsureTool()
        {
            ytdlp = MainForm.FindTool("yt-dlp");
            if (ytdlp != null) return true;
            var r = MessageBox.Show(FindForm(), "Para baixar vídeos da internet o programa usa o yt-dlp (gratuito e de código aberto), que ainda não está instalado.\n\nQuer instalar agora pelo winget? Uma janela vai abrir e, quando terminar, é só clicar em Baixar de novo.", "yt-dlp não encontrado", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (r == DialogResult.Yes)
            {
                try { Process.Start("cmd.exe", "/c winget install --id yt-dlp.yt-dlp -e --accept-source-agreements --accept-package-agreements & pause"); } catch { }
            }
            return false;
        }

        bool updatingTool;
        void UpdateTool()
        {
            if (updatingTool) return;
            ytdlp = MainForm.FindTool("yt-dlp");
            if (ytdlp == null) { EnsureTool(); return; }
            updatingTool = true; lnkUpdate.Text = "atualizando…"; LayoutAll();
            string exe = ytdlp;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string msg;
                try
                {
                    var psi = new ProcessStartInfo(exe, "-U") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
                    using (var p = Process.Start(psi))
                    {
                        string o = p.StandardOutput.ReadToEnd(), e = p.StandardError.ReadToEnd();
                        if (!p.WaitForExit(120000)) { try { p.Kill(); } catch { } msg = "A atualização demorou demais. Tente de novo."; }
                        else if (p.ExitCode == 0) msg = o.Contains("up to date") ? "O yt-dlp já está na versão mais recente." : "yt-dlp atualizado com sucesso.";
                        else msg = "Não consegui atualizar o yt-dlp automaticamente.\n\n" + (e.Trim() != "" ? e.Trim() : o.Trim()) + "\n\nSe ele foi instalado pelo winget, rode no terminal: winget upgrade yt-dlp.yt-dlp";
                    }
                }
                catch (Exception ex) { msg = "Não consegui atualizar o yt-dlp: " + ex.Message; }
                Ui(delegate { updatingTool = false; lnkUpdate.Text = "atualizar yt-dlp"; LayoutAll(); MessageBox.Show(FindForm(), msg, "yt-dlp", MessageBoxButtons.OK, MessageBoxIcon.Information); });
            });
        }

        void UpdateSummary()
        {
            int wait, done, err;
            lock (lk)
            {
                wait = items.Count(x => x.State == ItemState.Waiting || x.State == ItemState.Working);
                done = items.Count(x => x.State == ItemState.Done);
                err = items.Count(x => x.State == ItemState.Error);
            }
            var parts = new List<string>();
            if (wait > 0) parts.Add(wait + " na fila");
            if (done > 0) parts.Add(done + (done == 1 ? " baixado" : " baixados"));
            if (err > 0) parts.Add(err + " com erro");
            lblSummary.Text = string.Join("  ·  ", parts);
        }

        void QueueClick(QueueItem it, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right) return;
            var menu = new ContextMenuStrip();
            menu.Renderer = new ToolStripProfessionalRenderer(new DarkColors());
            menu.BackColor = Theme.Card; menu.ForeColor = Theme.Text;
            if (it.OutPath != null && File.Exists(it.OutPath))
            {
                menu.Items.Add("Abrir arquivo baixado", null, delegate { try { Process.Start(it.OutPath); } catch { } });
                menu.Items.Add("Mostrar na pasta", null, delegate { OpenFolder(it); });
            }
            menu.Items.Add("Copiar link", null, delegate { try { Clipboard.SetText(it.Path); } catch { } });
            if (it.State != ItemState.Working)
                menu.Items.Add("Remover da fila", null, delegate { lock (lk) items.Remove(it); UpdateSummary(); queue.Invalidate(); });
            if (it.State == ItemState.Error || it.State == ItemState.Canceled)
                menu.Items.Add("Tentar de novo", null, delegate { it.State = ItemState.Waiting; it.Status = "Aguardando"; it.Progress = 0; UpdateSummary(); queue.Invalidate(); if (EnsureTool()) EnsureWorker(); });
            foreach (ToolStripItem mi in menu.Items) mi.ForeColor = Theme.Text;
            menu.Show(queue, e.Location);
        }

        void OpenFolder(QueueItem it)
        {
            try
            {
                if (it.OutPath != null && File.Exists(it.OutPath)) Process.Start("explorer.exe", "/select,\"" + it.OutPath + "\"");
                else { var o = it.Tag as DlOpts; if (o != null && Directory.Exists(o.Dir)) Process.Start("explorer.exe", "\"" + o.Dir + "\""); }
            }
            catch { }
        }

        // ---------- execucao ----------

        public bool IsBusy { get { return running; } }

        public void CancelAll()
        {
            cancel = true;
            KillTree(cur);
        }

        static void KillTree(Process p)
        {
            try
            {
                if (p == null || p.HasExited) return;
                var k = Process.Start(new ProcessStartInfo("taskkill", "/T /F /PID " + p.Id) { CreateNoWindow = true, UseShellExecute = false });
                if (k != null) k.WaitForExit(4000);
            }
            catch { }
        }

        void EnsureWorker()
        {
            lock (lk) { if (running) return; running = true; cancel = false; }
            btnStop.Visible = true; LayoutAll();
            new Thread(Work) { IsBackground = true }.Start();
        }

        void Ui(MethodInvoker a) { try { if (IsHandleCreated) BeginInvoke(a); } catch { } }
        void Repaint(bool force)
        {
            if (!force && (DateTime.Now - lastPaint).TotalMilliseconds < 120) return;
            lastPaint = DateTime.Now;
            Ui(delegate { queue.Invalidate(); });
        }

        void Work()
        {
            bool any = false;
            while (true)
            {
                QueueItem it;
                lock (lk)
                {
                    it = cancel ? null : items.FirstOrDefault(x => x.State == ItemState.Waiting);
                    if (it == null) { running = false; break; }
                    it.State = ItemState.Working; it.Progress = 0;
                }
                try { DownloadOne(it); }
                catch (Exception ex) { it.State = ItemState.Error; it.Status = "Erro: " + ex.Message; }
                if (it.State == ItemState.Done) any = true;
                Ui(delegate { UpdateSummary(); queue.Invalidate(); });
            }
            Ui(delegate
            {
                btnStop.Visible = false; LayoutAll(); UpdateSummary(); queue.Invalidate();
                if (any && !cancel) { try { System.Media.SystemSounds.Asterisk.Play(); } catch { } }
            });
        }

        static string Q(string s) { return "\"" + s + "\""; }
        static double D(string s)
        {
            double v;
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 0;
        }
        static string FmtT(double s)
        {
            var t = TimeSpan.FromSeconds(Math.Max(0, s));
            return t.TotalHours >= 1 ? string.Format("{0}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds) : string.Format("{0}:{1:00}", t.Minutes, t.Seconds);
        }

        void CheckJs()
        {
            if (jsChecked) return;
            jsChecked = true;
            string so, se;
            RunTool("--help", out so, out se);
            bool supports = so != null && so.Contains("--js-runtimes");
            nodePath = null;
            foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
            {
                try { var p = Path.Combine(d.Trim().Trim('"'), "node.exe"); if (d.Trim() != "" && File.Exists(p)) { nodePath = p; break; } } catch { }
            }
            jsOk = supports && nodePath != null;
        }

        string BuildArgs(DlOpts o)
        {
            CheckJs();
            var a = new List<string> { "--encoding", "utf-8", "--no-playlist", "--no-warnings", "--no-mtime", "--windows-filenames" };
            string ff = MainForm.FindTool("ffmpeg");
            if (ff != null) { a.Add("--ffmpeg-location"); a.Add(Q(Path.GetDirectoryName(ff))); }
            if (jsOk) { a.Add("--js-runtimes"); a.Add("node"); }
            if (o.Kind == 0)
            {
                a.Add("-f"); a.Add(Q("bv*+ba/b"));
                a.Add("-S"); a.Add(Q("res:" + VideoH[o.Q] + ",vcodec:h264,acodec:m4a"));
                a.Add("--merge-output-format"); a.Add("mp4");
            }
            else
            {
                a.Add("-f"); a.Add(Q("ba/b"));
                a.Add("-x"); a.Add("--audio-format"); a.Add("mp3");
                a.Add("--audio-quality"); a.Add(AudioK[o.Q] + "K");
                a.Add("--embed-metadata"); a.Add("--embed-thumbnail"); a.Add("--convert-thumbnails"); a.Add("jpg");
            }
            return string.Join(" ", a);
        }

        ProcessStartInfo MakePsi(string args)
        {
            var psi = new ProcessStartInfo(ytdlp, args);
            psi.UseShellExecute = false; psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8; psi.StandardErrorEncoding = Encoding.UTF8;
            psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
            psi.EnvironmentVariables["PYTHONUTF8"] = "1";
            return psi;
        }

        int RunTool(string args, out string stdout, out string stderr)
        {
            var sbErr = new StringBuilder();
            using (var p = new Process { StartInfo = MakePsi(args) })
            {
                p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (sbErr) sbErr.AppendLine(e.Data); };
                p.Start(); cur = p;
                p.BeginErrorReadLine();
                stdout = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                cur = null;
                lock (sbErr) stderr = sbErr.ToString();
                return p.ExitCode;
            }
        }

        void SetStatus(QueueItem it, string s) { it.Status = s; Repaint(true); }
        void Fail(QueueItem it, string msg) { it.State = ItemState.Error; it.Status = msg; it.OutPath = null; Repaint(true); }
        void Canceled(QueueItem it) { it.State = ItemState.Canceled; it.Status = "Cancelado"; it.Progress = 0; Repaint(true); }

        static string Friendly(string stderr, string url)
        {
            string last = "";
            foreach (var l in (stderr ?? "").Split('\n'))
            {
                var t = l.Trim();
                if (t.StartsWith("ERROR:")) last = t.Substring(6).Trim();
            }
            if (last == "") last = (stderr ?? "").Trim().Split('\n').Last().Trim();
            string low = last.ToLowerInvariant();
            string site = Regex.IsMatch(url ?? "", @"instagram\.com", RegexOptions.IgnoreCase) ? "Instagram" : Regex.IsMatch(url ?? "", @"tiktok\.com", RegexOptions.IgnoreCase) ? "TikTok" : Regex.IsMatch(url ?? "", @"(x|twitter)\.com", RegexOptions.IgnoreCase) ? "X" : null;
            if (low.Contains("login required") || low.Contains("log in") || low.Contains("logged-in") || low.Contains("cookies") || low.Contains("rate-limit") || low.Contains("sign in") || low.Contains("restricted video") || low.Contains("empty media response"))
                return (site ?? "Este site") + " exige login para este vídeo (conta privada, restrito ou limite de acessos). Só vídeos públicos funcionam por enquanto.";
            if (site == "Instagram" && (low.Contains("[instagram:user]") || low.Contains("unable to extract")))
                return "Não consegui ler este link do Instagram. Use o link de um post ou reel específico (instagram.com/reel/… ou /p/…); perfis não funcionam, e posts que exigem login também não.";
            if (low.Contains("no video could be found") || low.Contains("there is no video"))
                return "Não há vídeo neste link (pode ser só foto ou texto)";
            if (low.Contains("video unavailable")) return "Vídeo indisponível (removido ou bloqueado na sua região)";
            if (low.Contains("private video")) return "Este vídeo é privado";
            if (low.Contains("confirm your age") || low.Contains("age-restricted")) return "Vídeo com restrição de idade (exige login)";
            if (low.Contains("unsupported url")) return "Este link não é de um vídeo que eu consiga baixar";
            if (low.Contains("getaddrinfo") || low.Contains("urlopen error") || low.Contains("unable to download webpage") && low.Contains("connect")) return "Sem conexão com a internet";
            if (low.Contains("not a bot")) return "O site pediu para confirmar que você não é um robô. Tente de novo mais tarde.";
            if (last.Length > 150) last = last.Substring(0, 150) + "…";
            return "Falhou: " + last + "  (tente \"atualizar yt-dlp\")";
        }

        void DownloadOne(QueueItem it)
        {
            var o = (DlOpts)it.Tag;
            var sw = Stopwatch.StartNew();
            var started = DateTime.Now.AddSeconds(-2);
            try { Directory.CreateDirectory(o.Dir); } catch { Fail(it, "Não consegui usar a pasta de destino: " + o.Dir); return; }
            SetStatus(it, "Lendo informações do vídeo…");

            string so, se;
            int rc = RunTool(BuildArgs(o) + " --print " + Q("%(title)s|||%(duration)s|||%(requested_formats.1.format_id|)s") + " -- " + Q(it.Path), out so, out se);
            if (cancel) { Canceled(it); return; }
            if (rc != 0) { Fail(it, Friendly(se, it.Path)); return; }
            string title = "", second = "";
            foreach (var l in (so ?? "").Split('\n'))
            {
                var t = l.Trim();
                if (!t.Contains("|||")) continue;
                var f = t.Split(new[] { "|||" }, StringSplitOptions.None);
                title = f[0]; if (f.Length > 2) second = f[2];
            }
            if (title != "" && title != "NA") it.Name = title;
            int expected = (o.Kind == 0 && second != "" && second != "NA") ? 2 : 1;

            string args = BuildArgs(o) + " --progress --newline -P " + Q(o.Dir) + " -o " + Q("%(title).150s.%(ext)s")
                + " --progress-template " + Q("download:[PROGRESS]%(progress.downloaded_bytes)s|%(progress.total_bytes)s|%(progress.total_bytes_estimate)s|%(progress.speed)s|%(progress.eta)s|%(progress.filename)s")
                + " --progress-template " + Q("postprocess:[POST]%(progress.postprocessor)s|%(progress.status)s")
                + " --print " + Q("after_move:__FILE__%(filepath)s") + " --no-simulate -- " + Q(it.Path);

            var sbErr = new StringBuilder();
            string lastFile = null, finalPath = null; int part = 0;
            var files = new List<string>();
            int exit;
            SetStatus(it, "Iniciando download…");
            using (var p = new Process { StartInfo = MakePsi(args) })
            {
                p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (sbErr) sbErr.AppendLine(e.Data); };
                p.Start(); cur = p;
                if (cancel) KillTree(p);
                p.BeginErrorReadLine();
                string line;
                while ((line = p.StandardOutput.ReadLine()) != null)
                {
                    if (line.StartsWith("[PROGRESS]"))
                    {
                        var f = line.Substring(10).Split(new[] { '|' }, 6);
                        if (f.Length < 6) continue;
                        if (f[5] != lastFile) { lastFile = f[5]; part++; files.Add(lastFile); }
                        double dl = D(f[0]), tot = D(f[1]); if (tot <= 0) tot = D(f[2]);
                        double sp = D(f[3]), eta = D(f[4]);
                        double frac = tot > 0 ? Math.Min(1, dl / tot) : 0;
                        int pi = Math.Min(part, expected);
                        it.Progress = Math.Min(0.97, (pi - 1 + frac) / expected);
                        string st = "Baixando";
                        if (expected > 1) st += " (parte " + pi + " de " + expected + ")";
                        if (sp > 0) st += "  ·  " + MainForm.FmtSize((long)sp) + "/s";
                        if (eta > 0) st += "  ·  faltam " + FmtT(eta);
                        it.Status = st; Repaint(false);
                    }
                    else if (line.StartsWith("[POST]"))
                    {
                        string pp = line.Substring(6).Split('|')[0];
                        it.Progress = 0.98;
                        it.Status = pp == "ExtractAudio" ? "Convertendo para MP3…" : (pp == "Merger" ? "Juntando vídeo e áudio…" : "Finalizando…");
                        Repaint(true);
                    }
                    else if (line.StartsWith("__FILE__")) finalPath = line.Substring(8).Trim();
                }
                p.WaitForExit();
                exit = p.ExitCode;
                cur = null;
            }

            if (cancel)
            {
                foreach (var f in files) { TryDelete(f); TryDelete(f + ".part"); TryDelete(f + ".ytdl"); }
                Canceled(it); return;
            }
            if (exit != 0) { Fail(it, Friendly(sbErr.ToString(), it.Path)); return; }

            if (finalPath == null || !File.Exists(finalPath))
            {
                // plano B: o arquivo mais novo da pasta de destino
                var ext = o.Kind == 0 ? ".mp4" : ".mp3";
                var cand = new DirectoryInfo(o.Dir).GetFiles("*" + ext).Where(x => x.LastWriteTime >= started).OrderByDescending(x => x.LastWriteTime).FirstOrDefault();
                finalPath = cand != null ? cand.FullName : null;
            }
            if (finalPath == null || !File.Exists(finalPath)) { Fail(it, "O download terminou, mas não achei o arquivo na pasta de destino"); return; }

            it.OutPath = finalPath; it.Progress = 1; it.State = ItemState.Done;
            string what = o.Kind == 0 ? "MP4 · até " + VideoQ[o.Q] : "MP3 " + AudioK[o.Q] + " kbps";
            it.Status = MainForm.FmtSize(new FileInfo(finalPath).Length) + "   ·   " + what + "   ·   " + FmtT(sw.Elapsed.TotalSeconds) + "   ·   " + Path.GetFileName(finalPath);
            Repaint(true);
        }

        static void TryDelete(string f) { try { if (f != null && File.Exists(f)) File.Delete(f); } catch { } }
    }
}
