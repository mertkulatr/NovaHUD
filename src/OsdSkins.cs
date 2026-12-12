using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace NovaHUD
{
    /// Medya / klavye ışığı / fan çizimleri, Ofis - XP - Windows 7 - macOS görünümleri ve simgeler.
    partial class OsdRenderer
    {
        static readonly CultureInfo Tr = new CultureInfo("tr-TR");
        Font fOfT, fOfV, fOfS, fXpH, fXpM, fXpB, fXpS, fW7T, fW7S, fMacT, fMacS;

        void InitSkinFonts()
        {
            string seg = Gfx.Family("Segoe UI"), segSb = Gfx.Family("Segoe UI Semibold", "Segoe UI");
            string tah = Gfx.Family("Tahoma", "Segoe UI"), treb = Gfx.Family("Trebuchet MS", "Tahoma", "Segoe UI");
            fOfT = Gfx.Px(segSb, 14); fOfV = Gfx.Px(seg, 13); fOfS = Gfx.Px(seg, 12);
            fXpH = new Font(treb, 13, FontStyle.Bold, GraphicsUnit.Pixel); fXpM = Gfx.Px(tah, 12);
            fXpB = new Font(tah, 12, FontStyle.Bold, GraphicsUnit.Pixel); fXpS = Gfx.Px(tah, 11);
            fW7T = Gfx.Px(seg, 13.5f); fW7S = Gfx.Px(seg, 12);
            fMacT = Gfx.Px(segSb, 14); fMacS = Gfx.Px(seg, 11.5f);
        }

        void DisposeSkinFonts()
        {
            foreach (var f in new[] { fOfT, fOfV, fOfS, fXpH, fXpM, fXpB, fXpS, fW7T, fW7S, fMacT, fMacS }) f.Dispose();
        }

        static readonly StringFormat Ell = MakeFormat(StringAlignment.Near);
        static readonly StringFormat EllC = MakeFormat(StringAlignment.Center);
        static readonly StringFormat EllR = MakeFormat(StringAlignment.Far);
        static StringFormat MakeFormat(StringAlignment a)
        {
            var f = (StringFormat)StringFormat.GenericTypographic.Clone();
            f.Trimming = StringTrimming.EllipsisCharacter;
            f.FormatFlags |= StringFormatFlags.NoWrap;
            f.Alignment = a;
            return f;
        }

        static void TextIn(Graphics g, string s, Font f, Color c, RectangleF r, StringFormat sf)
        {
            if (string.IsNullOrEmpty(s)) return;
            using (var b = new SolidBrush(c)) g.DrawString(s, f, b, r, sf);
        }

        static int Intensity(int fan) { return fan == AsusAcpi.FanSilent ? 1 : (fan == AsusAcpi.FanTurbo ? 3 : 2); }

        // =====================================================================
        //  Simgeler (renk parametreli)
        // =====================================================================
        static void Speaker(Graphics g, float cx, float cy, float lvl, float muteA, Color mute, Color col, float cf, float sc)
        {
            var st = g.Save();
            g.TranslateTransform(cx, cy); g.ScaleTransform(sc, sc); g.TranslateTransform(-1, 0);
            using (var b = new SolidBrush(Gfx.A(col, cf)))
                g.FillPolygon(b, new[] {
                    new PointF(-12, -4), new PointF(-7, -4), new PointF(-1, -9.5f),
                    new PointF(-1, 9.5f), new PointF(-7, 4), new PointF(-12, 4) });
            float[] th = { 0f, 0.34f, 0.67f };
            for (int i = 0; i < 3; i++)
            {
                float vis = (lvl > 0.001f ? Gfx.Clamp01((lvl - th[i]) * 10 + (i == 0 ? 0.4f : 0)) : 0) * (1 - muteA);
                if (vis <= 0.01f) continue;
                float rr = 4.5f + i * 4.2f - (1 - vis) * 2;
                using (var pen = Gfx.RoundPen(Gfx.A(col, vis * cf), 2.1f))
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

        /// Mikrofon simgesi; slash 0..1 arası çapraz çizginin ne kadarının çizileceği, gap çizginin arkasındaki boşluk rengi
        public static void MicGlyph(Graphics g, float cx, float cy, float sc, float cf, float slash, Color slashCol, Color col, Color gap)
        {
            var st = g.Save();
            g.TranslateTransform(cx, cy); g.ScaleTransform(sc, sc);
            using (var p = Gfx.Round(new RectangleF(-4.5f, -11.5f, 9, 15), 4.5f))
            using (var b = new SolidBrush(Gfx.A(col, cf))) g.FillPath(b, p);
            using (var pen = Gfx.RoundPen(Gfx.A(col, cf), 2.1f))
            {
                g.DrawArc(pen, -8.5f, -9, 17, 16, 0, 180);
                g.DrawLine(pen, 0, 7, 0, 11);
                g.DrawLine(pen, -4.5f, 11, 4.5f, 11);
            }
            if (slash > 0.01f)
            {
                float l = 23 * Gfx.EaseOut(slash);
                using (var pen = Gfx.RoundPen(Color.FromArgb((int)(gap.A * cf), gap.R, gap.G, gap.B), 6f)) g.DrawLine(pen, -11.5f, -11.5f, -11.5f + l, -11.5f + l);
                using (var pen = Gfx.RoundPen(Gfx.A(slashCol, cf), 2.7f)) g.DrawLine(pen, -11.5f, -11.5f, -11.5f + l, -11.5f + l);
            }
            g.Restore(st);
        }

        static void NoteGlyph(Graphics g, float cx, float cy, Color col, float cf, float sc)
        {
            var st = g.Save();
            g.TranslateTransform(cx, cy); g.ScaleTransform(sc, sc);
            using (var b = new SolidBrush(Gfx.A(col, cf)))
            {
                g.FillEllipse(b, -10, 4, 8.5f, 6.5f);
                g.FillEllipse(b, 2, 1.5f, 8.5f, 6.5f);
                g.FillPolygon(b, new[] { new PointF(-3.2f, -8.5f), new PointF(9.8f, -11.5f), new PointF(9.8f, -7), new PointF(-3.2f, -4) });
            }
            using (var pen = new Pen(Gfx.A(col, cf), 2.2f))
            {
                g.DrawLine(pen, -2.4f, 7, -2.4f, -8.5f);
                g.DrawLine(pen, 9.6f, 4.5f, 9.6f, -11);
            }
            g.Restore(st);
        }

        static void KeyboardGlyph(Graphics g, float cx, float cy, Color col, float cf, float sc, float rays)
        {
            var st = g.Save();
            g.TranslateTransform(cx, cy); g.ScaleTransform(sc, sc);
            using (var p = Gfx.Round(new RectangleF(-13, -6, 26, 16), 3))
            using (var pen = new Pen(Gfx.A(col, cf), 2)) g.DrawPath(pen, p);
            using (var b = new SolidBrush(Gfx.A(col, cf)))
            {
                for (int i = 0; i < 5; i++) g.FillRectangle(b, -9.5f + i * 4.2f, -2.5f, 2.4f, 2.2f);
                for (int i = 0; i < 4; i++) g.FillRectangle(b, -7.5f + i * 4.2f, 1.3f, 2.4f, 2.2f);
                g.FillRectangle(b, -6, 5, 12, 2);
            }
            if (rays > 0.01f)
                using (var pen = Gfx.RoundPen(Gfx.A(col, cf * Gfx.Clamp01(rays * 1.5f)), 1.8f))
                {
                    float l = 2 + 3 * rays;
                    g.DrawLine(pen, -8, -9, -9.5f, -9 - l);
                    g.DrawLine(pen, 0, -9.5f, 0, -9.5f - l);
                    g.DrawLine(pen, 8, -9, 9.5f, -9 - l);
                }
            g.Restore(st);
        }

        static void FanGlyph(Graphics g, float cx, float cy, Color col, float cf, float sc, float angle)
        {
            var st = g.Save();
            g.TranslateTransform(cx, cy); g.ScaleTransform(sc, sc);
            using (var pen = new Pen(Gfx.A(col, cf * 0.9f), 1.6f)) g.DrawEllipse(pen, -13, -13, 26, 26);
            g.RotateTransform(angle);
            using (var b = new SolidBrush(Gfx.A(col, cf)))
            {
                for (int k = 0; k < 4; k++)
                {
                    using (var p = new GraphicsPath())
                    {
                        p.AddBezier(1.5f, -1.5f, 4, -11, 10, -9, 9.5f, -4);
                        p.AddBezier(9.5f, -4, 8, -1, 4, 0, 1.5f, -1.5f);
                        g.FillPath(b, p);
                    }
                    g.RotateTransform(90);
                }
                g.FillEllipse(b, -3, -3, 6, 6);
            }
            g.Restore(st);
        }

        /// Tuş başlığı simgesi: Caps (⇪ ok), Num (1), Scroll (S); sağ üstteki ışık onA ile yanar
        void LockGlyph(Graphics g, float cx, float cy, Color col, float cf, float sc, int key, float onA)
        {
            var st = g.Save();
            g.TranslateTransform(cx, cy); g.ScaleTransform(sc, sc);
            using (var p = Gfx.Round(new RectangleF(-12, -11, 24, 22), 4))
            using (var pen = new Pen(Gfx.A(col, cf), 2)) g.DrawPath(pen, p);
            if (key == 0)
            {
                var arrow = new[] { new PointF(0, -6.5f), new PointF(6, 0), new PointF(2.6f, 0), new PointF(2.6f, 3.5f),
                                    new PointF(-2.6f, 3.5f), new PointF(-2.6f, 0), new PointF(-6, 0) };
                using (var b = new SolidBrush(Gfx.A(col, cf * (0.35f + 0.65f * onA)))) g.FillPolygon(b, arrow);
                using (var pen = new Pen(Gfx.A(col, cf), 1.5f) { LineJoin = LineJoin.Round }) g.DrawPolygon(pen, arrow);
                using (var b = new SolidBrush(Gfx.A(col, cf))) g.FillRectangle(b, -2.6f, 5.2f, 5.2f, 1.8f);
            }
            else
            {
                string s = key == 1 ? "1" : "S";
                float w = Gfx.Measure(g, s, fKey);
                using (var b = new SolidBrush(Gfx.A(col, cf))) Gfx.Text(g, s, fKey, b, -w / 2 - 0.5f, -9.5f);
            }
            float lr = 2.4f;
            if (onA > 0.01f)
                using (var b = new SolidBrush(Gfx.A(LockColor, 0.3f * onA * cf))) g.FillEllipse(b, 6.5f - lr * 2, -7.5f - lr * 2, lr * 4, lr * 4);
            using (var b = new SolidBrush(Gfx.A(Gfx.Mix(Color.FromArgb(90, 90, 100), LockColor, onA), cf))) g.FillEllipse(b, 6.5f - lr, -7.5f - lr, lr * 2, lr * 2);
            g.Restore(st);
        }

        /// Medya kontrol simgesi: 0 önceki, 1 oynat/duraklat, 2 sonraki
        static void TransportGlyph(Graphics g, int kind, float cx, float cy, float s, Color col, bool playing)
        {
            using (var b = new SolidBrush(col))
            {
                if (kind == 1)
                {
                    if (playing) { g.FillRectangle(b, cx - s * 0.75f, cy - s, s * 0.55f, s * 2); g.FillRectangle(b, cx + s * 0.2f, cy - s, s * 0.55f, s * 2); }
                    else g.FillPolygon(b, new[] { new PointF(cx - s * 0.6f, cy - s), new PointF(cx + s, cy), new PointF(cx - s * 0.6f, cy + s) });
                    return;
                }
                float d = kind == 0 ? -1 : 1, bx = cx + d * s * 0.85f;
                g.FillPolygon(b, new[] { new PointF(cx - d * s * 0.85f, cy - s * 0.9f), new PointF(bx, cy), new PointF(cx - d * s * 0.85f, cy + s * 0.9f) });
                g.FillRectangle(b, d < 0 ? bx - s * 0.4f : bx, cy - s * 0.9f, s * 0.4f, s * 1.8f);
            }
        }

        bool DrawArt(Graphics g, RectangleF r, float radius, Color border, float cf)
        {
            if (Mode != MMedia || !cfg.MediaArt || media.Art == null) return false;
            using (var path = radius < 0 ? Gfx.Chamfer4(r, 7) : Gfx.Round(r, radius))
            {
                g.SetClip(path, CombineMode.Intersect);
                using (var ia = new System.Drawing.Imaging.ImageAttributes())
                {
                    ia.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = cf });
                    g.DrawImage(media.Art, new[] { r.Location, new PointF(r.Right, r.Top), new PointF(r.Left, r.Bottom) },
                                new RectangleF(0, 0, media.Art.Width, media.Art.Height), GraphicsUnit.Pixel, ia);
                }
                g.ResetClip();
                if (border.A > 0) using (var pen = new Pen(Gfx.A(border, cf * border.A / 255f), 1.3f)) g.DrawPath(pen, path);
            }
            return true;
        }

        // =====================================================================
        //  Gaming: medya, klavye ışığı, fan
        // =====================================================================
        void DrawMediaGaming(Graphics g, float cf)
        {
            Color br = media.Brand;
            float s = 20 * (1 + 0.1f * bump);
            var ar = new RectangleF(ICX - s, CY - s, s * 2, s * 2);
            if (!DrawArt(g, ar, cfg.Shape == 1 ? s : -1, br, cf))
            {
                IconBox(g, br, cf);
                NoteGlyph(g, ICX, CY, Color.White, cf, 1f + 0.08f * bump);
            }

            string src = media.Source.ToUpper(Tr);
            using (var b = new SolidBrush(Gfx.A(Gfx.Mix(br, Color.White, 0.15f), cf))) Gfx.DrawSpaced(g, src, fLabel, b, X0, 24, 2.6f);
            if (!media.Playing)
            {
                float w = Gfx.MeasureSpaced(g, src, fLabel, 2.6f);
                using (var b = new SolidBrush(Gfx.A(Dim, cf))) Gfx.DrawSpaced(g, "  •  DURAKLATILDI", fLabel, b, X0 + w, 24, 2.6f);
            }

            // sağ üst: canlı mini ekolayzer ya da duraklat simgesi
            using (var b = new SolidBrush(Gfx.A(br, cf)))
            {
                if (media.Playing)
                    for (int i = 0; i < 4; i++)
                    {
                        float h = 3 + 9 * Math.Abs((float)Math.Sin(time * (6 + i * 1.7) + i));
                        g.FillRectangle(b, X1 - 18 + i * 5, 35 - h, 3, h);
                    }
                else { g.FillRectangle(b, X1 - 13, 24, 3.5f, 11); g.FillRectangle(b, X1 - 6, 24, 3.5f, 11); }
            }

            // başlık (uzunsa kayan yazı)
            float ta = Gfx.EaseOut(textA), aw = X1 - X0, tw = Gfx.Measure(g, media.Title, fMedia);
            g.SetClip(new RectangleF(X0, 33, aw, 26), CombineMode.Intersect);
            using (var b = new SolidBrush(Gfx.A(Color.White, cf * ta)))
            {
                float y = 37 + (1 - ta) * 6;
                if (tw <= aw) Gfx.Text(g, media.Title, fMedia, b, X0, y);
                else
                {
                    float loop = tw + 50, off = (Math.Max(0, (float)(time - showAt) - 1.2f) * 36) % loop;
                    Gfx.Text(g, media.Title, fMedia, b, X0 - off, y);
                    Gfx.Text(g, media.Title, fMedia, b, X0 - off + loop, y);
                }
            }
            g.ResetClip();
            TextIn(g, media.Artist, fArtist, Gfx.A(Dim, cf * ta), new RectangleF(X0, 61, aw, 18), Ell);
        }

        void DrawKbdGaming(Graphics g, Color ca, Color cb, float cf)
        {
            IconBox(g, ca, cf);
            KeyboardGlyph(g, ICX, CY + 2, Color.White, cf, 1f + 0.08f * bump, kbdShown);
            Label(g, "KLAVYE IŞIĞI", cf);
            string v = kbdLvl == 0 ? "KAPALI" : "SEVİYE " + kbdLvl + "/" + kbdMax;
            float w = Gfx.MeasureSpaced(g, v, fLabelBig, 2.4f);
            using (var b = new SolidBrush(Gfx.A(kbdLvl == 0 ? Dim : ca, cf))) Gfx.DrawSpaced(g, v, fLabelBig, b, X1 - w, 23, 2.4f);
            DrawLed(g, Gfx.Clamp01(kbdShown), ca, cb, cf, kbdMax, 1);
        }

        void DrawLockGaming(Graphics g, float cf)
        {
            Color col = Gfx.Mix(Dim, LockColor, lockA);
            IconBox(g, col, cf);
            LockGlyph(g, ICX, CY, Color.White, cf, 1f + 0.08f * bump, lockKey, lockA);
            Label(g, LockName(lockKey).ToUpper(Tr), cf);
            float ta = Gfx.EaseOut(textA);
            using (var b = new SolidBrush(Gfx.A(Gfx.Mix(Color.White, col, 0.75f), cf * ta)))
                Gfx.Text(g, lockOn ? "AÇIK" : "KAPALI", fStatus, b, X0 - (1 - ta) * 14, 39);

            // sağda kayan anahtar
            var sr = new RectangleF(X1 - 44, 22, 44, 20);
            using (var p = Gfx.Round(sr, 10))
            {
                using (var b = new SolidBrush(Gfx.A(col, (0.12f + 0.3f * lockA) * cf))) g.FillPath(b, p);
                using (var pen = new Pen(Gfx.A(col, 0.85f * cf), 1.4f)) g.DrawPath(pen, p);
            }
            float kx = sr.X + 10 + 24 * Gfx.EaseInOut(lockA), kr = 7 * (1 + 0.12f * bump);
            if (cfg.Glow && lockA > 0.01f)
                using (var b = new SolidBrush(Gfx.A(LockColor, 0.3f * lockA * cf))) g.FillEllipse(b, kx - kr - 3, sr.Y + 10 - kr - 3, kr * 2 + 6, kr * 2 + 6);
            using (var b = new SolidBrush(Gfx.A(Gfx.Mix(Color.FromArgb(200, 205, 215), Color.White, lockA), cf))) g.FillEllipse(b, kx - kr, sr.Y + 10 - kr, kr * 2, kr * 2);

            string sample = lockKey == 0 ? (lockOn ? "ABC" : "abc") : lockKey == 1 ? (lockOn ? "123" : "← ↑ →") : (lockOn ? "KAYDIRMA" : "—");
            TextIn(g, sample, fMono, Gfx.A(Dim, 0.85f * cf * ta), new RectangleF(X0 + 80, 62, X1 - X0 - 80, 16), EllR);
        }

        void DrawFanGaming(Graphics g, float cf)
        {
            Color fc = FanColor(fanMode);
            IconBox(g, fc, cf);
            FanGlyph(g, ICX, CY, Color.White, cf, 1f + 0.06f * bump, spin);
            Label(g, "FAN MODU", cf);
            string status = AsusAcpi.PerfName(fanMode).ToUpper(Tr);
            float ta = Gfx.EaseOut(textA);
            using (var b = new SolidBrush(Gfx.A(Gfx.Mix(Color.White, fc, 0.75f), cf * ta))) Gfx.Text(g, status, fStatus, b, X0 - (1 - ta) * 14, 39);

            int lit = Intensity(fanMode);
            for (int i = 0; i < 3; i++)
            {
                float x = X1 - 46 + i * 15;
                bool on = i < lit;
                float a = on ? 0.55f + 0.45f * (float)Math.Sin(time * 8 - i * 1.2) : 0.12f;
                using (var b = new SolidBrush(Gfx.A(on ? fc : Color.White, a * cf)))
                    g.FillPolygon(b, new[] { new PointF(x, 23), new PointF(x + 8, 33), new PointF(x, 43), new PointF(x + 5, 43), new PointF(x + 13, 33), new PointF(x + 5, 23) });
            }
            if (cfg.FanRpm && !string.IsNullOrEmpty(fanSub))
                TextIn(g, fanSub, fMono, Gfx.A(Dim, 0.8f * cf), new RectangleF(X0 + 40, 63, X1 - X0 - 40, 16), EllR);
        }

        // =====================================================================
        //  Diğer görünümler
        // =====================================================================
        int glyph; string cHead, cTitle, cValue, cSub; float cLevel; int cSegs; bool cOff;

        void BuildCard()
        {
            cSub = null; cValue = null; cLevel = -1; cSegs = 0; cOff = false;
            switch (Mode)
            {
                case MVolume:
                    glyph = 0; cHead = "Ses Düzeyi"; cTitle = "Ses"; cOff = volMuted;
                    cValue = volMuted ? "Sessiz" : "%" + (int)Math.Round(Gfx.Clamp01(shown) * 100); cLevel = Gfx.Clamp01(shown);
                    break;
                case MMic:
                    glyph = 1; cHead = "Mikrofon"; cTitle = "Mikrofon"; cOff = micMuted;
                    cValue = micMuted ? "Kapalı" : "Açık"; cSub = micMuted ? "Sesiniz iletilmiyor" : "Sesiniz iletiliyor";
                    break;
                case MMedia:
                    glyph = 2; cHead = media.Source; cTitle = media.Title;
                    cSub = (media.Artist.Length > 0 ? media.Artist + "  •  " : "") + media.Source + (media.Playing ? "" : "  •  Duraklatıldı");
                    break;
                case MKbd:
                    glyph = 3; cHead = "Klavye Işığı"; cTitle = "Klavye ışığı"; cOff = kbdLvl == 0;
                    cValue = kbdLvl == 0 ? "Kapalı" : "Seviye " + kbdLvl + "/" + kbdMax; cLevel = Gfx.Clamp01(kbdShown); cSegs = kbdMax;
                    break;
                case MLock:
                    glyph = 5; cHead = LockName(lockKey); cTitle = cHead; cValue = lockOn ? "Açık" : "Kapalı";
                    cSub = lockKey == 0 ? (lockOn ? "Büyük harfler" : "Küçük harfler") : lockKey == 1 ? (lockOn ? "Sayı tuşları" : "Yön tuşları") : null;
                    break;
                default:
                    glyph = 4; cHead = "Fan Modu"; cTitle = "Fan modu"; cValue = AsusAcpi.PerfName(fanMode);
                    cSub = cfg.FanRpm ? fanSub : null; cLevel = Intensity(fanMode) / 3f; cSegs = 3;
                    break;
            }
        }

        void Glyph(Graphics g, float cx, float cy, Color col, Color off, Color gap, float cf, float sc)
        {
            switch (glyph)
            {
                case 0: Speaker(g, cx, cy, Gfx.Clamp01(shown), muteA, off, col, cf, sc); break;
                case 1: MicGlyph(g, cx, cy, sc, cf, micA, off, col, gap); break;
                case 2: NoteGlyph(g, cx, cy, col, cf, sc); break;
                case 3: KeyboardGlyph(g, cx, cy + 2 * sc, col, cf, sc, kbdShown); break;
                case 5: LockGlyph(g, cx, cy, col, cf, sc, lockKey, lockA); break;
                default: FanGlyph(g, cx, cy, col, cf, sc, spin); break;
            }
        }

        void Shadow(Graphics g, RectangleF r, float rad, int steps, int alpha, float dy)
        {
            for (int i = steps; i >= 1; i--)
            {
                var s = RectangleF.Inflate(r, i, i); s.Offset(0, dy);
                using (var p = Gfx.Round(s, rad + i)) using (var b = new SolidBrush(Color.FromArgb(alpha, 0, 0, 0))) g.FillPath(b, p);
            }
        }

        void RenderSkin(Graphics g, float cf)
        {
            BuildCard();
            switch (cfg.Skin)
            {
                case 1: DrawOffice(g, cf); if (HasRow) MediaRow(g, Color.FromArgb(28, 28, 28), Color.FromArgb(110, 110, 110), Color.FromArgb(24, 0, 0, 0), fOfT, fOfS, cf, false); break;
                case 2: DrawXp(g, cf); if (HasRow) MediaRow(g, Color.Black, Color.FromArgb(70, 70, 70), Color.FromArgb(90, 0, 45, 150), fXpB, fXpS, cf, false); break;
                case 3: DrawWin7(g, cf); if (HasRow) MediaRow(g, Color.White, Color.FromArgb(195, 255, 255, 255), Color.FromArgb(60, 255, 255, 255), fW7T, fW7S, cf, false); break;
                default: DrawMac(g, cf); if (HasRow) MediaRow(g, Color.White, Color.FromArgb(150, 255, 255, 255), Color.FromArgb(34, 255, 255, 255), fOfT, fMacS, cf, false); break;
            }
        }

        static Color Mul(Color c, float k) { return Color.FromArgb((int)(c.A * Gfx.Clamp01(k)), c.R, c.G, c.B); }

        /// Ses göstergesinin altındaki "şu an çalan" satırı (tüm görünümler)
        void MediaRow(Graphics g, Color text, Color dim, Color sep, Font ft, Font fs, float cf, bool gaming)
        {
            var m = vm; if (m == null) return;
            bool mac = cfg.Skin == 4;
            float top = mac ? P.Y + 196 : 96, h = mac ? 38 : 34, x0 = P.X + 16, x1 = P.Right - 16;
            using (var pen = new Pen(Mul(sep, cf))) g.DrawLine(pen, x0, top - 7, x1, top - 7);

            var ar = new RectangleF(x0, top, h, h);
            using (var path = gaming ? Gfx.Chamfer4(ar, 5) : Gfx.Round(ar, mac ? 7 : 3))
            {
                if (cfg.MediaArt && m.Art != null)
                {
                    g.SetClip(path, CombineMode.Intersect);
                    using (var ia = new System.Drawing.Imaging.ImageAttributes())
                    {
                        ia.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = cf });
                        g.DrawImage(m.Art, new[] { ar.Location, new PointF(ar.Right, ar.Top), new PointF(ar.Left, ar.Bottom) },
                                    new RectangleF(0, 0, m.Art.Width, m.Art.Height), GraphicsUnit.Pixel, ia);
                    }
                    g.ResetClip();
                }
                else
                {
                    using (var b = new SolidBrush(Gfx.A(m.Brand, 0.22f * cf))) g.FillPath(b, path);
                    NoteGlyph(g, ar.X + h / 2, ar.Y + h / 2, m.Brand, cf, h / 34f * 0.72f);
                }
                using (var pen = new Pen(Gfx.A(m.Brand, (gaming ? 0.8f : 0.35f) * cf), 1.2f)) g.DrawPath(pen, path);
            }

            float hb = Gfx.EaseOut(hoverA), b0 = MediaButton(0).X;
            float eqW = 18, tx = ar.Right + 10, tw = (mac ? x1 - eqW - 8 : Gfx.Lerp(x1 - eqW - 8, b0 - 8, hb)) - tx;
            float cf0 = cf;
            if (mac) cf *= 1 - hb * 0.999f;   // macOS: yazı yerini butonlara bırakır
            float w = Gfx.Measure(g, m.Title, ft);
            g.SetClip(new RectangleF(tx, top - 3, tw, h / 2 + 5), CombineMode.Intersect);
            using (var b = new SolidBrush(Mul(text, cf)))
            {
                if (w <= tw) Gfx.Text(g, m.Title, ft, b, tx, top - 1);
                else
                {
                    float loop = w + 46, off = (Math.Max(0, (float)(time - mediaAt) - 1.2f) * 34) % loop;
                    Gfx.Text(g, m.Title, ft, b, tx - off, top - 1);
                    Gfx.Text(g, m.Title, ft, b, tx - off + loop, top - 1);
                }
            }
            g.ResetClip();
            string sub = (m.Artist.Length > 0 ? m.Artist + "  •  " : "") + m.Source + (m.Playing ? "" : "  •  Duraklatıldı");
            TextIn(g, sub, fs, Mul(dim, cf), new RectangleF(tx, top + h / 2 + 1, tw, h / 2), Ell);

            float ex = x1 - eqW + 2, eb = top + h / 2 + 7;
            if (hb < 0.99f)
                using (var b = new SolidBrush(Gfx.A(m.Brand, cf * (1 - hb))))
                {
                    if (m.Playing)
                        for (int i = 0; i < 4; i++)
                        {
                            float bh = 3 + 10 * Math.Abs((float)Math.Sin(time * (6 + i * 1.7) + i));
                            g.FillRectangle(b, ex + i * 4.5f, eb - bh, 3, bh);
                        }
                    else { g.FillRectangle(b, ex + 2, eb - 12, 3.5f, 12); g.FillRectangle(b, ex + 9, eb - 12, 3.5f, 12); }
                }
            if (hb > 0.01f) MediaButtons(g, text, m, gaming, cf0 * hb);
        }

        /// Fare üzerindeyken çıkan önceki / oynat-duraklat / sonraki butonları
        void MediaButtons(Graphics g, Color text, MediaInfo m, bool gaming, float a)
        {
            int over = Hover ? HitButton(Mouse) : -1;
            for (int i = 0; i < 3; i++)
            {
                var r = MediaButton(i);
                float pr = i == pressIdx ? pressA : 0, hv = i == over ? 1 : 0;
                float k = 1 - 0.08f * pr;
                var rr = new RectangleF(r.X + r.Width * (1 - k) / 2, r.Y + r.Height * (1 - k) / 2, r.Width * k, r.Height * k);
                using (var path = gaming ? Gfx.Chamfer4(rr, 5) : Gfx.Round(rr, cfg.Skin == 4 ? rr.Height / 2 : 5))
                {
                    Color fill = gaming || i == 1 ? m.Brand : text;
                    float fa = (i == 1 ? 0.22f : 0.08f) + 0.16f * hv + 0.3f * pr;
                    using (var b = new SolidBrush(Gfx.A(fill, Math.Min(1, fa) * a))) g.FillPath(b, path);
                    if (gaming || hv > 0)
                        using (var pen = new Pen(Gfx.A(gaming ? m.Brand : text, (0.35f + 0.5f * hv) * a), 1.2f)) g.DrawPath(pen, path);
                }
                float s = (i == 1 ? 6.2f : 5f) * (1 + 0.1f * hv);
                TransportGlyph(g, i, r.X + r.Width / 2, r.Y + r.Height / 2, s, Mul(text, a), m.Playing);
            }
        }

        // ---------- Ofis (açık, sade) ----------
        void DrawOffice(Graphics g, float cf)
        {
            int op = (int)(cfg.BgOpacity * 2.55f);
            Color acc = Mode == MMedia ? media.Brand : (Mode == MFan ? FanColor(fanMode) : Color.FromArgb(15, 108, 189));
            Color offc = Color.FromArgb(196, 43, 28), col = cOff ? offc : acc;
            Shadow(g, P, 8, 7, 6, 2);
            using (var path = Gfx.Round(P, 8))
            {
                using (var b = new SolidBrush(Color.FromArgb(op, 251, 251, 251))) g.FillPath(b, path);
                using (var pen = new Pen(Color.FromArgb(28, 0, 0, 0))) g.DrawPath(pen, path);
            }
            var ib = new RectangleF(P.X + 14, CY - 20, 40, 40);
            if (!DrawArt(g, ib, 6, Color.FromArgb(30, 0, 0, 0), cf))
            {
                using (var p = Gfx.Round(ib, 6)) using (var b = new SolidBrush(Gfx.A(col, 0.12f * cf))) g.FillPath(b, p);
                Glyph(g, ib.X + 20, CY, col, offc, Color.FromArgb(251, 251, 251), cf, 0.9f);
            }
            float x0 = P.X + 66, x1 = P.Right - 16, wv = cValue == null ? 0 : Gfx.Measure(g, cValue, fOfV) + 10;
            bool bar = cLevel >= 0;
            float ty = bar || cSub != null ? 24 : 34;
            TextIn(g, cTitle, fOfT, Color.FromArgb((int)(255 * cf), 28, 28, 28), new RectangleF(x0, ty, x1 - x0 - wv, 20), Ell);
            TextIn(g, cValue, fOfV, Gfx.A(cOff ? offc : Color.FromArgb(96, 96, 96), cf), new RectangleF(x1 - wv, ty + 1, wv, 20), EllR);
            if (bar)
            {
                float y = cSub != null ? 64 : 58;
                if (cSub != null) TextIn(g, cSub, fOfS, Gfx.A(Color.FromArgb(110, 110, 110), cf), new RectangleF(x0, 43, x1 - x0, 16), Ell);
                if (cSegs > 0)
                {
                    float gap = 4, sw = (x1 - x0 - gap * (cSegs - 1)) / cSegs, lit = cLevel * cSegs;
                    for (int i = 0; i < cSegs; i++)
                        using (var p = Gfx.Round(new RectangleF(x0 + i * (sw + gap), y - 3, sw, 6), 3))
                        using (var b = new SolidBrush(Gfx.A(Gfx.Mix(Color.FromArgb(220, 220, 220), col, Gfx.Clamp01(lit - i)), cf))) g.FillPath(b, p);
                }
                else
                {
                    using (var p = Gfx.Round(new RectangleF(x0, y - 2, x1 - x0, 4), 2)) using (var b = new SolidBrush(Color.FromArgb((int)(40 * cf), 0, 0, 0))) g.FillPath(b, p);
                    float fx = x0 + (x1 - x0) * cLevel;
                    if (fx > x0 + 1) using (var p = Gfx.Round(new RectangleF(x0, y - 2, fx - x0, 4), 2)) using (var b = new SolidBrush(Gfx.A(col, cf))) g.FillPath(b, p);
                    using (var b = new SolidBrush(Gfx.A(Color.White, cf))) g.FillEllipse(b, fx - 8, y - 8, 16, 16);
                    using (var pen = new Pen(Color.FromArgb((int)(45 * cf), 0, 0, 0))) g.DrawEllipse(pen, fx - 8, y - 8, 16, 16);
                    float k = 4.5f * (1 + 0.25f * bump);
                    using (var b = new SolidBrush(Gfx.A(col, cf))) g.FillEllipse(b, fx - k, y - k, k * 2, k * 2);
                }
            }
            else if (cSub != null)
                TextIn(g, cSub, fOfS, Gfx.A(Color.FromArgb(110, 110, 110), cf), new RectangleF(x0, 46, x1 - x0, 16), Ell);
        }

        // ---------- Windows XP (Luna) ----------
        void DrawXp(Graphics g, float cf)
        {
            int op = (int)(cfg.BgOpacity * 2.55f);
            Color blue = Color.FromArgb(0, 70, 213), red = Color.FromArgb(200, 30, 30), col = cOff ? red : blue;
            var sh = P; sh.Offset(3, 3);
            using (var p = Gfx.Round(sh, 7)) using (var b = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillPath(b, p);
            using (var path = Gfx.Round(P, 7))
            {
                using (var b = new SolidBrush(Color.FromArgb(op, 236, 233, 216))) g.FillPath(b, path);
                g.SetClip(path, CombineMode.Intersect);
                var band = new RectangleF(P.X, P.Y, P.Width, 25);
                using (var lb = new LinearGradientBrush(new RectangleF(band.X, band.Y - 0.5f, band.Width, band.Height + 1), Color.Blue, Color.Blue, 90f))
                {
                    var cb = new ColorBlend(5);
                    cb.Colors = new[] { Color.FromArgb(0, 88, 238), Color.FromArgb(61, 149, 255), Color.FromArgb(0, 98, 248), Color.FromArgb(0, 84, 232), Color.FromArgb(0, 64, 200) };
                    cb.Positions = new[] { 0f, 0.12f, 0.42f, 0.8f, 1f };
                    lb.InterpolationColors = cb;
                    g.FillRectangle(lb, band);
                }
                using (var pen = new Pen(Color.FromArgb(0, 45, 150))) g.DrawLine(pen, P.X, P.Y + 25, P.Right, P.Y + 25);
                g.ResetClip();
                using (var pen = new Pen(Color.FromArgb(0, 52, 170), 1.4f)) g.DrawPath(pen, path);
            }
            TextIn(g, cHead, fXpH, Color.FromArgb((int)(200 * cf), 10, 24, 131), new RectangleF(P.X + 11, P.Y + 6, P.Width - 46, 18), Ell);
            TextIn(g, cHead, fXpH, Gfx.A(Color.White, cf), new RectangleF(P.X + 10, P.Y + 5, P.Width - 46, 18), Ell);
            var xb = new RectangleF(P.Right - 23, P.Y + 3.5f, 18, 18);
            using (var p = Gfx.Round(xb, 3))
            {
                using (var b = new LinearGradientBrush(xb, Color.FromArgb(235, 120, 90), Color.FromArgb(190, 50, 20), 90f)) g.FillPath(b, p);
                using (var pen = new Pen(Color.White, 1)) g.DrawPath(pen, p);
            }
            using (var pen = Gfx.RoundPen(Color.White, 1.8f))
            {
                g.DrawLine(pen, xb.X + 5, xb.Y + 5, xb.Right - 5, xb.Bottom - 5);
                g.DrawLine(pen, xb.Right - 5, xb.Y + 5, xb.X + 5, xb.Bottom - 5);
            }

            float top = P.Y + 25, cy = top + 23.5f, x0 = P.X + 50, x1 = P.Right - 10;
            if (!DrawArt(g, new RectangleF(P.X + 8, top + 6, 35, 35), 2, Color.FromArgb(120, 120, 120), cf))
                Glyph(g, P.X + 26, cy, col, red, Color.FromArgb(236, 233, 216), cf, 0.95f);
            string main = Mode == MMedia ? cTitle : (cValue != null ? cTitle + ": " + cValue : cTitle);
            TextIn(g, main, Mode == MMedia ? fXpB : fXpM, Color.FromArgb((int)(255 * cf), 0, 0, 0), new RectangleF(x0, top + 6, x1 - x0, 16), Ell);
            if (cLevel >= 0)
            {
                var pr = new RectangleF(x0, top + 25, x1 - x0, 14);
                using (var p = Gfx.Round(pr, 2))
                {
                    using (var b = new SolidBrush(Gfx.A(Color.White, cf))) g.FillPath(b, p);
                    using (var pen = new Pen(Color.FromArgb((int)(255 * cf), 128, 128, 128))) g.DrawPath(pen, p);
                }
                float ax = pr.X + 2, aw = pr.Width - 4, fw = aw * cLevel;
                int n = (int)Math.Round(fw / 10);
                for (int i = 0; i < n; i++)
                {
                    var r = new RectangleF(ax + i * 10, pr.Y + 2, 8, pr.Height - 4);
                    if (r.Right > ax + aw) break;
                    using (var b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 0.5f, r.Width, r.Height + 1), Color.Green, Color.Green, 90f))
                    {
                        var cb = new ColorBlend(3);
                        cb.Colors = cOff && Mode == MVolume
                            ? new[] { Color.FromArgb(240, 200, 200), Color.FromArgb(210, 60, 60), Color.FromArgb(170, 30, 30) }
                            : new[] { Color.FromArgb(182, 248, 180), Color.FromArgb(37, 203, 37), Color.FromArgb(22, 170, 22) };
                        cb.Positions = new[] { 0f, 0.5f, 1f };
                        b.InterpolationColors = cb;
                        g.FillRectangle(b, r);
                    }
                }
            }
            else if (cSub != null)
                TextIn(g, cSub, fXpS, Color.FromArgb((int)(255 * cf), 70, 70, 70), new RectangleF(x0, top + 26, x1 - x0, 15), Ell);
        }

        // ---------- Windows 7 (Aero cam) ----------
        void DrawWin7(Graphics g, float cf)
        {
            float op = cfg.BgOpacity / 100f;
            Shadow(g, P, 8, 6, 10, 2);
            using (var path = Gfx.Round(P, 8))
            {
                using (var b = new LinearGradientBrush(P, Color.FromArgb((int)(170 * op), 92, 136, 186), Color.FromArgb((int)(205 * op), 22, 44, 78), 90f))
                    g.FillPath(b, path);
                g.SetClip(path, CombineMode.Intersect);
                var gl = new RectangleF(P.X, P.Y, P.Width, Math.Min(P.Height * 0.47f, 34));
                using (var b = new LinearGradientBrush(new RectangleF(gl.X, gl.Y - 1, gl.Width, gl.Height + 2), Color.FromArgb(95, 255, 255, 255), Color.FromArgb(22, 255, 255, 255), 90f))
                    g.FillRectangle(b, gl);
                using (var b = new System.Drawing.Drawing2D.PathGradientBrush(new[] { new PointF(P.X + 40, P.Bottom + 20), new PointF(P.X + 40, P.Bottom - 40), new PointF(P.Right - 40, P.Bottom - 40), new PointF(P.Right - 40, P.Bottom + 20) }))
                {
                    b.CenterColor = Color.FromArgb(50, 160, 220, 255); b.SurroundColors = new[] { Color.Transparent };
                    g.FillRectangle(b, P);
                }
                g.ResetClip();
                using (var pen = new Pen(Color.FromArgb(150, 0, 0, 0))) g.DrawPath(pen, path);
                using (var p2 = Gfx.Round(RectangleF.Inflate(P, -1.2f, -1.2f), 7)) using (var pen = new Pen(Color.FromArgb(120, 255, 255, 255))) g.DrawPath(pen, p2);
            }
            Color red = Color.FromArgb(255, 110, 110);
            var ar = new RectangleF(P.X + 12, CY - 19, 38, 38);
            if (!DrawArt(g, ar, 3, Color.FromArgb(200, 255, 255, 255), cf))
            {
                Glyph(g, P.X + 32, CY + 1.2f, Color.FromArgb(110, 0, 0, 0), Color.FromArgb(110, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), cf, 1.05f);
                Glyph(g, P.X + 31, CY, Color.White, red, Color.FromArgb(60, 90, 130), cf, 1.05f);
            }
            float x0 = P.X + 60, x1 = P.Right - 14, wv = cValue == null ? 0 : Gfx.Measure(g, cValue, fW7T) + 10;
            bool bar = cLevel >= 0;
            float ty = bar || cSub != null ? 23 : 33;
            Shade(g, cTitle, fW7T, new RectangleF(x0, ty, x1 - x0 - wv, 19), Ell, cf, 1f);
            Shade(g, cValue, fW7T, new RectangleF(x1 - wv, ty, wv, 19), EllR, cf, 0.85f);
            if (bar)
            {
                float y = cSub != null ? 66 : 56;
                if (cSub != null) Shade(g, cSub, fW7S, new RectangleF(x0, 40, x1 - x0, 16), Ell, cf, 0.75f);
                var tr = new RectangleF(x0, y - 6, x1 - x0, 12);
                using (var p = Gfx.Round(tr, 2.5f))
                {
                    using (var b = new SolidBrush(Color.FromArgb((int)(95 * cf), 0, 0, 0))) g.FillPath(b, p);
                    using (var pen = new Pen(Color.FromArgb((int)(100 * cf), 255, 255, 255))) g.DrawPath(pen, p);
                }
                float fw = (tr.Width - 2) * cLevel;
                if (fw > 2)
                {
                    var fr = new RectangleF(tr.X + 1, tr.Y + 1, fw, tr.Height - 2);
                    bool rd = cOff && Mode == MVolume;
                    using (var p = Gfx.Round(fr, 2))
                    {
                        using (var b = new LinearGradientBrush(new RectangleF(fr.X, fr.Y - 0.5f, fr.Width, fr.Height + 1), Color.Green, Color.Green, 90f))
                        {
                            var cb = new ColorBlend(3);
                            cb.Colors = rd ? new[] { Color.FromArgb(255, 150, 150), Color.FromArgb(218, 38, 38), Color.FromArgb(160, 20, 20) }
                                           : new[] { Color.FromArgb(150, 240, 120), Color.FromArgb(6, 176, 37), Color.FromArgb(10, 130, 30) };
                            cb.Positions = new[] { 0f, 0.55f, 1f };
                            b.InterpolationColors = cb;
                            g.FillPath(b, p);
                        }
                        g.SetClip(p, CombineMode.Intersect);
                        using (var b = new SolidBrush(Color.FromArgb((int)(90 * cf), 255, 255, 255))) g.FillRectangle(b, fr.X, fr.Y, fr.Width, fr.Height * 0.45f);
                        float sx = fr.X - 50 + (float)((time * 150) % (fr.Width + 100));
                        using (var b = new LinearGradientBrush(new RectangleF(sx, fr.Y, 50, fr.Height), Color.FromArgb(0, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 0f))
                        {
                            var cb = new ColorBlend(3);
                            cb.Colors = new[] { Color.FromArgb(0, 255, 255, 255), Color.FromArgb((int)(130 * cf), 255, 255, 255), Color.FromArgb(0, 255, 255, 255) };
                            cb.Positions = new[] { 0f, 0.5f, 1f };
                            b.InterpolationColors = cb;
                            g.FillRectangle(b, sx, fr.Y, 50, fr.Height);
                        }
                        g.ResetClip();
                    }
                }
                if (cSegs > 1)
                    using (var pen = new Pen(Color.FromArgb((int)(120 * cf), 0, 0, 0)))
                        for (int i = 1; i < cSegs; i++) { float x = tr.X + tr.Width * i / cSegs; g.DrawLine(pen, x, tr.Y + 1, x, tr.Bottom - 1); }
            }
            else if (cSub != null) Shade(g, cSub, fW7S, new RectangleF(x0, 45, x1 - x0, 16), Ell, cf, 0.75f);
        }

        void Shade(Graphics g, string s, Font f, RectangleF r, StringFormat sf, float cf, float a)
        {
            if (string.IsNullOrEmpty(s)) return;
            var r2 = r; r2.Offset(1, 1);
            TextIn(g, s, f, Color.FromArgb((int)(150 * cf * a), 0, 0, 0), r2, sf);
            TextIn(g, s, f, Color.FromArgb((int)(255 * cf * a), 255, 255, 255), r, sf);
        }

        // ---------- macOS (kare HUD) ----------
        void DrawMac(Graphics g, float cf)
        {
            float op = cfg.BgOpacity / 100f, cx = P.X + P.Width / 2;
            Shadow(g, P, 22, 8, 5, 3);
            using (var path = Gfx.Round(P, 22))
            {
                using (var b = new SolidBrush(Color.FromArgb((int)(222 * op), 34, 34, 37))) g.FillPath(b, path);
                g.SetClip(path, CombineMode.Intersect);
                using (var b = new LinearGradientBrush(new RectangleF(P.X, P.Y - 2, P.Width, P.Height * 0.6f), Color.FromArgb(22, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                    g.FillRectangle(b, P.X, P.Y, P.Width, P.Height * 0.45f);
                g.ResetClip();
                using (var pen = new Pen(Color.FromArgb(34, 255, 255, 255))) g.DrawPath(pen, path);
            }
            Color white = Color.White, red = Color.FromArgb(255, 100, 100);
            if (!DrawArt(g, new RectangleF(cx - 46, P.Y + 22, 92, 92), 12, Color.FromArgb(40, 255, 255, 255), cf))
                Glyph(g, cx, P.Y + 68, white, red, Color.FromArgb(34, 34, 37), cf * 0.95f, 2.5f + 0.15f * bump);

            string main, sub;
            switch (Mode)
            {
                case MVolume: main = cValue; sub = null; break;
                case MMic: main = "Mikrofon " + cValue.ToLower(Tr); sub = null; break;
                case MMedia: main = cTitle; sub = cSub; break;
                case MKbd: main = cTitle; sub = cValue; break;
                case MLock: main = cTitle + " " + cValue.ToLower(Tr); sub = cSub; break;
                default: main = "Fan: " + cValue; sub = cSub; break;
            }
            TextIn(g, main, fMacT, Gfx.A(white, cf), new RectangleF(P.X + 12, P.Y + 124, P.Width - 24, 20), EllC);
            TextIn(g, sub, fMacS, Gfx.A(white, 0.6f * cf), new RectangleF(P.X + 12, P.Y + 144, P.Width - 24, 16), EllC);
            if (cLevel >= 0)
            {
                int n = cSegs > 0 ? cSegs : 16;
                float w = 156, gap = 2.2f, sw = (w - gap * (n - 1)) / n, x0 = cx - w / 2, y = P.Y + 170, lit = cLevel * n;
                for (int i = 0; i < n; i++)
                {
                    float f = Gfx.Clamp01(lit - i);
                    using (var b = new SolidBrush(Gfx.A(white, (0.16f + 0.84f * f) * cf)))
                        g.FillRectangle(b, x0 + i * (sw + gap), y, sw, 7);
                }
            }
        }
    }
}
