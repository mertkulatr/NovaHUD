using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace TufKeys
{
    /// Çizim yardımcıları: kolaylaştırma eğrileri, renkler, şekiller, yazı tipleri.
    static class Gfx
    {
        public static float Clamp01(float v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        public static float Approach(float v, float t, float d) { return v < t ? Math.Min(t, v + d) : Math.Max(t, v - d); }
        public static float EaseOut(float t) { t = 1 - Clamp01(t); return 1 - t * t * t; }
        public static float EaseInOut(float t) { t = Clamp01(t); return t < 0.5f ? 4 * t * t * t : 1 - (float)Math.Pow(-2 * t + 2, 3) / 2; }
        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1; float x = Clamp01(t) - 1;
            return 1 + c3 * x * x * x + c1 * x * x;
        }

        public static Color A(Color c, float a) { return Color.FromArgb((int)(Clamp01(a) * 255), c.R, c.G, c.B); }
        public static Color Mix(Color x, Color y, float t)
        {
            t = Clamp01(t);
            return Color.FromArgb((int)(x.A + (y.A - x.A) * t), (int)(x.R + (y.R - x.R) * t),
                                  (int)(x.G + (y.G - x.G) * t), (int)(x.B + (y.B - x.B) * t));
        }
        public static Color Desat(Color c, float t)
        {
            int l = (int)(c.R * 0.3 + c.G * 0.59 + c.B * 0.11);
            l = (int)(l * 0.6 + 40);
            return Mix(c, Color.FromArgb(c.A, l, l, l + 6 > 255 ? 255 : l + 6), t);
        }

        // ---------- Şekiller ----------
        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath(); float d = rad * 2;
            if (d > r.Height) d = r.Height; if (d > r.Width) d = r.Width;
            if (d < 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }

        /// Sol üst ve sağ alt köşesi kesik (HUD) dikdörtgen
        public static GraphicsPath Chamfer(RectangleF r, float c)
        {
            var p = new GraphicsPath();
            p.AddPolygon(new[] {
                new PointF(r.Left + c, r.Top), new PointF(r.Right, r.Top), new PointF(r.Right, r.Bottom - c),
                new PointF(r.Right - c, r.Bottom), new PointF(r.Left, r.Bottom), new PointF(r.Left, r.Top + c) });
            return p;
        }

        /// Dört köşesi kesik dikdörtgen
        public static GraphicsPath Chamfer4(RectangleF r, float c)
        {
            var p = new GraphicsPath();
            p.AddPolygon(new[] {
                new PointF(r.Left + c, r.Top), new PointF(r.Right - c, r.Top), new PointF(r.Right, r.Top + c),
                new PointF(r.Right, r.Bottom - c), new PointF(r.Right - c, r.Bottom), new PointF(r.Left + c, r.Bottom),
                new PointF(r.Left, r.Bottom - c), new PointF(r.Left, r.Top + c) });
            return p;
        }

        /// Sağa yatık paralelkenar
        public static PointF[] Para(float x, float y, float w, float h, float skew)
        {
            return new[] { new PointF(x + skew, y), new PointF(x + w, y), new PointF(x + w - skew, y + h), new PointF(x, y + h) };
        }

        public static Pen RoundPen(Color c, float w)
        {
            return new Pen(c, w) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        }

        // ---------- Yazı tipleri ----------
        static HashSet<string> families;
        public static string Family(params string[] names)
        {
            if (families == null)
            {
                families = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var ifc = new InstalledFontCollection())
                    foreach (var f in ifc.Families) families.Add(f.Name);
            }
            foreach (var n in names) if (families.Contains(n)) return n;
            return "Segoe UI";
        }

        public static string Head { get { return Family("Bahnschrift SemiBold", "Bahnschrift", "Segoe UI Semibold"); } }
        public static string HeadCond { get { return Family("Bahnschrift SemiBold Condensed", "Bahnschrift SemiBold", "Segoe UI Semibold"); } }
        public static string Body { get { return Family("Bahnschrift", "Segoe UI"); } }
        public static string Mono { get { return Family("Consolas", "Courier New"); } }

        public static Font Px(string family, float px) { return new Font(family, px, FontStyle.Regular, GraphicsUnit.Pixel); }

        // ---------- Aralıklı (letter-spaced) yazı ----------
        static readonly StringFormat Typo = StringFormat.GenericTypographic;

        public static float MeasureSpaced(Graphics g, string s, Font f, float spacing)
        {
            float w = 0;
            foreach (char ch in s)
            {
                string c = ch.ToString();
                w += (ch == ' ' ? f.Size * 0.3f : g.MeasureString(c, f, 1000, Typo).Width) + spacing;
            }
            return Math.Max(0, w - spacing);
        }

        public static void DrawSpaced(Graphics g, string s, Font f, Brush b, float x, float y, float spacing)
        {
            foreach (char ch in s)
            {
                string c = ch.ToString();
                if (ch != ' ') g.DrawString(c, f, b, x, y, Typo);
                x += (ch == ' ' ? f.Size * 0.3f : g.MeasureString(c, f, 1000, Typo).Width) + spacing;
            }
        }

        public static float Measure(Graphics g, string s, Font f) { return g.MeasureString(s, f, 1000, Typo).Width; }
        public static void Text(Graphics g, string s, Font f, Brush b, float x, float y) { g.DrawString(s, f, b, x, y, Typo); }
    }
}
