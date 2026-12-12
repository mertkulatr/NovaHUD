using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace NovaHUD
{
    /// Ekran göstergesini (OSD) bir bit eşlem üzerine çizer. Hem gerçek gösterge penceresi
    /// hem de ayarlardaki canlı önizleme aynı çiziciyi kullanır.
    /// Bu dosya: durum, animasyon ve Gaming görünümünün ses / mikrofon çizimleri.
    /// OsdSkins.cs: medya, klavye ışığı, fan çizimleri, diğer görünümler ve simgeler.
    partial class OsdRenderer : IDisposable
    {
        public const int MVolume = 0, MMic = 1, MMedia = 2, MKbd = 3, MFan = 4, MLock = 5;
        const float CY = 52, ICX = 50, X0 = 88, X1 = 328;
        static readonly Color Dim = Color.FromArgb(150, 156, 175);

        float LW = 360, LH = 104;
        RectangleF P = new RectangleF(16, 16, 328, 72);

        readonly Settings cfg;
        readonly Font fLabel, fLabelBig, fNum, fNumBig, fNumSmall, fStatus, fMono, fMedia, fArtist, fMediaSm, fKey;
        readonly Random rnd = new Random();

        public Bitmap Bmp { get; private set; }
        public float Scale { get; private set; }
        public int Mode;
        public float Appear;
        public bool Visible, Hiding;

        float target, shown = -1, muteA, micA, micBars, evT = 9, bump, modeFade = 1, textA = 1, sweep = 1;
        bool volMuted, micMuted;
        double time, showAt;

        // medya / klavye / fan durumu
        MediaInfo media = new MediaInfo();
        MediaInfo vm;              // ses göstergesinde gösterilen medya (yoksa null)
        double mediaAt = -100;     // medya satırı son değiştiğinde (kayan yazı ve süre için)
        string vmKey;
        float kbdShown, kbdTarget, spin;
        int kbdLvl, kbdMax = 3, fanMode = -1;
        string fanSub;
        int lockKey; bool lockOn; float lockA;

        // fare: gösterge üzerindeyken açık kalır, medya satırında butonlar çıkar
        public bool Hover;
        public PointF Mouse = new PointF(-1, -1);   // mantıksal koordinat
        float hoverA, pressA; int pressIdx = -1;

        public OsdRenderer(Settings cfg, float scale)
        {
            this.cfg = cfg;
            fLabel = Gfx.Px(Gfx.HeadCond, 11);
            fLabelBig = Gfx.Px(Gfx.HeadCond, 17);
            fNum = Gfx.Px(Gfx.Head, 24);
            fNumBig = Gfx.Px(Gfx.Head, 36);
            fNumSmall = Gfx.Px(Gfx.Head, 14);
            fStatus = Gfx.Px(Gfx.Head, 24);
            fMono = Gfx.Px(Gfx.Mono, 10.5f);
            fMedia = Gfx.Px(Gfx.Head, 18);
            fArtist = Gfx.Px(Gfx.Body, 12.5f);
            fMediaSm = Gfx.Px(Gfx.Head, 15);
            fKey = Gfx.Px(Gfx.Head, 14);
            InitSkinFonts();
            SetScale(scale);
        }

        bool HasRow { get { return Mode == MVolume && vm != null; } }
        public bool MediaButtonsActive { get { return HasRow && Visible && !Hiding && hoverA > 0.3f; } }

        /// Medya satırındaki buton dikdörtgeni (0 önceki, 1 oynat/duraklat, 2 sonraki), mantıksal koordinat
        RectangleF MediaButton(int i)
        {
            bool mac = cfg.Skin == 4;
            float top = mac ? P.Y + 196 : 96, h = mac ? 38 : 34, x1 = P.Right - 16;
            float bs = mac ? 30 : 28, gap = mac ? 10 : 4, w = 3 * bs + 2 * gap;
            float x0 = mac ? P.X + 16 + h + 10 + (x1 - (P.X + 16 + h + 10) - w) / 2 : x1 - w;   // macOS: dar kart, butonlar ortada
            float x = x0 + i * (bs + gap);
            return new RectangleF(x, top + (h - bs) / 2, bs, bs);
        }

        /// Noktanın altındaki medya butonu (yoksa -1)
        public int HitButton(PointF p)
        {
            if (!HasRow) return -1;
            for (int i = 0; i < 3; i++) { var r = MediaButton(i); r.Inflate(2, 2); if (r.Contains(p)) return i; }
            return -1;
        }

        public PointF ButtonCenter(int i) { var r = MediaButton(i); return new PointF(r.X + r.Width / 2, r.Y + r.Height / 2); }

        public void Press(int i) { pressIdx = i; pressA = 1; showAt = time; }

        /// Nokta panelin üzerinde mi (mantıksal koordinat)
        public bool InPanel(PointF p) { var r = P; r.Inflate(6, 6); return r.Contains(p); }
        public float LogicalHeight { get { return LH; } }

        public void SetScale(float s)
        {
            bool mac = cfg.Skin == 4;
            float extra = HasRow ? (mac ? 56 : 48) : 0;
            float w = mac ? 220 : 360, h = (mac ? 220 : 104) + extra;
            if (Bmp != null && Math.Abs(s - Scale) < 0.001f && w == LW && h == LH) return;
            Scale = s; LW = w; LH = h;
            P = mac ? new RectangleF(14, 14, 192, 192 + extra) : new RectangleF(16, 16, 328, 72 + extra);
            if (Bmp != null) Bmp.Dispose();
            Bmp = new Bitmap((int)Math.Ceiling(LW * s), (int)Math.Ceiling(LH * s), PixelFormat.Format32bppArgb);
        }

        public void Dispose()
        {
            if (Bmp != null) Bmp.Dispose();
            foreach (var f in new[] { fLabel, fLabelBig, fNum, fNumBig, fNumSmall, fStatus, fMono, fMedia, fArtist, fMediaSm, fKey }) f.Dispose();
            DisposeSkinFonts();
        }

        public double Time { get { return time; } }
        public float Opacity { get { return Hiding ? Gfx.EaseOut(Appear) : Gfx.Clamp01(Appear * 2.2f); } }
        /// Kayma girişinde dikey kaydırma (mantıksal birim)
        public float OffsetY { get { return cfg.Entry == 0 ? (1 - Gfx.EaseOut(Appear)) * 26 : 0; } }

        // ---------- Olaylar ----------
        void SwitchMode(int m)
        {
            if (Visible && Mode != m) { modeFade = 0; sweep = 0; }
            Mode = m;
        }

        /// m: o an çalan medya (yoksa null) — ses göstergesinin altında satır olarak gösterilir
        public void ShowVolume(float lvl, bool muted, MediaInfo m)
        {
            SwitchMode(MVolume);
            string key = m == null ? null : m.Key + m.Playing;
            if (key != vmKey) { mediaAt = time; vmKey = key; }
            vm = m;
            if (shown < 0) shown = lvl;
            if (!Visible) muteA = muted ? 1 : 0;
            target = lvl; volMuted = muted; bump = 1;
            Trigger();
        }

        public void ShowMic(bool muted)
        {
            bool changed = !Visible || Mode != MMic || muted != micMuted;
            if (!Visible || Mode != MMic) { micA = muted ? 0 : 1; micBars = muted ? 1 : 0; }
            SwitchMode(MMic);
            if (changed) { evT = 0; textA = 0; }
            micMuted = muted; bump = 1;
            Trigger();
        }

        public void ShowMedia(MediaInfo m)
        {
            bool changed = !Visible || Mode != MMedia || m.Key != media.Key;
            SwitchMode(MMedia);
            media = m;
            if (changed) { evT = 0; textA = 0; }
            bump = 1;
            Trigger();
            if (changed) showAt = time;
        }

        public void ShowKbd(int lvl, int max)
        {
            if (!Visible || Mode != MKbd) kbdShown = kbdLvl / (float)Math.Max(1, kbdMax);
            SwitchMode(MKbd);
            kbdLvl = lvl; kbdMax = Math.Max(1, max); kbdTarget = lvl / (float)kbdMax; bump = 1;
            Trigger();
        }

        /// key: 0 Caps Lock, 1 Num Lock, 2 Scroll Lock
        public void ShowLock(int key, bool on)
        {
            bool changed = !Visible || Mode != MLock || key != lockKey || on != lockOn;
            if (!Visible || Mode != MLock || key != lockKey) lockA = on ? 0 : 1;
            SwitchMode(MLock);
            if (changed) { evT = 0; textA = 0; }
            lockKey = key; lockOn = on; bump = 1;
            Trigger();
        }

        public static string LockName(int k) { return k == 1 ? "Num Lock" : (k == 2 ? "Scroll Lock" : "Caps Lock"); }
        static readonly Color LockColor = Color.FromArgb(255, 196, 0);

        public void ShowFan(int mode, string sub)
        {
            bool changed = !Visible || Mode != MFan || mode != fanMode;
            SwitchMode(MFan);
            if (changed) { evT = 0; textA = 0; }
            fanMode = mode; fanSub = sub; bump = 1;
            Trigger();
        }

        /// Görünür durumdaysa süreyi yeniler ve parıltı efektini tekrar oynatır (önizleme için)
        public void Poke() { if (Visible) { showAt = time; Hiding = false; sweep = 0; bump = 1; } }

        void Trigger()
        {
            showAt = time; Hiding = false;
            if (!Visible) { Visible = true; Appear = 0; sweep = 0; }
        }

        public void Update(float dt)
        {
            time += dt;
            spin += dt * FanSpeed(fanMode);
            if (!Visible) return;
            double dur = cfg.Duration / 10.0;
            if (Mode == MVolume && vm != null && time - mediaAt < 1) dur = Math.Max(dur, 4.5);
            hoverA = Gfx.Approach(hoverA, Hover && HasRow ? 1 : 0, dt / 0.18f);
            pressA = Math.Max(0, pressA - dt / 0.35f);
            lockA = Gfx.Approach(lockA, lockOn ? 1 : 0, dt / 0.3f);
            if (Hover && Appear > 0.05f) { showAt = time; Hiding = false; }   // fare üzerindeyken kaybolmaz
            if (!Hiding && time - showAt > dur) Hiding = true;
            Appear = Hiding ? Math.Max(0, Appear - dt / 0.3f) : Math.Min(1, Appear + dt / 0.38f);
            float k = 1 - (float)Math.Exp(-dt * 14);
            shown += (target - shown) * k;
            kbdShown += (kbdTarget - kbdShown) * k;
            muteA = Gfx.Approach(muteA, volMuted ? 1 : 0, dt / 0.25f);
            micA = Gfx.Approach(micA, micMuted ? 1 : 0, dt / 0.3f);
            micBars = Gfx.Approach(micBars, micMuted ? 0 : 1, dt / 0.45f);
            evT += dt;
            bump = Math.Max(0, bump - dt / 0.35f);
            modeFade = Math.Min(1, modeFade + dt / 0.22f);
            textA = Math.Min(1, textA + dt / 0.3f);
            sweep = Math.Min(1, sweep + dt / 0.8f);
            if (Hiding && Appear <= 0) Visible = false;
        }

        static float FanSpeed(int m) { return m == AsusAcpi.FanSilent ? 200 : (m == AsusAcpi.FanTurbo ? 1300 : (m == AsusAcpi.FanBalanced ? 600 : 800)); }

        // ---------- Çizim ----------
        public void Render()
        {
            SetScale(Scale);
            using (var g = Graphics.FromImage(Bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.ScaleTransform(Scale, Scale);

                float cf = modeFade, sx, sy;
                if (cfg.Entry == 1)
                {
                    sx = sy = Hiding ? 0.8f + 0.2f * Gfx.EaseOut(Appear) : 0.55f + 0.45f * Gfx.EaseOutBack(Appear);
                }
                else if (cfg.Entry == 2)
                {
                    sx = Math.Max(0.02f, Hiding ? Gfx.EaseOut(Appear) : Gfx.EaseOut(Math.Min(1, Appear * 1.6f)));
                    sy = Hiding ? 1 : Math.Min(1, 0.12f + Appear * 4);
                    if (!Hiding) cf *= Gfx.Clamp01(Appear * 2.4f - 1.0f);
                }
                else sx = sy = 0.94f + 0.06f * Gfx.EaseOut(Appear);

                g.TranslateTransform(LW / 2, LH / 2); g.ScaleTransform(sx, sy); g.TranslateTransform(-LW / 2, -LH / 2);
                if (Mode == MMic && micMuted && evT < 0.45f && (cfg.Skin != 0 || cfg.MicStyle == 0 || cfg.MicStyle == 1))
                    g.TranslateTransform((float)Math.Sin(evT * 70) * 5 * (1 - evT / 0.45f), 0);

                if (cfg.Skin != 0) { RenderSkin(g, cf); return; }

                Color ca = cfg.ColorA(time), cb = cfg.ColorB(time), eA, eB;
                switch (Mode)
                {
                    case MVolume: eA = Gfx.Mix(ca, cfg.MuteColor, muteA); eB = Gfx.Mix(cb, cfg.MuteColor, muteA); break;
                    case MMic: eA = Gfx.Mix(cfg.MicOnColor, cfg.MicOffColor, micA); eB = Gfx.Mix(eA, ca, 0.4f); break;
                    case MMedia: eA = media.Brand; eB = Gfx.Mix(eA, ca, 0.5f); break;
                    case MFan: eA = FanColor(fanMode); eB = Gfx.Mix(eA, ca, 0.4f); break;
                    case MLock: eA = Gfx.Mix(Dim, LockColor, lockA); eB = Gfx.Mix(eA, ca, 0.4f); break;
                    default: eA = ca; eB = cb; break;
                }

                DrawPanelBack(g, eA);
                switch (Mode)
                {
                    case MVolume: DrawVolume(g, ca, cb, cf); if (HasRow) MediaRow(g, Color.White, Dim, Gfx.A(Color.White, 0.09f), fMediaSm, fArtist, cf, true); break;
                    case MMic: DrawMic(g, cf); break;
                    case MMedia: DrawMediaGaming(g, cf); break;
                    case MKbd: DrawKbdGaming(g, ca, cb, cf); break;
                    case MLock: DrawLockGaming(g, cf); break;
                    default: DrawFanGaming(g, cf); break;
                }
                DrawPanelFront(g, eA, eB);
            }
        }

        public static Color FanColor(int m)
        {
            switch (m)
            {
                case AsusAcpi.FanSilent: return Color.FromArgb(0, 190, 255);
                case AsusAcpi.FanBalanced: return Color.FromArgb(46, 229, 157);
                case AsusAcpi.FanTurbo: return Color.FromArgb(255, 59, 59);
                case AsusAcpi.FanManual: return Color.FromArgb(180, 100, 255);
                default: return Color.FromArgb(150, 160, 180);
            }
        }

        GraphicsPath PanelPath()
        {
            if (cfg.Shape == 1) return Gfx.Round(P, P.Height / 2);
            if (cfg.Shape == 2) return Gfx.Round(P, 3);
            return Gfx.Chamfer(P, 15);
        }

        void DrawPanelBack(Graphics g, Color edge)
        {
            using (var path = PanelPath())
            {
                if (cfg.Glow)
                {
                    float gi = 0.55f + 0.45f * bump;
                    float[] w = { 20, 13, 8, 4 }, a = { 0.04f, 0.07f, 0.12f, 0.22f };
                    for (int i = 0; i < w.Length; i++)
                        using (var pen = new Pen(Gfx.A(edge, a[i] * gi), w[i]) { LineJoin = LineJoin.Round })
                            g.DrawPath(pen, path);
                }
                int op = cfg.BgOpacity * 255 / 100;
                using (var b = new LinearGradientBrush(P, Color.FromArgb(op, 25, 27, 36), Color.FromArgb(op, 9, 10, 14), 90f))
                    g.FillPath(b, path);

                g.SetClip(path);
                var tint = new RectangleF(P.X - 1, P.Y, P.Width * 0.55f, P.Height);
                using (var b = new LinearGradientBrush(tint, Gfx.A(edge, 0.17f), Gfx.A(edge, 0f), 0f))
                    g.FillRectangle(b, tint);
                if (cfg.Scanlines)
                    using (var pen = new Pen(Color.FromArgb(9, 255, 255, 255), 1))
                        for (float y = P.Top + 1; y < P.Bottom; y += 3) g.DrawLine(pen, P.Left, y, P.Right, y);
                g.ResetClip();
            }
        }

        void DrawPanelFront(Graphics g, Color eA, Color eB)
        {
            using (var path = PanelPath())
            {
                if ((Mode == MMic || Mode == MFan || Mode == MLock) && evT < 0.4f)
                {
                    Color fc = Mode == MFan ? FanColor(fanMode) : Mode == MLock ? (lockOn ? LockColor : Dim) : (micMuted ? cfg.MicOffColor : cfg.MicOnColor);
                    using (var b = new SolidBrush(Gfx.A(fc, 0.22f * (1 - evT / 0.4f)))) g.FillPath(b, path);
                }

                if (sweep < 1)
                {
                    float x = Gfx.Lerp(P.Left - 90, P.Right + 90, Gfx.EaseInOut(sweep));
                    var r = new RectangleF(x - 55, P.Top, 110, P.Height);
                    using (var b = new LinearGradientBrush(r, Color.Transparent, Color.Transparent, 0f))
                    {
                        var blend = new ColorBlend(3);
                        blend.Colors = new[] { Color.FromArgb(0, 255, 255, 255), Color.FromArgb(34, 255, 255, 255), Color.FromArgb(0, 255, 255, 255) };
                        blend.Positions = new[] { 0f, 0.5f, 1f };
                        b.InterpolationColors = blend;
                        g.SetClip(path);
                        g.FillRectangle(b, r);
                        g.ResetClip();
                    }
                }

                using (var b = new LinearGradientBrush(P, Gfx.A(eA, 0.95f), Gfx.A(eB, 0.35f), 0f))
                using (var pen = new Pen(b, 1.4f))
                    g.DrawPath(pen, path);
            }

            if (cfg.Brackets && cfg.Shape != 1)
            {
                float o = 5, L = 18;
                using (var pen = new Pen(Gfx.A(eA, 0.95f), 2.2f))
                {
                    g.DrawLines(pen, new[] { new PointF(P.Right - L, P.Top - o), new PointF(P.Right + o, P.Top - o), new PointF(P.Right + o, P.Top + L * 0.7f) });
                    g.DrawLines(pen, new[] { new PointF(P.Left - o, P.Bottom - L * 0.7f), new PointF(P.Left - o, P.Bottom + o), new PointF(P.Left + L, P.Bottom + o) });
                }
                if (cfg.Shape == 0)
                    for (int i = 0; i < 3; i++)
                        using (var b = new SolidBrush(Gfx.A(eA, 0.9f - i * 0.25f)))
                            g.FillPolygon(b, Gfx.Para(P.Left + 26 + i * 10, P.Top - 1.5f, 7, 3, 2));
            }
            else if (cfg.Brackets && cfg.Shape == 1)
            {
                using (var pen = Gfx.RoundPen(Gfx.A(eA, 0.9f), 2.2f))
                {
                    var r = RectangleF.Inflate(P, 5, 5);
                    g.DrawArc(pen, r.Left, r.Top, r.Height, r.Height, 150, 60);
                    g.DrawArc(pen, r.Right - r.Height, r.Top, r.Height, r.Height, -30, 60);
                }
            }
        }

        // ---------- Ortak parçalar ----------
        void IconBox(Graphics g, Color col, float cf)
        {
            float s = 20 * (1 + 0.1f * bump);
            var r = new RectangleF(ICX - s, CY - s, s * 2, s * 2);
            using (var path = cfg.Shape == 1 ? Ellipse(r) : Gfx.Chamfer4(r, 7))
            {
                using (var b = new SolidBrush(Gfx.A(col, 0.17f * cf))) g.FillPath(b, path);
                using (var pen = new Pen(Gfx.A(col, 0.8f * cf), 1.3f)) g.DrawPath(pen, path);
            }
        }

        static GraphicsPath Ellipse(RectangleF r) { var p = new GraphicsPath(); p.AddEllipse(r); return p; }

        void Label(Graphics g, string s, float cf)
        {
            using (var b = new SolidBrush(Gfx.A(Dim, cf))) Gfx.DrawSpaced(g, s, fLabel, b, X0, 24, 2.6f);
        }

        void ValueRight(Graphics g, float lvl, Color c1, float cf)
        {
            if (muteA > 0.5f)
            {
                float w = Gfx.MeasureSpaced(g, "SESSİZ", fLabelBig, 2.4f);
                using (var b = new SolidBrush(Gfx.A(cfg.MuteColor, cf * (muteA * 2 - 1))))
                    Gfx.DrawSpaced(g, "SESSİZ", fLabelBig, b, X1 - w, 23, 2.4f);
                return;
            }
            string num = ((int)Math.Round(lvl * 100)).ToString();
            float wn = Gfx.Measure(g, num, fNum), wp = Gfx.Measure(g, "%", fNumSmall);
            float a = cf * (1 - muteA * 2);
            using (var b = new SolidBrush(Gfx.A(Color.White, a))) Gfx.Text(g, num, fNum, b, X1 - wn, 19);
            using (var b = new SolidBrush(Gfx.A(c1, a))) Gfx.Text(g, "%", fNumSmall, b, X1 - wn - wp - 2, 27);
        }

        // ---------- Ses ----------
        void DrawVolume(Graphics g, Color ca, Color cb, float cf)
        {
            float lvl = Gfx.Clamp01(shown);
            Color c1 = Gfx.Desat(ca, muteA), c2 = Gfx.Desat(cb, muteA);
            if (cfg.VolStyle == 2) { DrawRing(g, lvl, c1, c2, cf); return; }

            IconBox(g, Gfx.Mix(ca, cfg.MuteColor, muteA), cf);
            Speaker(g, ICX, CY, lvl, muteA, cfg.MuteColor, Color.White, cf, 1f + 0.08f * bump);
            Label(g, "SES", cf);
            ValueRight(g, lvl, c1, cf);

            if (cfg.VolStyle == 1) DrawLed(g, lvl, c1, c2, cf, 20, 0);
            else if (cfg.VolStyle == 3) DrawEq(g, lvl, c1, c2, cf);
            else DrawBar(g, lvl, c1, c2, cf);
        }

        void DrawBar(Graphics g, float lvl, Color c1, Color c2, float cf)
        {
            float y = 59, h = 10, skew = 5, w = X1 - X0;
            using (var pen = new Pen(Gfx.A(Color.White, 0.2f * cf), 1))
                for (int i = 1; i < 10; i++) { float x = X0 + w * i / 10; g.DrawLine(pen, x + skew, y - 6, x + skew, y - 3); }
            using (var b = new SolidBrush(Gfx.A(Color.White, 0.07f * cf))) g.FillPolygon(b, Gfx.Para(X0, y, w, h, skew));

            float fw = w * lvl;
            if (fw > 1)
            {
                float fww = Math.Max(fw, skew * 2);
                if (cfg.Glow)
                    using (var b = new SolidBrush(Gfx.A(c2, 0.22f * cf))) g.FillPolygon(b, Gfx.Para(X0 - 2, y - 3, fww + 4, h + 6, skew));
                using (var lb = new LinearGradientBrush(new RectangleF(X0 - 1, y, w + 2, h), Gfx.A(c1, cf), Gfx.A(c2, cf), 0f))
                    g.FillPolygon(lb, Gfx.Para(X0, y, fww, h, skew));
                using (var b = new SolidBrush(Gfx.A(Color.White, 0.22f * cf))) g.FillPolygon(b, Gfx.Para(X0 + 1.5f, y, fww - 3, h * 0.35f, skew * 0.35f));
            }
            float hx = X0 + fw + skew * 0.5f;
            if (cfg.Glow)
                using (var b = new SolidBrush(Gfx.A(c2, 0.35f * cf * (0.4f + bump)))) g.FillRectangle(b, hx - 5, y - 6, 10, h + 12);
            using (var b = new SolidBrush(Gfx.A(Color.White, cf))) g.FillRectangle(b, hx - 1.5f, y - 4, 3, h + 8);
        }

        /// LED segmentleri; n segment sayısı, ramp=1 ise sağa doğru yükselen boylar (0 ise eşit)
        void DrawLed(Graphics g, float lvl, Color c1, Color c2, float cf, int n, int flat)
        {
            float gap = n > 8 ? 3 : 6, y = 55, h = 15, w = X1 - X0;
            float sw = (w - gap * (n - 1)) / n, lit = lvl * n;
            int top = (int)Math.Ceiling(lit) - 1;
            for (int i = 0; i < n; i++)
            {
                float x = X0 + i * (sw + gap), f = Gfx.Clamp01(lit - i);
                float hi = flat == 1 ? h : h * (0.45f + 0.55f * i / Math.Max(1, n - 1)), yi = y + h - hi;
                float skew = n > 8 ? 2 : 5;
                Color c = Gfx.Mix(c1, c2, i / (float)Math.Max(1, n - 1));
                if (f <= 0)
                {
                    using (var b = new SolidBrush(Gfx.A(Color.White, 0.07f * cf))) g.FillPolygon(b, Gfx.Para(x, yi, sw, hi, skew));
                    continue;
                }
                if (cfg.Glow && f > 0.5f)
                    using (var b = new SolidBrush(Gfx.A(c, 0.22f * cf))) g.FillPolygon(b, Gfx.Para(x - 1.5f, yi - 1.5f, sw + 3, hi + 3, skew));
                using (var b = new SolidBrush(Gfx.A(c, (0.3f + 0.7f * f) * cf))) g.FillPolygon(b, Gfx.Para(x, yi, sw, hi, skew));
                if (i == top && bump > 0)
                    using (var b = new SolidBrush(Gfx.A(Color.White, 0.65f * bump * cf))) g.FillPolygon(b, Gfx.Para(x, yi, sw, hi, skew));
            }
        }

        void DrawEq(Graphics g, float lvl, Color c1, Color c2, float cf)
        {
            int n = 26; float gap = 3, bottom = 81, maxH = 27, w = X1 - X0;
            float bw = (w - gap * (n - 1)) / n, t = (float)time;
            for (int i = 0; i < n; i++)
            {
                float pos = (i + 0.5f) / n;
                bool on = lvl > 0.005f && pos <= lvl + 0.02f;
                float wave = 0.3f + 0.7f * Math.Abs((float)Math.Sin(t * 5.3f + i * 0.57f)) * (0.55f + 0.45f * (float)Math.Sin(t * 1.9f + i * 1.31f));
                float hOn = 6 + (maxH - 6) * wave * (0.45f + 0.55f * lvl);
                float hh = on ? Gfx.Lerp(hOn, 3, muteA) : 3;
                float x = X0 + i * (bw + gap);
                var r = new RectangleF(x, bottom - hh, bw, hh);
                if (!on)
                {
                    using (var b = new SolidBrush(Gfx.A(Color.White, 0.1f * cf))) g.FillRectangle(b, r);
                    continue;
                }
                if (cfg.Glow)
                    using (var b = new SolidBrush(Gfx.A(c1, 0.16f * cf))) g.FillRectangle(b, x - 1.5f, bottom - hh - 1.5f, bw + 3, hh + 3);
                using (var b = new LinearGradientBrush(new RectangleF(x, bottom - maxH - 1, bw, maxH + 2), Gfx.A(c1, cf), Gfx.A(c2, cf), 90f))
                    g.FillRectangle(b, r);
                using (var b = new SolidBrush(Gfx.A(Color.White, 0.75f * cf * (1 - muteA)))) g.FillRectangle(b, x, bottom - hh - 3.5f, bw, 1.6f);
            }
        }

        void DrawRing(Graphics g, float lvl, Color c1, Color c2, float cf)
        {
            float r = 25, th = 5;
            var rr = new RectangleF(ICX - r, CY - r, r * 2, r * 2);
            using (var pen = new Pen(Gfx.A(Color.White, 0.08f * cf), th)) g.DrawArc(pen, rr, 135, 270);
            for (int i = 0; i <= 10; i++)
            {
                double ang = (135 + 270 * i / 10.0) * Math.PI / 180;
                float px = ICX + (float)Math.Cos(ang) * (r + 7), py = CY + (float)Math.Sin(ang) * (r + 7);
                using (var b = new SolidBrush(Gfx.A(i / 10f <= lvl + 0.001f && lvl > 0 ? c1 : Color.White, (i / 10f <= lvl ? 0.9f : 0.2f) * cf)))
                    g.FillEllipse(b, px - 1.2f, py - 1.2f, 2.4f, 2.4f);
            }
            if (lvl > 0.003f)
            {
                var gr = RectangleF.Inflate(rr, 4, 4);
                if (cfg.Glow)
                    using (var pen = new Pen(Gfx.A(c2, 0.22f * cf), th + 7)) g.DrawArc(pen, rr, 135, 270 * lvl);
                using (var lb = new LinearGradientBrush(gr, Gfx.A(c2, cf), Gfx.A(c1, cf), 45f))
                using (var pen = new Pen(lb, th)) g.DrawArc(pen, rr, 135, 270 * lvl);
                double a = (135 + 270 * lvl) * Math.PI / 180;
                float kx = ICX + (float)Math.Cos(a) * r, ky = CY + (float)Math.Sin(a) * r, kr = 3.6f * (1 + 0.35f * bump);
                using (var b = new SolidBrush(Gfx.A(Color.White, cf))) g.FillEllipse(b, kx - kr, ky - kr, kr * 2, kr * 2);
            }
            Speaker(g, ICX + 1.5f, CY, lvl, muteA, cfg.MuteColor, Color.White, cf, 0.74f);

            using (var b = new SolidBrush(Gfx.A(Dim, cf))) Gfx.DrawSpaced(g, "SES SEVİYESİ", fLabel, b, X0 + 4, 24, 2.6f);
            if (muteA > 0.5f)
            {
                using (var b = new SolidBrush(Gfx.A(cfg.MuteColor, cf * (muteA * 2 - 1))))
                    Gfx.DrawSpaced(g, "SESSİZ", fNum, b, X0 + 4, 40, 2.4f);
            }
            else
            {
                string num = ((int)Math.Round(lvl * 100)).ToString();
                float a = cf * (1 - muteA * 2);
                using (var b = new SolidBrush(Gfx.A(c1, a))) Gfx.Text(g, "%", fNumSmall, b, X0 + 4, 44);
                using (var b = new SolidBrush(Gfx.A(Color.White, a))) Gfx.Text(g, num, fNumBig, b, X0 + 17, 34);
            }
            int n = 10; float bx0 = 232, bw = (X1 - bx0 - 3 * (n - 1)) / n;
            for (int i = 0; i < n; i++)
            {
                bool on = (i + 0.5f) / n <= lvl;
                Color c = on ? Gfx.Mix(c1, c2, i / (float)(n - 1)) : Color.White;
                using (var b = new SolidBrush(Gfx.A(c, (on ? 0.95f : 0.08f) * cf)))
                    g.FillPolygon(b, Gfx.Para(bx0 + i * (bw + 3), 62, bw, 8, 2));
            }
        }

        // ---------- Mikrofon ----------
        void DrawMic(Graphics g, float cf)
        {
            Color col = Gfx.Mix(cfg.MicOnColor, cfg.MicOffColor, micA);
            int st = cfg.MicStyle;
            bool glitch = st == 1 && evT < 0.5f;
            float jx = glitch ? (float)(rnd.NextDouble() * 6 - 3) : 0, jy = glitch ? (float)(rnd.NextDouble() * 2 - 1) : 0;

            if (st == 0 && !micMuted && evT < 1f)
                for (int k = 0; k < 2; k++)
                {
                    float p = Gfx.Clamp01((evT - k * 0.2f) / 0.75f);
                    if (p <= 0 || p >= 1) continue;
                    float pr = 21 + 24 * Gfx.EaseOut(p);
                    using (var pen = new Pen(Gfx.A(col, (1 - p) * 0.85f * cf), 2.2f)) g.DrawEllipse(pen, ICX - pr, CY - pr, pr * 2, pr * 2);
                }

            if (st == 2) DrawRadar(g, col, cf);
            else
            {
                IconBox(g, col, cf);
                MicGlyph(g, ICX + jx, CY + jy, 1f + 0.08f * bump, cf, micA, cfg.MicOffColor, Color.White, Color.FromArgb(18, 19, 25));
            }

            Label(g, "MİKROFON", cf);
            string status = micMuted ? "KAPALI" : "AÇIK";
            float ta = Gfx.EaseOut(textA), tx = X0 - (1 - ta) * 14;
            if (glitch)
            {
                using (var b = new SolidBrush(Color.FromArgb((int)(200 * cf), 255, 0, 90))) Gfx.Text(g, status, fStatus, b, tx + jx + 2.5f, 39 + jy);
                using (var b = new SolidBrush(Color.FromArgb((int)(200 * cf), 0, 230, 255))) Gfx.Text(g, status, fStatus, b, tx - jx - 2.5f, 39 - jy);
            }
            using (var b = new SolidBrush(Gfx.A(Gfx.Mix(Color.White, col, 0.75f), cf * ta))) Gfx.Text(g, status, fStatus, b, tx + jx * 0.3f, 39);

            if (st == 0) DrawLive(g, col, cf);
            else if (st == 1) DrawSignalText(g, col, cf, glitch);
            else if (st == 2) DrawBars(g, col, cf);
            else DrawWave(g, col, cf);
        }

        void DrawLive(Graphics g, Color col, float cf)
        {
            string s = micMuted ? "SESSİZ" : "CANLI";
            float w = Gfx.MeasureSpaced(g, s, fLabel, 2.6f);
            float blink = micMuted ? 1 : 0.35f + 0.65f * (float)(0.5 + 0.5 * Math.Sin(time * 6));
            float x = X1 - w;
            using (var b = new SolidBrush(Gfx.A(col, blink * cf))) g.FillEllipse(b, x - 13, 46.5f, 7, 7);
            if (!micMuted)
                using (var b = new SolidBrush(Gfx.A(col, 0.25f * blink * cf))) g.FillEllipse(b, x - 16, 43.5f, 13, 13);
            using (var b = new SolidBrush(Gfx.A(col, cf))) Gfx.DrawSpaced(g, s, fLabel, b, x, 44, 2.6f);
        }

        void DrawSignalText(Graphics g, Color col, float cf, bool glitch)
        {
            string s = micMuted ? "[ SİNYAL: YOK ]" : "[ SİNYAL: VAR ]";
            float w = Gfx.Measure(g, s, fMono);
            using (var b = new SolidBrush(Gfx.A(col, 0.9f * cf))) Gfx.Text(g, s, fMono, b, X1 - w, 45);
            string s2 = "MIC // " + (micMuted ? "MUTE" : "LIVE");
            using (var b = new SolidBrush(Gfx.A(Dim, 0.6f * cf))) Gfx.Text(g, s2, fMono, b, X1 - Gfx.Measure(g, s2, fMono), 60);
            if (!glitch) return;
            g.SetClip(new RectangleF(P.Left + 2, P.Top + 2, P.Width - 4, P.Height - 4));
            for (int k = 0; k < 5; k++)
            {
                float y = P.Top + (float)rnd.NextDouble() * P.Height, h = 1.5f + (float)rnd.NextDouble() * 4;
                float x = P.Left + (float)rnd.NextDouble() * P.Width * 0.7f, ww = 20 + (float)rnd.NextDouble() * 120;
                Color c = k % 2 == 0 ? col : Color.FromArgb(0, 230, 255);
                using (var b = new SolidBrush(Gfx.A(c, 0.45f * cf * (1 - evT / 0.5f)))) g.FillRectangle(b, x, y, ww, h);
            }
            g.ResetClip();
        }

        void DrawRadar(Graphics g, Color col, float cf)
        {
            float r = 22 * (1 + 0.06f * bump);
            var rr = new RectangleF(ICX - r, CY - r, r * 2, r * 2);
            using (var b = new SolidBrush(Gfx.A(col, 0.12f * cf))) g.FillEllipse(b, rr);
            using (var pen = new Pen(Gfx.A(col, 0.3f * cf), 1))
            {
                float r2 = r * 0.55f;
                g.DrawEllipse(pen, ICX - r2, CY - r2, r2 * 2, r2 * 2);
                g.DrawLine(pen, ICX - r, CY, ICX + r, CY);
                g.DrawLine(pen, ICX, CY - r, ICX, CY + r);
            }
            float on = 1 - micA;
            if (on > 0.01f)
            {
                float ang = (float)(time * 240 % 360);
                for (int k = 0; k < 7; k++)
                    using (var b = new SolidBrush(Gfx.A(col, 0.32f * (1 - k / 7f) * on * cf)))
                        g.FillPie(b, rr.X, rr.Y, rr.Width, rr.Height, ang - (k + 1) * 9, 9);
                double a = ang * Math.PI / 180;
                using (var pen = new Pen(Gfx.A(col, on * cf), 1.6f))
                    g.DrawLine(pen, ICX, CY, ICX + (float)Math.Cos(a) * r, CY + (float)Math.Sin(a) * r);
                float[] blipA = { 40, 200 }, blipR = { 0.7f, 0.45f };
                for (int k = 0; k < 2; k++)
                {
                    float d = ((ang - blipA[k]) % 360 + 360) % 360;
                    float al = Gfx.Clamp01(1 - d / 220f) * on;
                    double ba = blipA[k] * Math.PI / 180;
                    float bx = ICX + (float)Math.Cos(ba) * r * blipR[k], by = CY + (float)Math.Sin(ba) * r * blipR[k];
                    using (var b = new SolidBrush(Gfx.A(col, al * cf))) g.FillEllipse(b, bx - 2, by - 2, 4, 4);
                }
            }
            using (var pen = new Pen(Gfx.A(col, 0.85f * cf), 1.6f)) g.DrawEllipse(pen, rr);
            MicGlyph(g, ICX, CY, 0.62f, cf, micA, cfg.MicOffColor, Color.White, Color.FromArgb(18, 19, 25));
        }

        void DrawBars(Graphics g, Color col, float cf)
        {
            int n = 5; float bw = 7, gap = 4, bottom = 70;
            float x0 = X1 - n * bw - (n - 1) * gap;
            for (int i = 0; i < n; i++)
            {
                float h = 7 + i * 5, f = Gfx.Clamp01(micBars * n - i);
                float x = x0 + i * (bw + gap);
                using (var b = new SolidBrush(Gfx.A(Color.White, 0.1f * cf))) g.FillRectangle(b, x, bottom - h, bw, h);
                if (f > 0)
                {
                    if (cfg.Glow) using (var b = new SolidBrush(Gfx.A(col, 0.2f * f * cf))) g.FillRectangle(b, x - 2, bottom - h - 2, bw + 4, h + 4);
                    using (var b = new SolidBrush(Gfx.A(col, f * cf))) g.FillRectangle(b, x, bottom - h, bw, h);
                }
            }
            if (micMuted)
                using (var pen = Gfx.RoundPen(Gfx.A(cfg.MicOffColor, cf * micA), 2.4f))
                    g.DrawLine(pen, x0 - 3, bottom - 28, X1 + 2, bottom + 2);
        }

        void DrawWave(Graphics g, Color col, float cf)
        {
            float x0 = 196, x1 = X1, cy = 55, amp = 12 * (1 - micA);
            var pts = new PointF[(int)((x1 - x0) / 2) + 1];
            for (int i = 0; i < pts.Length; i++)
            {
                float x = x0 + i * 2, u = (x - x0) / (x1 - x0);
                float env = (float)Math.Sin(Math.PI * u);
                float y = cy + amp * env * (float)(Math.Sin(x * 0.17 + time * 9) * (0.55 + 0.45 * Math.Sin(x * 0.047 - time * 3.1)));
                pts[i] = new PointF(x, y);
            }
            if (cfg.Glow) using (var pen = Gfx.RoundPen(Gfx.A(col, 0.2f * cf), 6)) g.DrawLines(pen, pts);
            using (var pen = Gfx.RoundPen(Gfx.A(col, cf), 2)) g.DrawLines(pen, pts);
        }
    }
}
