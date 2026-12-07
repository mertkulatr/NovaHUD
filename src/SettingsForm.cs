using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TufKeys
{
    /// Bölüm başlığı: küçük vurgu çizgisi + aralıklı büyük harf
    class SectionLabel : GControl
    {
        public SectionLabel() { Cursor = Cursors.Default; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; UI.Prep(g);
            using (var b = new SolidBrush(UI.A)) g.FillPolygon(b, Gfx.Para(0, Height / 2f - C(3), C(12), C(6), C(3)));
            using (var f = UI.F(8.5f, true))
            using (var b = new SolidBrush(UI.Dim))
                Gfx.DrawSpaced(g, Text, f, b, C(20), (Height - f.GetHeight(g)) / 2 + 1, C(1.6f));
        }
    }

    /// Salt bilgi kutusu (atanan tuş gibi)
    class InfoBox : GControl
    {
        public bool Active;
        public InfoBox() { Cursor = Cursors.Default; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; UI.Prep(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Gfx.Chamfer(r, C(7)))
            {
                using (var b = new SolidBrush(Active ? Gfx.Mix(UI.Card, UI.A, 0.12f) : UI.Card)) g.FillPath(b, path);
                using (var pen = new Pen(Active ? UI.A : UI.Border)) g.DrawPath(pen, path);
            }
            using (var f = new Font(UI.Icons, 11f))
            using (var b = new SolidBrush(UI.A)) g.DrawString("", f, b, new RectangleF(C(8), 0, C(30), Height), UI.Center);
            using (var b = new SolidBrush(Active ? UI.A : UI.Text))
                g.DrawString(Text, Font, b, new RectangleF(C(44), 0, Width - C(50), Height), UI.Left);
        }
    }

    class SettingsForm : Form
    {
        readonly App app;
        readonly Settings cfg;
        readonly PreviewBox preview;
        readonly List<NavButton> nav = new List<NavButton>();
        readonly List<Panel> pages = new List<Panel>();
        readonly InfoBox keyBox;
        readonly ListBox log;
        readonly List<Action> syncs = new List<Action>();
        int page;

        const int TitleH = 56, NavW = 200, CX = 222, CW = 696;

        public SettingsForm(App app)
        {
            this.app = app; cfg = app.Cfg;
            SetAccent();

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "TufKeys";
            Icon = app.TrayIcon;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = UI.Bg;
            ForeColor = UI.Text;
            Font = UI.F(9.5f, false);
            ClientSize = new Size(940, 760);
            DoubleBuffered = true;

            // Pencere düğmeleri
            var close = new GButton { Flat = true, Danger = true, Glyph = "", Bounds = new Rectangle(940 - 48, 0, 48, 38) };
            close.Click += delegate { Close(); };
            var min = new GButton { Flat = true, Glyph = "", Bounds = new Rectangle(940 - 96, 0, 48, 38) };
            min.Click += delegate { WindowState = FormWindowState.Minimized; };
            Controls.Add(close); Controls.Add(min);

            // Gezinme
            string[] names = { "Tema", "Ses", "Mikrofon", "Tuşlar", "Genel" };
            string[] glyphs = { "", "", "", "", "" };
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                var nb = new NavButton { Text = names[i], Glyph = glyphs[i], Font = UI.F(10.5f, true), Bounds = new Rectangle(0, TitleH + 22 + i * 50, NavW, 46) };
                nb.Click += delegate { ShowPage(idx); };
                nav.Add(nb); Controls.Add(nb);
            }

            // Önizleme
            preview = new PreviewBox(cfg) { Bounds = new Rectangle(CX, TitleH + 16, CW, 200) };
            Controls.Add(preview);
            int by = TitleH + 226, bx = CX;
            AddBtn("", "ARTIR", ref bx, by, 104, delegate { preview.VolumeStep(1); });
            AddBtn("", "AZALT", ref bx, by, 104, delegate { preview.VolumeStep(-1); });
            AddBtn("", "SESSİZ", ref bx, by, 112, delegate { preview.ToggleMute(); });
            AddBtn("", "MİKROFON", ref bx, by, 130, delegate { preview.ToggleMic(); });
            var real = new GButton { Primary = true, Text = "EKRANDA DENE", Glyph = "", Font = UI.F(9f, true), Bounds = new Rectangle(CX + CW - 170, by, 170, 34) };
            real.Click += delegate { if (page == 2) app.PreviewMic(); else app.PreviewVolume(); };
            Controls.Add(real);

            int py = TitleH + 278, ph = 760 - py - 14;
            for (int i = 0; i < names.Length; i++)
            {
                var p = new Panel { Bounds = new Rectangle(CX, py, CW, ph), BackColor = UI.Bg, Visible = false };
                pages.Add(p); Controls.Add(p);
            }

            BuildTheme(pages[0]);
            BuildVolume(pages[1]);
            BuildMic(pages[2]);
            keyBox = new InfoBox { Font = UI.F(10.5f, true) };
            log = new ListBox();
            BuildKeys(pages[3]);
            BuildGeneral(pages[4]);

            app.Learned += OnLearned;
            app.KeyLogged += OnKey;
            cfg.Changed += OnCfgChanged;
            ShowPage(0);
            ResumeLayout(false);
        }

        void AddBtn(string glyph, string text, ref int x, int y, int w, EventHandler click)
        {
            var b = new GButton { Text = text, Glyph = glyph, Font = UI.F(9f, true), Bounds = new Rectangle(x, y, w, 34) };
            b.Click += click;
            Controls.Add(b);
            x += w + 8;
        }

        public void ShowPageForShot(int i) { ShowPage(i); }

        void ShowPage(int i)
        {
            page = i;
            for (int k = 0; k < pages.Count; k++) { pages[k].Visible = k == i; nav[k].Selected = k == i; nav[k].Invalidate(); }
            preview.DemoMode = i == 1 ? 0 : (i == 2 ? 1 : -1);
            if (i == 1) preview.Poke(0); else if (i == 2) preview.Poke(1);
        }

        void SetAccent() { UI.A = cfg.UiA; UI.B = cfg.UiB; }

        void OnCfgChanged()
        {
            SetAccent();
            Invalidate(true);
        }

        void Changed(int mode) { cfg.Notify(); preview.Poke(mode); }

        // ---------- yardımcılar ----------
        static SectionLabel Sec(Panel p, string text, int x, int y, int w)
        {
            var s = new SectionLabel { Text = text, Font = UI.F(8.5f, true), Bounds = new Rectangle(x, y, w, 20) };
            p.Controls.Add(s); return s;
        }

        static Label Hint(Panel p, string text, int x, int y, int w, int h)
        {
            var l = new Label { Text = text, ForeColor = UI.Dim, BackColor = Color.Transparent, Font = UI.F(9f, false), Bounds = new Rectangle(x, y, w, h) };
            p.Controls.Add(l); return l;
        }

        GChips Chips(Panel p, Rectangle r, int sel, Action<int> set, int mode, params string[] items)
        {
            var c = new GChips(items) { Font = UI.F(9.5f, true), Bounds = r };
            c.SetSilently(sel);
            c.SelectedChanged += delegate { set(c.Selected); Changed(mode); };
            p.Controls.Add(c); return c;
        }

        GToggle Toggle(Panel p, Rectangle r, string text, bool val, Action<bool> set, int mode)
        {
            var t = new GToggle { Text = text, Font = UI.F(9.5f, false), Bounds = r };
            t.SetSilently(val);
            t.CheckedChanged += delegate { set(t.Checked); Changed(mode); };
            p.Controls.Add(t); return t;
        }

        ColorButton ColorBtn(Panel p, Rectangle r, string text, Color val, Action<Color> set, int mode)
        {
            var c = new ColorButton(val) { Text = text, Font = UI.F(9.5f, false), Bounds = r };
            c.ColorChanged += delegate { set(c.Value); Changed(mode); };
            p.Controls.Add(c); return c;
        }

        GSlider Slider(Panel p, Rectangle r, int min, int max, int val, Func<int, string> fmt, Action<int> set, int mode)
        {
            var s = new GSlider(min, max, val) { Format = fmt, Font = UI.F(9.5f, true), Bounds = r };
            s.ValueChanged += delegate { set(s.Value); Changed(mode); };
            p.Controls.Add(s); return s;
        }

        // ---------- Sayfalar ----------
        void BuildTheme(Panel p)
        {
            Sec(p, "RENK TEMASI", 0, 0, 300);
            var tp = new ThemePicker(cfg) { Font = UI.F(9.5f, true), Bounds = new Rectangle(0, 26, CW, 124) };
            tp.Picked += delegate { Changed(0); };
            p.Controls.Add(tp);

            Sec(p, "ÖZEL TEMA RENKLERİ", 0, 166, 300);
            ColorButton c1 = null, c2 = null;
            c1 = ColorBtn(p, new Rectangle(0, 192, 166, 38), "Renk 1", cfg.CustomA, v => { cfg.CustomA = v; cfg.Theme = "custom"; tp.Invalidate(); }, 0);
            c2 = ColorBtn(p, new Rectangle(176, 192, 166, 38), "Renk 2", cfg.CustomB, v => { cfg.CustomB = v; cfg.Theme = "custom"; tp.Invalidate(); }, 0);

            Sec(p, "PANEL ŞEKLİ", 362, 166, 300);
            var shape = Chips(p, new Rectangle(362, 192, 334, 38), cfg.Shape, v => cfg.Shape = v, 0, "HUD", "Kapsül", "Keskin");

            Sec(p, "EFEKTLER", 0, 248, 300);
            var glow = Toggle(p, new Rectangle(0, 274, 170, 30), "Neon parlama", cfg.Glow, v => cfg.Glow = v, 0);
            var scan = Toggle(p, new Rectangle(184, 274, 190, 30), "Tarama çizgileri", cfg.Scanlines, v => cfg.Scanlines = v, 0);
            var br = Toggle(p, new Rectangle(388, 274, 200, 30), "Köşe çerçeveleri", cfg.Brackets, v => cfg.Brackets = v, 0);

            Sec(p, "ARKA PLAN OPAKLIĞI", 0, 320, 300);
            var op = Slider(p, new Rectangle(0, 344, 420, 34), 40, 100, cfg.BgOpacity, v => "%" + v, v => cfg.BgOpacity = v, 0);

            syncs.Add(() => { tp.Invalidate(); c1.Value = cfg.CustomA; c2.Value = cfg.CustomB; shape.SetSilently(cfg.Shape);
                glow.SetSilently(cfg.Glow); scan.SetSilently(cfg.Scanlines); br.SetSilently(cfg.Brackets); op.SetSilently(cfg.BgOpacity); });
        }

        void BuildVolume(Panel p)
        {
            Sec(p, "GÖSTERGE STİLİ", 0, 0, 300);
            var st = Chips(p, new Rectangle(0, 26, CW, 42), cfg.VolStyle, v => cfg.VolStyle = v, 0, "Neon Çubuk", "LED Segment", "Dairesel", "Ekolayzer");
            Sec(p, "SES ADIMI", 0, 90, 300);
            var step = Slider(p, new Rectangle(0, 116, 420, 34), 1, 10, cfg.Step, v => "%" + v, v => cfg.Step = v, 0);
            Sec(p, "SESSİZ RENGİ", 0, 172, 300);
            var mc = ColorBtn(p, new Rectangle(0, 198, 200, 38), "Sessiz rengi", cfg.MuteColor, v => cfg.MuteColor = v, 0);
            Hint(p, "Ses tuşlarına her basışta ses, seçtiğiniz adım kadar değişir. Tuşu basılı tutarsanız sürekli değişir. " +
                    "Ekolayzer stilinde çubuklar gösterge açıkken canlı olarak oynar.", 0, 254, 600, 48);
            syncs.Add(() => { st.SetSilently(cfg.VolStyle); step.SetSilently(cfg.Step); mc.Value = cfg.MuteColor; });
        }

        void BuildMic(Panel p)
        {
            Sec(p, "ANİMASYON STİLİ", 0, 0, 300);
            var st = Chips(p, new Rectangle(0, 26, CW, 42), cfg.MicStyle, v => cfg.MicStyle = v, 1, "Nabız", "Glitch", "Radar", "Dalga");
            Sec(p, "RENKLER", 0, 90, 300);
            var on = ColorBtn(p, new Rectangle(0, 116, 200, 38), "Açık rengi", cfg.MicOnColor, v => cfg.MicOnColor = v, 1);
            var off = ColorBtn(p, new Rectangle(210, 116, 200, 38), "Kapalı rengi", cfg.MicOffColor, v => cfg.MicOffColor = v, 1);
            Sec(p, "KAPALIYKEN EKRAN ROZETİ", 0, 174, 300);
            var badge = Toggle(p, new Rectangle(0, 200, 460, 30), "Mikrofon kapalıyken köşede küçük bir simge göster", cfg.MicBadge, v => cfg.MicBadge = v, 1);
            var corner = Chips(p, new Rectangle(0, 240, 460, 36), cfg.BadgeCorner, v => cfg.BadgeCorner = v, 1, "Sağ üst", "Sol üst", "Sağ alt", "Sol alt");
            Hint(p, "Rozet, toplantı veya oyun sırasında mikrofonunuzun kapalı olduğunu sürekli hatırlatır.", 0, 290, 600, 40);
            syncs.Add(() => { st.SetSilently(cfg.MicStyle); on.Value = cfg.MicOnColor; off.Value = cfg.MicOffColor;
                badge.SetSilently(cfg.MicBadge); corner.SetSilently(cfg.BadgeCorner); });
        }

        void BuildKeys(Panel p)
        {
            Sec(p, "MİKROFON TUŞU", 0, 0, 300);
            keyBox.Bounds = new Rectangle(0, 26, 440, 38);
            p.Controls.Add(keyBox);
            RefreshKey();
            var learn = new GButton { Primary = true, Text = "Tuşu öğren", Font = UI.F(9.5f, true), Bounds = new Rectangle(452, 26, 120, 38) };
            learn.Click += delegate { app.StartLearning(); keyBox.Text = "Şimdi mikrofon tuşuna basın…   (Esc = iptal)"; keyBox.Active = true; keyBox.Invalidate(); };
            var clear = new GButton { Text = "Temizle", Font = UI.F(9.5f, true), Bounds = new Rectangle(582, 26, 114, 38) };
            clear.Click += delegate { cfg.MicVk = 0; cfg.MicMods = 0; cfg.Notify(); RefreshKey(); };
            p.Controls.Add(learn); p.Controls.Add(clear);

            Toggle(p, new Rectangle(0, 80, 420, 30), "ASUS mikrofon sinyalini dinle (0x7C)", cfg.AsusWmi, v => cfg.AsusWmi = v, 1);
            Toggle(p, new Rectangle(0, 114, 420, 30), "Windows mikrofon komutunu dinle (APPCOMMAND)", cfg.AppCommand, v => cfg.AppCommand = v, 1);

            Sec(p, "TUŞ TESTİ — SON BASILAN TUŞLAR", 0, 160, 400);
            log.Bounds = new Rectangle(0, 186, CW, 124);
            log.BackColor = UI.Card; log.ForeColor = UI.Dim; log.BorderStyle = BorderStyle.None;
            log.Font = new Font(Gfx.Mono, 9f); log.IntegralHeight = false;
            p.Controls.Add(log);
            Hint(p, "Mikrofon tuşu ASUS sürücüsüyle zaten çalışıyorsa atama gerekmez.", 0, 316, 600, 22);
        }

        void BuildGeneral(Panel p)
        {
            Sec(p, "GÖSTERGE KONUMU", 0, 0, 300);
            var pos = Chips(p, new Rectangle(0, 26, CW, 38), cfg.Position, v => cfg.Position = v, 0, "Alt orta", "Üst orta", "Sağ üst", "Sol üst");
            Sec(p, "BOYUT", 0, 82, 300);
            var size = Chips(p, new Rectangle(0, 108, 334, 38), cfg.Size, v => cfg.Size = v, 0, "Küçük", "Normal", "Büyük");
            Sec(p, "GİRİŞ ANİMASYONU", 362, 82, 300);
            var entry = Chips(p, new Rectangle(362, 108, 334, 38), cfg.Entry, v => cfg.Entry = v, 0, "Kayma", "Büyüme", "Açılma");
            Sec(p, "EKRANDA KALMA SÜRESİ", 0, 164, 300);
            var dur = Slider(p, new Rectangle(0, 190, 420, 34), 10, 50, cfg.Duration, v => (v / 10.0).ToString("0.0") + " sn", v => cfg.Duration = v, 0);

            var auto = new GToggle { Text = "Windows ile başlat", Font = UI.F(9.5f, false), Bounds = new Rectangle(0, 244, 260, 30) };
            auto.SetSilently(Settings.AutoStart);
            auto.CheckedChanged += delegate { try { Settings.AutoStart = auto.Checked; } catch { } };
            p.Controls.Add(auto);

            var reset = new GButton { Text = "Görünümü varsayılana döndür", Glyph = "", Font = UI.F(9.5f, true), Bounds = new Rectangle(0, 290, 270, 38) };
            reset.Click += delegate
            {
                cfg.ResetLook(); cfg.Notify();
                foreach (var s in syncs) s();
                pos.SetSilently(cfg.Position); size.SetSilently(cfg.Size); entry.SetSilently(cfg.Entry); dur.SetSilently(cfg.Duration);
                preview.Poke(0);
            };
            p.Controls.Add(reset);
            var ver = new Label { Text = "TufKeys v1.1  •  github.com/mertkulatr/TufKeys", ForeColor = UI.Dim, BackColor = Color.Transparent, Font = UI.F(8.5f, false), AutoSize = true, Location = new Point(400, 300) };
            p.Controls.Add(ver);
        }

        // ---------- Tuş öğrenme / test ----------
        void RefreshKey()
        {
            keyBox.Active = false;
            keyBox.Text = Settings.KeyName(cfg.MicVk, cfg.MicMods);
            keyBox.Invalidate();
        }

        void OnLearned(int vk, int mods) { RefreshKey(); }

        void OnKey(string s)
        {
            log.Items.Insert(0, s);
            while (log.Items.Count > 40) log.Items.RemoveAt(log.Items.Count - 1);
        }

        // ---------- Pencere ----------
        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; /* CS_DROPSHADOW */ cp.Style |= 0x20000; /* WS_MINIMIZEBOX */ return cp; }
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x84 && m.Result.ToInt32() == 1) // WM_NCHITTEST, HTCLIENT
            {
                var pt = PointToClient(new Point((short)(m.LParam.ToInt32() & 0xFFFF), (short)((m.LParam.ToInt32() >> 16) & 0xFFFF)));
                if (pt.Y < TitleH * UI.S) m.Result = new IntPtr(2); // HTCAPTION
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; UI.Prep(g);
            float s = UI.S, th = TitleH * s, nw = NavW * s;
            using (var b = new SolidBrush(UI.Side)) { g.FillRectangle(b, 0, 0, ClientSize.Width, th); g.FillRectangle(b, 0, th, nw, ClientSize.Height); }
            using (var b = new LinearGradientBrush(new RectangleF(0, th - 1, ClientSize.Width, 2), UI.A, Gfx.A(UI.B, 0), 0f))
                g.FillRectangle(b, 0, th - 1, ClientSize.Width, 1.5f);
            using (var pen = new Pen(UI.Border)) g.DrawLine(pen, nw, th, nw, ClientSize.Height);

            // logo
            var lr = new RectangleF(18 * s, 12 * s, 32 * s, 32 * s);
            using (var path = Gfx.Chamfer4(lr, 7 * s))
            {
                using (var pen = new Pen(Gfx.A(UI.A, 0.3f), 6 * s) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
                using (var b = new LinearGradientBrush(lr, UI.A, UI.B, 45f)) g.FillPath(b, path);
            }
            using (var f = new Font(UI.Icons, 12f))
            using (var b = new SolidBrush(UI.On(UI.A))) g.DrawString("", f, b, lr, UI.Center);
            using (var f = UI.F(15f, true))
            {
                using (var b = new SolidBrush(UI.A)) g.DrawString("TUF", f, b, 60 * s, 6 * s);
                float w = g.MeasureString("TUF", f).Width - 6 * s;
                using (var b = new SolidBrush(UI.Text)) g.DrawString("KEYS", f, b, 60 * s + w, 6 * s);
            }
            using (var f = UI.F(7.5f, true))
            using (var b = new SolidBrush(UI.Dim)) Gfx.DrawSpaced(g, "SES & MİKROFON KONTROL", f, b, 63 * s, 33 * s, 1.5f * s);

            // nav alt bilgi
            using (var f = UI.F(8f, false))
            using (var b = new SolidBrush(UI.Dim)) g.DrawString("Ayarlar anında kaydedilir", f, b, 20 * s, ClientSize.Height - 34 * s);

            using (var pen = new Pen(UI.Border)) g.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            app.Learned -= OnLearned;
            app.KeyLogged -= OnKey;
            cfg.Changed -= OnCfgChanged;
            app.CancelLearning();
            base.OnFormClosed(e);
        }
    }
}
