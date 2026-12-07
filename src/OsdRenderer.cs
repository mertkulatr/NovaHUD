using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace TufKeys
{
    /// Ekran göstergesini (OSD) bir bit eşlem üzerine çizer. Hem gerçek gösterge penceresi
    /// hem de ayarlardaki canlı önizleme aynı çiziciyi kullanır.
    class OsdRenderer : IDisposable
    {
        public const float LW = 360, LH = 104;
        static readonly RectangleF P = new RectangleF(16, 16, LW - 32, LH - 32);
        const float CY = 52, ICX = 50, X0 = 88, X1 = 328;
        static readonly Color Dim = Color.FromArgb(150, 156, 175);

        readonly Settings cfg;
        readonly Font fLabel, fLabelBig, fNum, fNumBig, fNumSmall, fStatus, fMono;
        readonly Random rnd = new Random();

        public Bitmap Bmp { get; private set; }
        public float Scale { get; private set; }
        public int Mode;                       // 0 ses, 1 mikrofon
        public float Appear;
        public bool Visible, Hiding;

        float target, shown = -1, muteA, micA, micBars, evT = 9, bump, modeFade = 1, textA = 1, sweep = 1;
        bool volMuted, micMuted;
        double time, showAt;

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
            SetScale(scale);
        }

        public void SetScale(float s)
        {
            if (Bmp != null && Math.Abs(s - Scale) < 0.001f) return;
            Scale = s;
            if (Bmp != null) Bmp.Dispose();
            Bmp = new Bitmap((int)Math.Ceiling(LW * s), (int)Math.Ceiling(LH * s), PixelFormat.Format32bppArgb);
        }

        public void Dispose()
        {
            if (Bmp != null) Bmp.Dispose();
            foreach (var f in new[] { fLabel, fLabelBig, fNum, fNumBig, fNumSmall, fStatus, fMono }) f.Dispose();
        }

        public double Time { get { return time; } }
        public float Opacity { get { return Hiding ? Gfx.EaseOut(Appear) : Gfx.Clamp01(Appear * 2.2f); } }
        /// Kayma girişinde dikey kaydırma (mantıksal birim)
        public float OffsetY { get { return cfg.Entry == 0 ? (1 - Gfx.EaseOut(Appear)) * 26 : 0; } }

        // ---------- Olaylar ----------
        public void ShowVolume(float lvl, bool muted)
        {
            if (Visible && Mode != 0) { modeFade = 0; sweep = 0; }
            Mode = 0;
            if (shown < 0) shown = lvl;
            if (!Visible) muteA = muted ? 1 : 0;
            target = lvl; volMuted = muted; bump = 1;
            Trigger();
        }

        public void ShowMic(bool muted)
        {
            bool changed = !Visible || Mode != 1 || muted != micMuted;
            if (Visible && Mode != 1) { modeFade = 0; sweep = 0; }
            if (!Visible || Mode != 1) { micA = muted ? 0 : 1; micBars = muted ? 1 : 0; }
            Mode = 1;
            if (changed) { evT = 0; textA = 0; }
            micMuted = muted; bump = 1;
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
            if (!Visible) return;
            if (!Hiding && time - showAt > cfg.Duration / 10.0) Hiding = true;
            Appear = Hiding ? Math.Max(0, Appear - dt / 0.3f) : Math.Min(1, Appear + dt / 0.38f);
            shown += (target - shown) * (1 - (float)Math.Exp(-dt * 14));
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

        // ---------- Çizim ----------
        public void Render()
        {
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
                if (Mode == 1 && micMuted && evT < 0.45f && (cfg.MicStyle == 0 || cfg.MicStyle == 1))
                    g.TranslateTransform((float)Math.Sin(evT * 70) * 5 * (1 - evT / 0.45f), 0);

                Color ca = cfg.ColorA(time), cb = cfg.ColorB(time), eA, eB;
                if (Mode == 0) { eA = Gfx.Mix(ca, cfg.MuteColor, muteA); eB = Gfx.Mix(cb, cfg.MuteColor, muteA); }
                else { eA = Gfx.Mix(cfg.MicOnColor, cfg.MicOffColor, micA); eB = Gfx.Mix(eA, ca, 0.4f); }

                DrawPanelBack(g, eA);
                if (Mode == 0) DrawVolume(g, ca, cb, cf); else DrawMic(g, cf);
                DrawPanelFront(g, eA, eB);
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
                if (Mode == 1 && evT < 0.4f)
                    using (var b = new SolidBrush(Gfx.A(micMuted ? cfg.MicOffColor : cfg.MicOnColor, 0.22f * (1 - evT / 0.4f))))
                        g.FillPath(b, path);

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

        static void Speaker(Graphics g, float cx, float cy, float lvl, float muteA, Color mute, float cf, float sc)
        {
            var st = g.Save();
            g.TranslateTransform(cx, cy); g.ScaleTransform(sc, sc); g.TranslateTransform(-1, 0);
            using (var b = new SolidBrush(Gfx.A(Color.White, cf)))
                g.FillPolygon(b, new[] {
                    new PointF(-12, -4), new PointF(-7, -4), new PointF(-1, -9.5f),
                    new PointF(-1, 9.5f), new PointF(-7, 4), new PointF(-12, 4) });
            float[] th = { 0f, 0.34f, 0.67f };
            for (int i = 0; i < 3; i++)
            {
                float vis = (lvl > 0.001f ? Gfx.Clamp01((lvl - th[i]) * 10 + (i == 0 ? 0.4f : 0)) : 0) * (1 - muteA);
                if (vis <= 0.01f) continue;
                float rr = 4.5f + i * 4.2f - (1 - vis) * 2;
                using (var pen = Gfx.RoundPen(Gfx.A(Color.White, vis * cf), 2.1f))
                    g.DrawArc(pen, -2 - rr, -rr, rr * 2, rr * 2, -48, 96);
            }
            if (muteA > 0.01f)
            {
                float mx = 7, s = 4.6f, p1 = Gfx.Clamp01(muteA * 2), p2 = Gfx.Clamp01(muteA * 2 - 1);
                using (var pen = Gfx.RoundPen(Gfx.A(mute, cf), 2.6f))
                {
                    if (p1 > 0) g.DrawLine(pen, mx - s, -s, mx - s + 2 * s * p1, -s + 2 * s * p1);
                    if (p2 > 0) g.DrawLine(pen, mx + s, -s, mx + s - 2 * s * p2, -s + 2 * s * p2);
                }
            }
            g.Restore(st);
        }

        /// Mikrofon simgesi; slash 0..1 arası çapraz çizginin ne kadarının çizileceği
        public static void MicGlyph(Graphics g, float cx, float cy, float sc, float cf, float slash, Color slashCol)
        {
            var st = g.Save();
            g.TranslateTransform(cx, cy); g.ScaleTransform(sc, sc);
            using (var p = Gfx.Round(new RectangleF(-4.5f, -11.5f, 9, 15), 4.5f))
            using (var b = new SolidBrush(Gfx.A(Color.White, cf))) g.FillPath(b, p);
            using (var pen = Gfx.RoundPen(Gfx.A(Color.White, cf), 2.1f))
            {
                g.DrawArc(pen, -8.5f, -9, 17, 16, 0, 180);
                g.DrawLine(pen, 0, 7, 0, 11);
                g.DrawLine(pen, -4.5f, 11, 4.5f, 11);
            }
            if (slash > 0.01f)
            {
                float l = 23 * Gfx.EaseOut(slash);
                using (var pen = Gfx.RoundPen(Color.FromArgb((int)(255 * cf), 18, 19, 25), 6f)) g.DrawLine(pen, -11.5f, -11.5f, -11.5f + l, -11.5f + l);
                using (var pen = Gfx.RoundPen(Gfx.A(slashCol, cf), 2.7f)) g.DrawLine(pen, -11.5f, -11.5f, -11.5f + l, -11.5f + l);
            }
            g.Restore(st);
        }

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
            Speaker(g, ICX, CY, lvl, muteA, cfg.MuteColor, cf, 1f + 0.08f * bump);
            Label(g, "SES", cf);
            ValueRight(g, lvl, c1, cf);

            if (cfg.VolStyle == 1) DrawLed(g, lvl, c1, c2, cf);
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

        void DrawLed(Graphics g, float lvl, Color c1, Color c2, float cf)
        {
            int n = 20; float gap = 3, y = 55, h = 15, w = X1 - X0;
            float sw = (w - gap * (n - 1)) / n, lit = lvl * n;
            int top = (int)Math.Ceiling(lit) - 1;
            for (int i = 0; i < n; i++)
            {
                float x = X0 + i * (sw + gap), f = Gfx.Clamp01(lit - i);
                float hi = h * (0.45f + 0.55f * i / (n - 1)), yi = y + h - hi;
                Color c = Gfx.Mix(c1, c2, i / (float)(n - 1));
                if (f <= 0)
                {
                    using (var b = new SolidBrush(Gfx.A(Color.White, 0.07f * cf))) g.FillPolygon(b, Gfx.Para(x, yi, sw, hi, 2));
                    continue;
                }
                if (cfg.Glow && f > 0.5f)
                    using (var b = new SolidBrush(Gfx.A(c, 0.22f * cf))) g.FillPolygon(b, Gfx.Para(x - 1.5f, yi - 1.5f, sw + 3, hi + 3, 2));
                using (var b = new SolidBrush(Gfx.A(c, (0.3f + 0.7f * f) * cf))) g.FillPolygon(b, Gfx.Para(x, yi, sw, hi, 2));
                if (i == top && bump > 0)
                    using (var b = new SolidBrush(Gfx.A(Color.White, 0.65f * bump * cf))) g.FillPolygon(b, Gfx.Para(x, yi, sw, hi, 2));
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
            Speaker(g, ICX + 1.5f, CY, lvl, muteA, cfg.MuteColor, cf, 0.74f);

            using (var b = new SolidBrush(Gfx.A(Dim, cf))) Gfx.DrawSpaced(g, "SES SEVİYESİ", fLabel, b, X0 + 4, 24, 2.6f);
            if (muteA > 0.5f)
            {
                using (var b = new SolidBrush(Gfx.A(cfg.MuteColor, cf * (muteA * 2 - 1))))
                    Gfx.DrawSpaced(g, "SESSİZ", fNum, b, X0 + 4, 40, 2.4f);
            }
            else
            {
                string num = ((int)Math.Round(lvl * 100)).ToString();
                float a = cf * (1 - muteA * 2), wn = Gfx.Measure(g, num, fNumBig);
                using (var b = new SolidBrush(Gfx.A(c1, a))) Gfx.Text(g, "%", fNumSmall, b, X0 + 4, 44);
                using (var b = new SolidBrush(Gfx.A(Color.White, a))) Gfx.Text(g, num, fNumBig, b, X0 + 17, 34);
            }
            // sağdaki mini gösterge blokları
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
                MicGlyph(g, ICX + jx, CY + jy, 1f + 0.08f * bump, cf, micA, cfg.MicOffColor);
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
            MicGlyph(g, ICX, CY, 0.62f, cf, micA, cfg.MicOffColor);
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
