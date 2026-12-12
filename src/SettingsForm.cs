using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NovaHUD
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

    /// Salt bilgi kutusu (atanan tuş, donanım durumu gibi)
    class InfoBox : GControl
    {
        public bool Active;
        public string Glyph = "";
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
            using (var b = new SolidBrush(UI.A)) g.DrawString(Glyph, f, b, new RectangleF(C(8), 0, C(30), Height), UI.Center);
            using (var b = new SolidBrush(Active ? UI.A : UI.Text))
                g.DrawString(Text, Font, b, new RectangleF(C(44), 0, Width - C(50), Height), UI.Left);
        }
    }

    /// Şu an çalan medya kutusu
    class NowPlaying : GControl
    {
        public MediaInfo Info;
        public string Empty = "Şu an çalan bir şey yok";
        public NowPlaying() { Cursor = Cursors.Default; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; UI.Prep(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color br = Info != null ? Info.Brand : UI.Border;
            using (var path = Gfx.Chamfer(r, C(8)))
            {
                using (var b = new SolidBrush(UI.Card)) g.FillPath(b, path);
                using (var pen = new Pen(Info != null ? Gfx.A(br, 0.8f) : UI.Border)) g.DrawPath(pen, path);
            }
            float s = Height - C(16);
            var ar = new RectangleF(C(8), C(8), s, s);
            if (Info != null && Info.Art != null)
                using (var p = Gfx.Chamfer4(ar, C(5))) { g.SetClip(p); g.DrawImage(Info.Art, ar); g.ResetClip(); }
            else
                using (var p = Gfx.Chamfer4(ar, C(5)))
                {
                    using (var b = new SolidBrush(Gfx.A(br, 0.2f))) g.FillPath(b, p);
                    using (var f = new Font(UI.Icons, 13f)) using (var b = new SolidBrush(Info != null ? br : UI.Dim)) g.DrawString("", f, b, ar, UI.Center);
                }
            float x = ar.Right + C(12);
            if (Info == null)
            {
                using (var b = new SolidBrush(UI.Dim)) g.DrawString(Empty, Font, b, new RectangleF(x, 0, Width - x - C(10), Height), UI.Left);
                return;
            }
            using (var f = UI.F(10.5f, true)) using (var b = new SolidBrush(UI.Text))
                g.DrawString(Info.Title, f, b, new RectangleF(x, C(8), Width - x - C(10), Height / 2f - C(6)), UI.Left);
            string sub = (Info.Artist.Length > 0 ? Info.Artist + "   •   " : "") + Info.Source + (Info.Playing ? "" : "   •   duraklatıldı");
            using (var b = new SolidBrush(br)) g.DrawString(sub, Font, b, new RectangleF(x, Height / 2f, Width - x - C(10), Height / 2f - C(8)), UI.Left);
        }
    }

    /// Hazır renk kutucukları
    class SwatchRow : GControl
    {
        public readonly Color[] Colors =
        {
            Color.FromArgb(255, 30, 30), Color.FromArgb(255, 120, 0), Color.FromArgb(255, 214, 10), Color.FromArgb(40, 255, 90),
            Color.FromArgb(0, 220, 255), Color.FromArgb(30, 80, 255), Color.FromArgb(200, 40, 255), Color.White
        };
        public Color Selected;
        int hov = -1;
        public event Action<Color> Picked;

        RectangleF Item(int i)
        {
            float gap = C(8), w = (Width - 1 - gap * (Colors.Length - 1)) / Colors.Length;
            return new RectangleF(i * (w + gap) + 0.5f, 0.5f, w, Height - 1.5f);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = -1; for (int i = 0; i < Colors.Length; i++) if (Item(i).Contains(e.Location)) h = i;
            if (h != hov) { hov = h; Invalidate(); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { hov = -1; base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            for (int i = 0; i < Colors.Length; i++)
                if (Item(i).Contains(e.Location)) { Selected = Colors[i]; Invalidate(); if (Picked != null) Picked(Colors[i]); }
            base.OnMouseClick(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; UI.Prep(g);
            for (int i = 0; i < Colors.Length; i++)
            {
                var r = Item(i);
                bool sel = Selected.ToArgb() == Colors[i].ToArgb();
                using (var path = Gfx.Chamfer(r, C(7)))
                {
                    if (sel || i == hov) using (var pen = new Pen(Gfx.A(Colors[i], 0.35f), C(6)) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
                    using (var b = new SolidBrush(Colors[i])) g.FillPath(b, path);
                    if (sel) using (var pen = new Pen(UI.Text, C(2))) g.DrawPath(pen, path);
                }
            }
        }
    }

    class SettingsForm : Form
    {
        readonly App app;
        readonly Settings cfg;
        readonly PreviewBox preview;
        readonly List<NavButton> nav = new List<NavButton>();
        readonly List<Panel> pages = new List<Panel>();
        readonly List<Control> rowButtons = new List<Control>();
        readonly InfoBox[] keyBoxes = new InfoBox[4];
        readonly ListBox log;
        readonly List<Action> syncs = new List<Action>();
        readonly Timer live = new Timer { Interval = 1000 };
        NowPlaying nowPlaying;
        GButton real;
        InfoBox fanStatus;
        GChips fanChips, kbdChips;
        int page;

        const int H = 800, TitleH = 56, NavW = 200, CX = 222, CW = 696, BarY = TitleH + 226;
        const int PVol = 1, PMic = 2, PMedia = 3, PKbd = 4, PFan = 5;

        public SettingsForm(App app)
        {
            this.app = app; cfg = app.Cfg;
            SetAccent();

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = Settings.AppName;
            Icon = app.TrayIcon;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = UI.Bg;
            ForeColor = UI.Text;
            Font = UI.F(9.5f, false);
            ClientSize = new Size(940, H);
            DoubleBuffered = true;

            var close = new GButton { Flat = true, Danger = true, Glyph = "", Bounds = new Rectangle(940 - 48, 0, 48, 38) };
            close.Click += delegate { Close(); };
            var min = new GButton { Flat = true, Glyph = "", Bounds = new Rectangle(940 - 96, 0, 48, 38) };
            min.Click += delegate { WindowState = FormWindowState.Minimized; };
            Controls.Add(close); Controls.Add(min);

            string[] names = { "Görünüm", "Ses", "Mikrofon", "Medya", "Klavye", "Fan", "Tuşlar", "Genel" };
            string[] glyphs = { "", "", "", "", "", "", "", "" };
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                var nb = new NavButton { Text = names[i], Glyph = glyphs[i], Font = UI.F(10.5f, true), Bounds = new Rectangle(0, TitleH + 18 + i * 48, NavW, 44) };
                nb.Click += delegate { ShowPage(idx); };
                nav.Add(nb); Controls.Add(nb);
            }

            preview = new PreviewBox(cfg) { Bounds = new Rectangle(CX, TitleH + 16, CW, 200), MediaSource = () => app.Media.Current };
            Controls.Add(preview);
            real = new GButton { Primary = true, Text = "EKRANDA DENE", Glyph = "", Font = UI.F(9f, true), Bounds = new Rectangle(CX + CW - 170, BarY, 170, 34) };
            real.Click += delegate
            {
                switch (page)
                {
                    case PMic: app.PreviewMic(); break;
                    case PMedia: app.PreviewMedia(); break;
                    case PKbd: app.PreviewKbd(); break;
                    case PFan: app.PreviewFan(); break;
                    default: app.PreviewVolume(); break;
                }
            };
            Controls.Add(real);

            int py = TitleH + 278, ph = H - py - 14;
            for (int i = 0; i < names.Length; i++)
            {
                var p = new Panel { Bounds = new Rectangle(CX, py, CW, ph), BackColor = UI.Bg, Visible = false };
                pages.Add(p); Controls.Add(p);
            }

            BuildLook(pages[0]);
            BuildVolume(pages[1]);
            BuildMic(pages[2]);
            BuildMedia(pages[3]);
            BuildKbd(pages[4]);
            BuildFan(pages[5]);
            log = new ListBox();
            BuildKeys(pages[6]);
            BuildGeneral(pages[7]);

            app.Learned += OnLearned;
            app.KeyLogged += OnKey;
            cfg.Changed += OnCfgChanged;
            live.Tick += delegate { RefreshLive(); };
            live.Start();
            RefreshLive();
            ShowPage(0);
            ResumeLayout(false);
        }

        // ---------- önizleme düğmeleri (sayfaya göre) ----------
        bool loaded;

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            loaded = true;
            BuildRow(page);
        }

        void BuildRow(int p)
        {
            if (!loaded) return;
            foreach (var c in rowButtons) { Controls.Remove(c); c.Dispose(); }
            rowButtons.Clear();
            int x = CX;
            switch (p)
            {
                case PVol:
                    AddBtn("", "ARTIR", ref x, 104, delegate { preview.VolumeStep(1); });
                    AddBtn("", "AZALT", ref x, 104, delegate { preview.VolumeStep(-1); });
                    AddBtn("", "SESSİZ", ref x, 112, delegate { preview.ToggleMute(); });
                    break;
                case PMic: AddBtn("", "MİKROFONU AÇ / KAPAT", ref x, 220, delegate { preview.ToggleMic(); }); break;
                case PMedia: AddBtn("", "MEDYAYI GÖSTER", ref x, 180, delegate { preview.ShowMedia(); }); break;
                case PKbd: AddBtn("", "IŞIK SEVİYESİ", ref x, 170, delegate { preview.KbdStep(); }); break;
                case PFan: AddBtn("", "FAN MODU", ref x, 150, delegate { preview.FanStep(); }); break;
                default:
                    AddBtn("", "SES", ref x, 80, delegate { preview.VolumeStep(1); });
                    AddBtn("", "MİKROFON", ref x, 120, delegate { preview.ToggleMic(); });
                    AddBtn("", "MEDYA", ref x, 96, delegate { preview.ShowMedia(); });
                    AddBtn("", "KLAVYE", ref x, 100, delegate { preview.KbdStep(); });
                    AddBtn("", "FAN", ref x, 76, delegate { preview.FanStep(); });
                    break;
            }
        }

        void AddBtn(string glyph, string text, ref int x, int w, EventHandler click)
        {
            float k = real.Width / 170f; // gerçek ölçek, otomatik ölçeklenmiş düğmeden
            var b = new GButton { Text = text, Glyph = glyph, Font = UI.F(9f, true), Bounds = new Rectangle(preview.Left + (int)((x - CX) * k), real.Top, (int)(w * k), real.Height) };
            b.Click += click;
            Controls.Add(b);
            rowButtons.Add(b);
            x += w + 8;
        }

        public void ShowPageForShot(int i) { ShowPage(i); }

        void ShowPage(int i)
        {
            page = i;
            for (int k = 0; k < pages.Count; k++) { pages[k].Visible = k == i; nav[k].Selected = k == i; nav[k].Invalidate(); }
            BuildRow(i);
            int demo = i == PVol ? 0 : i == PMic ? 1 : i == PMedia ? 2 : i == PKbd ? 3 : i == PFan ? 4 : -1;
            preview.DemoMode = demo;
            if (demo >= 0) preview.Poke(demo);
        }

        void SetAccent() { UI.A = cfg.UiA; UI.B = cfg.UiB; }

        void OnCfgChanged() { SetAccent(); Invalidate(true); }

        void Changed(int mode) { cfg.Notify(); preview.Poke(mode); }

        void RefreshLive()
        {
            if (nowPlaying != null) { nowPlaying.Info = app.Media.Current; nowPlaying.Invalidate(); }
            if (fanStatus != null && app.HasAsus)
            {
                int p = app.FanMode();
                string t = app.FanText();
                fanStatus.Text = "Mod: " + AsusAcpi.PerfName(p) + (t != null ? "     •     " + t : "");
                fanStatus.Invalidate();
                if (fanChips != null) fanChips.SetSilently(p == AsusAcpi.FanSilent ? 0 : p == AsusAcpi.FanBalanced ? 1 : p == AsusAcpi.FanTurbo ? 2 : -1);
                if (kbdChips != null) kbdChips.SetSilently(AsusAcpi.KbdLevel);
            }
        }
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
        void BuildLook(Panel p)
        {
            Sec(p, "GÖRÜNÜM STİLİ", 0, 0, 300);
            var skin = Chips(p, new Rectangle(0, 26, CW, 40), cfg.Skin, v => cfg.Skin = v, 0, "Gaming", "Ofis", "Windows XP", "Windows 7", "macOS");

            Sec(p, "RENK TEMASI  (GAMING)", 0, 84, 300);
            var tp = new ThemePicker(cfg) { Font = UI.F(9.5f, true), Bounds = new Rectangle(0, 110, CW, 110) };
            tp.Picked += delegate { if (cfg.Skin != 0) { cfg.Skin = 0; skin.SetSilently(0); } Changed(0); };
            p.Controls.Add(tp);

            Sec(p, "ÖZEL TEMA RENKLERİ", 0, 234, 300);
            ColorButton c1 = null, c2 = null;
            c1 = ColorBtn(p, new Rectangle(0, 260, 166, 38), "Renk 1", cfg.CustomA, v => { cfg.CustomA = v; cfg.Theme = "custom"; tp.Invalidate(); }, 0);
            c2 = ColorBtn(p, new Rectangle(176, 260, 166, 38), "Renk 2", cfg.CustomB, v => { cfg.CustomB = v; cfg.Theme = "custom"; tp.Invalidate(); }, 0);

            Sec(p, "PANEL ŞEKLİ  (GAMING)", 362, 234, 334);
            var shape = Chips(p, new Rectangle(362, 260, 334, 38), cfg.Shape, v => cfg.Shape = v, 0, "HUD", "Kapsül", "Keskin");

            Sec(p, "EFEKTLER  (GAMING)", 0, 314, 300);
            var glow = Toggle(p, new Rectangle(0, 340, 170, 30), "Neon parlama", cfg.Glow, v => cfg.Glow = v, 0);
            var scan = Toggle(p, new Rectangle(184, 340, 190, 30), "Tarama çizgileri", cfg.Scanlines, v => cfg.Scanlines = v, 0);
            var br = Toggle(p, new Rectangle(388, 340, 200, 30), "Köşe çerçeveleri", cfg.Brackets, v => cfg.Brackets = v, 0);

            Sec(p, "ARKA PLAN OPAKLIĞI", 0, 384, 300);
            var op = Slider(p, new Rectangle(0, 410, 420, 34), 40, 100, cfg.BgOpacity, v => "%" + v, v => cfg.BgOpacity = v, 0);

            syncs.Add(() => { skin.SetSilently(cfg.Skin); tp.Invalidate(); c1.Value = cfg.CustomA; c2.Value = cfg.CustomB; shape.SetSilently(cfg.Shape);
                glow.SetSilently(cfg.Glow); scan.SetSilently(cfg.Scanlines); br.SetSilently(cfg.Brackets); op.SetSilently(cfg.BgOpacity); });
        }

        void BuildVolume(Panel p)
        {
            Sec(p, "GÖSTERGE STİLİ  (GAMING)", 0, 0, 300);
            var st = Chips(p, new Rectangle(0, 26, CW, 42), cfg.VolStyle, v => cfg.VolStyle = v, 0, "Neon Çubuk", "LED Segment", "Dairesel", "Ekolayzer");
            Sec(p, "SES ADIMI", 0, 90, 300);
            var step = Slider(p, new Rectangle(0, 116, 420, 34), 1, 10, cfg.Step, v => "%" + v, v => cfg.Step = v, 0);
            Sec(p, "SESSİZ RENGİ", 0, 172, 300);
            var mc = ColorBtn(p, new Rectangle(0, 198, 200, 38), "Sessiz rengi", cfg.MuteColor, v => cfg.MuteColor = v, 0);
            Sec(p, "WINDOWS GÖSTERGESİ", 0, 254, 300);
            Toggle(p, new Rectangle(0, 280, CW, 30), "Windows'un kendi ses göstergesini tamamen gizle (yalnızca NovaHUD görünsün)", cfg.HideWinOsd, v => cfg.HideWinOsd = v, 0);
            Toggle(p, new Rectangle(0, 314, CW, 30), "Ses başka bir yerden değişince de göster (ör. tepsideki ses kaydırıcısı)", cfg.ExtVolOsd, v => cfg.ExtVolOsd = v, 0);
            Hint(p, "Gizleme Windows'un parlaklık göstergesini de kapatır; NovaHUD kapanınca Windows göstergesi geri gelir. " +
                    "Gösterge stilleri Gaming görünümünde kullanılır.", 0, 356, CW, 44);
            syncs.Add(() => { st.SetSilently(cfg.VolStyle); step.SetSilently(cfg.Step); mc.Value = cfg.MuteColor; });
        }

        void BuildMic(Panel p)
        {
            Sec(p, "ANİMASYON STİLİ  (GAMING)", 0, 0, 300);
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

        void BuildMedia(Panel p)
        {
            Sec(p, "ŞU AN ÇALAN", 0, 0, 300);
            nowPlaying = new NowPlaying { Font = UI.F(9.5f, false), Bounds = new Rectangle(0, 26, CW, 60) };
            if (!app.Media.Supported) nowPlaying.Empty = "Bu Windows sürümünde medya bilgisi alınamıyor (Windows 10 1809 veya üstü gerekir)";
            p.Controls.Add(nowPlaying);

            Sec(p, "SES GÖSTERGESİNDE", 0, 100, 300);
            Toggle(p, new Rectangle(0, 126, CW, 30), "Çalan medyayı ses göstergesinin altında göster (şarkı / video değişince de açılır)", cfg.MediaOn, v => cfg.MediaOn = v, 2);
            Toggle(p, new Rectangle(0, 160, 420, 30), "Kapak görselini göster", cfg.MediaArt, v => cfg.MediaArt = v, 2);
            Toggle(p, new Rectangle(0, 194, CW, 30), "Medya tuşlarına basınca göster (oynat / duraklat, sonraki, önceki)", cfg.MediaKeys, v => cfg.MediaKeys = v, 2);

            Toggle(p, new Rectangle(0, 228, CW, 30), "Fare göstergenin üzerine gelince önceki / oynat-duraklat / sonraki butonlarını göster", cfg.MediaButtons, v => cfg.MediaButtons = v, 2);

            Sec(p, "SES TUŞLARINA ÇİFT BASMA", 0, 274, 400);
            Toggle(p, new Rectangle(0, 300, CW, 30), "Ses açma tuşuna çift bas: sonraki parça  •  Ses kısma tuşuna çift bas: önceki parça", cfg.DoubleTap, v => cfg.DoubleTap = v, 0);
            Hint(p, "Çift basma süresi", 0, 346, 150, 22);
            Slider(p, new Rectangle(150, 338, 400, 34), 150, 700, cfg.TapMs, v => v + " ms", v => cfg.TapMs = v, 0);
            Hint(p, "Medya için başka tuşlar da atayabilirsiniz: Ayarlar → Tuşlar. Desteklenenler: YouTube, Spotify, Twitch, Kick, Netflix, Disney+, SoundCloud, " +
                    "BluTV, Exxen, VLC ve Windows'a medya bilgisi gönderen diğer uygulamalar.", 0, 384, CW, 50);
        }
        void BuildKbd(Panel p)
        {
            bool asus = app.HasAsus, rgb = asus && AsusAcpi.RgbSupported;
            Sec(p, "DONANIM", 0, 0, 300);
            var hw = new InfoBox { Glyph = "", Font = UI.F(9.5f, true), Bounds = new Rectangle(0, 26, CW, 40),
                Text = asus ? "ASUS klavye ışığı bulundu   •   RGB renk: " + (rgb ? "destekleniyor" : "desteklenmiyor")
                            : "Desteklenen klavye ışığı bulunamadı (şu an ASUS laptoplar destekleniyor)" };
            p.Controls.Add(hw);

            Toggle(p, new Rectangle(0, 80, 380, 30), "Klavye ışığı değişince göstergeyi göster", cfg.KbdOsd, v => cfg.KbdOsd = v, 3);
            Toggle(p, new Rectangle(390, 80, 306, 30), "Caps Lock / Num Lock uyarısı", cfg.LockOsd, v => cfg.LockOsd = v, 5);

            Sec(p, "PARLAKLIK", 0, 124, 300);
            kbdChips = new GChips("Kapalı", "1", "2", "3") { Font = UI.F(9.5f, true), Bounds = new Rectangle(0, 150, 420, 36), Enabled = asus };
            kbdChips.SetSilently(asus ? AsusAcpi.KbdLevel : -1);
            kbdChips.SelectedChanged += delegate { app.SetKbdLevel(kbdChips.Selected); };
            p.Controls.Add(kbdChips);

            Sec(p, "KLAVYE RENGİ  (RGB)", 0, 204, 300);
            var sw = new SwatchRow { Bounds = new Rectangle(0, 230, 430, 38), Selected = cfg.KbdColor, Enabled = rgb };
            var custom = ColorBtn(p, new Rectangle(446, 230, 250, 38), "Özel renk", cfg.KbdColor, v => { cfg.KbdColor = v; sw.Selected = v; sw.Invalidate(); }, 3);
            custom.Enabled = rgb;
            sw.Picked += c => { cfg.KbdColor = c; custom.Value = c; cfg.Notify(); };
            p.Controls.Add(sw);
            var mode = Chips(p, new Rectangle(0, 280, 340, 36), cfg.KbdMode, v => cfg.KbdMode = v, 3, "Sabit", "Nefes", "Renk döngüsü");
            var speed = Chips(p, new Rectangle(356, 280, 340, 36), cfg.KbdSpeed, v => cfg.KbdSpeed = v, 3, "Yavaş", "Normal", "Hızlı");
            mode.Enabled = speed.Enabled = rgb;

            var apply = new GButton { Primary = true, Text = "Rengi uygula", Glyph = "", Font = UI.F(9.5f, true), Bounds = new Rectangle(0, 330, 170, 38), Enabled = rgb };
            apply.Click += delegate
            {
                bool ok = AsusAcpi.SetRgb(cfg.KbdColor, cfg.KbdMode, cfg.KbdSpeed);
                apply.Text = ok ? "Uygulandı" : "Uygulanamadı";
                var t = new Timer { Interval = 1500 };
                t.Tick += delegate { t.Stop(); t.Dispose(); if (!apply.IsDisposed) { apply.Text = "Rengi uygula"; apply.Invalidate(); } };
                t.Start(); apply.Invalidate();
            };
            p.Controls.Add(apply);
            var onStart = Toggle(p, new Rectangle(186, 334, 300, 30), "Açılışta otomatik uygula", cfg.KbdApplyOnStart, v => cfg.KbdApplyOnStart = v, 3);
            onStart.Enabled = rgb;
            Hint(p, "Armoury Crate / Aura Sync açıksa rengi kendi ayarına geri döndürebilir. Tek renkli (beyaz) aydınlatmalı klavyelerde yalnızca parlaklık değişir.", 0, 380, CW, 44);
        }

        void BuildFan(Panel p)
        {
            bool asus = app.HasAsus;
            Sec(p, "DURUM", 0, 0, 300);
            fanStatus = new InfoBox { Glyph = "", Font = UI.F(9.5f, true), Bounds = new Rectangle(0, 26, CW, 40),
                Text = asus ? "Okunuyor…" : "Fan bilgisi okunamıyor (şu an ASUS laptoplar destekleniyor)" };
            p.Controls.Add(fanStatus);
            Toggle(p, new Rectangle(0, 82, 460, 30), "Fan modu değişince göstergeyi göster (Fn + F5)", cfg.FanOsd, v => cfg.FanOsd = v, 4);
            Toggle(p, new Rectangle(0, 116, 460, 30), "Göstergede fan hızlarını (RPM) göster", cfg.FanRpm, v => cfg.FanRpm = v, 4);
            Sec(p, "FAN MODU", 0, 164, 300);
            fanChips = new GChips("Sessiz", "Dengeli", "Turbo") { Font = UI.F(10f, true), Bounds = new Rectangle(0, 190, CW, 42), Enabled = asus };
            fanChips.SelectedChanged += delegate { app.SetPerf(fanChips.Selected == 0 ? AsusAcpi.FanSilent : fanChips.Selected == 2 ? AsusAcpi.FanTurbo : AsusAcpi.FanBalanced); };
            p.Controls.Add(fanChips);
            Toggle(p, new Rectangle(0, 246, CW, 30), "Alternatif mod numaraları (Sessiz ve Turbo yer değiştiriyorsa bunu değiştirin)", cfg.FanAlt, v => cfg.FanAlt = v, 4);
            Hint(p, "Modu Fn + F5 ile ya da buradan değiştirebilirsiniz. Turbo modu daha yüksek performans ve fan sesi demektir. " +
                    "Armoury Crate açıksa Fn + F5 ile seçilen mod onun kaydından okunur.", 0, 290, CW, 60);
        }

        static readonly string[] BindNames = { "Mikrofon aç / kapat", "Oynat / duraklat", "Sonraki parça", "Önceki parça" };
        static readonly string[] BindGlyphs = { "", "", "", "" };

        void BuildKeys(Panel p)
        {
            Sec(p, "TUŞ ATAMALARI", 0, 0, 300);
            for (int i = 0; i < 4; i++)
            {
                int idx = i, y = 26 + i * 46;
                var box = new InfoBox { Glyph = BindGlyphs[i], Font = UI.F(10f, true), Bounds = new Rectangle(0, y, 456, 38) };
                keyBoxes[i] = box;
                p.Controls.Add(box);
                var learn = new GButton { Primary = true, Text = "Öğren", Font = UI.F(9.5f, true), Bounds = new Rectangle(466, y, 110, 38) };
                learn.Click += delegate
                {
                    RefreshKeys();
                    app.StartLearning(idx);
                    box.Text = BindNames[idx] + ":   şimdi tuşa basın…   (Esc = iptal)"; box.Active = true; box.Invalidate();
                };
                var clear = new GButton { Text = "Temizle", Font = UI.F(9.5f, true), Bounds = new Rectangle(586, y, 110, 38) };
                clear.Click += delegate { cfg.BindVk[idx] = 0; cfg.BindMods[idx] = 0; cfg.Notify(); RefreshKeys(); };
                p.Controls.Add(learn); p.Controls.Add(clear);
            }
            RefreshKeys();

            Toggle(p, new Rectangle(0, 214, 340, 30), "ASUS mikrofon sinyalini dinle (0x7C)", cfg.AsusWmi, v => cfg.AsusWmi = v, 1);
            Toggle(p, new Rectangle(350, 214, 346, 30), "Windows mikrofon komutunu dinle", cfg.AppCommand, v => cfg.AppCommand = v, 1);

            Sec(p, "TUŞ TESTİ — SON BASILAN TUŞLAR", 0, 256, 400);
            log.Bounds = new Rectangle(0, 282, CW, 110);
            log.BackColor = UI.Card; log.ForeColor = UI.Dim; log.BorderStyle = BorderStyle.None;
            log.Font = new Font(Gfx.Mono, 9f); log.IntegralHeight = false;
            p.Controls.Add(log);
            Hint(p, "Ctrl / Alt / Shift / Win ile kombinasyon da atanabilir. Atanan tuş başka programlara gitmez. Mikrofon tuşu kendiliğinden çalışıyorsa atama gerekmez.", 0, 398, CW, 40);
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
            Toggle(p, new Rectangle(280, 244, 416, 30), "Fare üzerindeyken gösterge kaybolmasın", cfg.HoverKeep, v => cfg.HoverKeep = v, 0);

            var reset = new GButton { Text = "Görünümü varsayılana döndür", Glyph = "", Font = UI.F(9.5f, true), Bounds = new Rectangle(0, 290, 270, 38) };
            reset.Click += delegate
            {
                cfg.ResetLook(); cfg.Notify();
                foreach (var s in syncs) s();
                pos.SetSilently(cfg.Position); size.SetSilently(cfg.Size); entry.SetSilently(cfg.Entry); dur.SetSilently(cfg.Duration);
                preview.Poke(0);
            };
            p.Controls.Add(reset);
            Hint(p, "Medya süresi: şarkı / video göstergesi, uzun başlıkların kayabilmesi için en az 4,5 saniye ekranda kalır.", 0, 344, CW, 22);
            var ver = new Label { Text = Settings.AppName + " v2.2  •  github.com/mertkulatr", ForeColor = UI.Dim, BackColor = Color.Transparent, Font = UI.F(8.5f, false), AutoSize = true, Location = new Point(420, 300) };
            p.Controls.Add(ver);
        }

        // ---------- Tuş öğrenme / test ----------
        void RefreshKeys()
        {
            for (int i = 0; i < keyBoxes.Length; i++)
            {
                if (keyBoxes[i] == null) continue;
                keyBoxes[i].Active = false;
                keyBoxes[i].Text = BindNames[i] + ":   " + Settings.KeyName(cfg.BindVk[i], cfg.BindMods[i]);
                keyBoxes[i].Invalidate();
            }
        }

        void OnLearned(int target) { RefreshKeys(); }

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

            var lr = new RectangleF(18 * s, 12 * s, 32 * s, 32 * s);
            using (var path = Gfx.Chamfer4(lr, 7 * s))
            {
                using (var pen = new Pen(Gfx.A(UI.A, 0.3f), 6 * s) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
                using (var b = new LinearGradientBrush(lr, UI.A, UI.B, 45f)) g.FillPath(b, path);
            }
            using (var f = UI.F(15f, true))
            {
                using (var b = new SolidBrush(UI.On(UI.A))) g.DrawString("N", f, b, lr, UI.Center);
                using (var b = new SolidBrush(UI.A)) g.DrawString("NOVA", f, b, 60 * s, 6 * s);
                float w = g.MeasureString("NOVA", f).Width - 6 * s;
                using (var b = new SolidBrush(UI.Text)) g.DrawString("HUD", f, b, 60 * s + w, 6 * s);
            }
            using (var f = UI.F(7.5f, true))
            using (var b = new SolidBrush(UI.Dim)) Gfx.DrawSpaced(g, "SES • MİKROFON • MEDYA • DONANIM", f, b, 63 * s, 33 * s, 1.5f * s);

            using (var f = UI.F(8f, false))
            using (var b = new SolidBrush(UI.Dim)) g.DrawString("Ayarlar anında kaydedilir", f, b, 20 * s, ClientSize.Height - 34 * s);

            using (var pen = new Pen(UI.Border)) g.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            live.Stop(); live.Dispose();
            app.Learned -= OnLearned;
            app.KeyLogged -= OnKey;
            cfg.Changed -= OnCfgChanged;
            app.CancelLearning();
            base.OnFormClosed(e);
        }
    }
}
