using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace NovaHUD
{
    /// Koyu "gaming" arayüz renkleri
    static class UI
    {
        public static float S = 1;
        public static readonly Color Bg = Color.FromArgb(11, 12, 16), Side = Color.FromArgb(15, 16, 22),
            Card = Color.FromArgb(21, 23, 31), Card2 = Color.FromArgb(30, 33, 43), Border = Color.FromArgb(42, 46, 59),
            Text = Color.FromArgb(236, 238, 244), Dim = Color.FromArgb(140, 147, 166);
        public static Color A = Color.FromArgb(255, 214, 10), B = Color.FromArgb(255, 106, 0);
        public const string Icons = "Segoe MDL2 Assets";

        public static Font F(float pt, bool bold) { return new Font(bold ? Gfx.Head : Gfx.Body, pt); }

        public static void Prep(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        public static readonly StringFormat Center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        public static readonly StringFormat Left = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        /// Vurgu rengine göre okunaklı yazı rengi
        public static Color On(Color c) { return c.R * 0.3 + c.G * 0.59 + c.B * 0.11 > 150 ? Color.FromArgb(14, 14, 18) : Color.White; }
    }

    /// Ortak temel: çift tamponlu, kendi çizen kontrol
    class GControl : Control
    {
        protected bool hover, down;
        public GControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ForeColor = UI.Text;
            Cursor = Cursors.Hand;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected float C(float v) { return v * UI.S; }
    }

    // =====================================================================
    class GButton : GControl
    {
        public bool Primary, Danger, Flat;
        public string Glyph;

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; UI.Prep(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color fill, border, text;
            if (Primary)
            {
                fill = down ? UI.B : (hover ? Gfx.Mix(UI.A, Color.White, 0.15f) : UI.A);
                border = fill; text = UI.On(fill);
            }
            else if (Flat)
            {
                fill = hover ? (Danger ? Color.FromArgb(220, 40, 60) : UI.Card2) : Color.Transparent;
                border = Color.Transparent; text = hover && Danger ? Color.White : UI.Dim;
            }
            else
            {
                fill = down ? UI.Card2 : (hover ? UI.Card2 : UI.Card);
                border = hover ? UI.A : UI.Border; text = UI.Text;
            }
            using (var path = Flat ? Gfx.Round(r, 0) : Gfx.Chamfer(r, C(7)))
            {
                if (Primary && hover)
                    using (var pen = new Pen(Gfx.A(UI.A, 0.25f), C(6)) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                if (border.A > 0) using (var pen = new Pen(border, 1)) g.DrawPath(pen, path);
            }
            using (var b = new SolidBrush(text))
            {
                if (!string.IsNullOrEmpty(Glyph) && string.IsNullOrEmpty(Text))
                    using (var f = new Font(UI.Icons, 8.5f)) g.DrawString(Glyph, f, b, r, UI.Center);
                else if (!string.IsNullOrEmpty(Glyph))
                {
                    using (var f = new Font(UI.Icons, 9f))
                    {
                        float tw = g.MeasureString(Text, Font).Width, gw = C(22);
                        float x0 = (Width - tw - gw) / 2;
                        g.DrawString(Glyph, f, b, new RectangleF(x0, 0, gw, Height), UI.Center);
                        g.DrawString(Text, Font, b, new RectangleF(x0 + gw, 0, tw + 4, Height), UI.Left);
                    }
                }
                else g.DrawString(Text, Font, b, r, UI.Center);
            }
        }
    }

    // =====================================================================
    class GToggle : GControl
    {
        bool chk; float anim;
        readonly Timer t = new Timer { Interval = 15 };
        public event EventHandler CheckedChanged;

        public GToggle() { t.Tick += delegate { anim = Gfx.Approach(anim, chk ? 1 : 0, 0.12f); if (anim == (chk ? 1 : 0)) t.Stop(); Invalidate(); }; }

        public bool Checked
        {
            get { return chk; }
            set { if (chk == value) return; chk = value; t.Start(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); }
        }
        public void SetSilently(bool v) { chk = v; anim = v ? 1 : 0; Invalidate(); }

        protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; UI.Prep(g);
            float w = C(40), h = C(20), y = (Height - h) / 2;
            var tr = new RectangleF(1, y, w, h);
            float k = Gfx.EaseInOut(anim);
            using (var path = Gfx.Round(tr, h / 2))
            {
                if (k > 0.5f) using (var pen = new Pen(Gfx.A(UI.A, 0.25f * k), C(5))) g.DrawPath(pen, path);
                using (var b = new SolidBrush(Gfx.Mix(UI.Card2, UI.A, k))) g.FillPath(b, path);
                using (var pen = new Pen(hover ? UI.A : Gfx.Mix(UI.Border, UI.A, k), 1)) g.DrawPath(pen, path);
            }
            float kr = h / 2 - C(3.5f), kx = tr.Left + h / 2 + (w - h) * k;
            using (var b = new SolidBrush(k > 0.5f ? UI.On(UI.A) : UI.Text)) g.FillEllipse(b, kx - kr, tr.Top + h / 2 - kr, kr * 2, kr * 2);
            using (var b = new SolidBrush(UI.Text))
                g.DrawString(Text, Font, b, new RectangleF(w + C(12), 0, Width - w - C(12), Height), UI.Left);
        }

        protected override void Dispose(bool disposing) { if (disposing) t.Dispose(); base.Dispose(disposing); }
    }

    // =====================================================================
    class GChips : GControl
    {
        readonly string[] items;
        int sel, hov = -1;
        public event EventHandler SelectedChanged;
        public GChips(params string[] items) { this.items = items; }

        public int Selected
        {
            get { return sel; }
            set { if (sel == value) return; sel = value; Invalidate(); if (SelectedChanged != null) SelectedChanged(this, EventArgs.Empty); }
        }
        public void SetSilently(int v) { sel = v; Invalidate(); }

        RectangleF Item(int i)
        {
            float gap = C(6), w = (Width - 1 - gap * (items.Length - 1)) / items.Length;
            return new RectangleF(i * (w + gap) + 0.5f, 0.5f, w, Height - 1.5f);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = -1;
            for (int i = 0; i < items.Length; i++) if (Item(i).Contains(e.Location)) h = i;
            if (h != hov) { hov = h; Invalidate(); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { hov = -1; base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            for (int i = 0; i < items.Length; i++) if (Item(i).Contains(e.Location)) Selected = i;
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; UI.Prep(g);
            for (int i = 0; i < items.Length; i++)
            {
                var r = Item(i);
                bool s = i == sel;
                using (var path = Gfx.Chamfer(r, C(7)))
                {
                    if (s)
                    {
                        using (var pen = new Pen(Gfx.A(UI.A, 0.22f), C(5)) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
                        using (var b = new LinearGradientBrush(r, UI.A, Gfx.Mix(UI.A, UI.B, 0.6f), 0f)) g.FillPath(b, path);
                    }
                    else
                    {
                        using (var b = new SolidBrush(i == hov ? UI.Card2 : UI.Card)) g.FillPath(b, path);
                        using (var pen = new Pen(i == hov ? Gfx.A(UI.A, 0.7f) : UI.Border, 1)) g.DrawPath(pen, path);
                    }
                }
                using (var b = new SolidBrush(s ? UI.On(UI.A) : UI.Text))
                    g.DrawString(items[i], Font, b, r, UI.Center);
            }
        }
    }

    // =====================================================================
    class GSlider : GControl
    {
        int min, max, val;
        bool drag;
        public Func<int, string> Format = v => v.ToString();
        public event EventHandler ValueChanged;
        public GSlider(int min, int max, int val) { this.min = min; this.max = max; this.val = val; }

        public int Value
        {
            get { return val; }
            set { value = Math.Max(min, Math.Min(max, value)); if (val == value) return; val = value; Invalidate(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); }
        }
        public void SetSilently(int v) { val = Math.Max(min, Math.Min(max, v)); Invalidate(); }

        float TrackL { get { return C(9); } }
        float TrackR { get { return Width - C(72); } }

        void FromX(int x) { Value = (int)Math.Round(min + (x - TrackL) / (TrackR - TrackL) * (max - min)); }
        protected override void OnMouseDown(MouseEventArgs e) { drag = true; Capture = true; FromX(e.X); base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { if (drag) FromX(e.X); base.OnMouseMove(e); }
        protected override void OnMouseUp(MouseEventArgs e) { drag = false; Capture = false; base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; UI.Prep(g);
            float cy = Height / 2f, h = C(5), l = TrackL, r = TrackR;
            float f = (val - min) / (float)Math.Max(1, max - min), x = l + (r - l) * f;
            using (var b = new SolidBrush(UI.Card2)) g.FillPolygon(b, Gfx.Para(l, cy - h / 2, r - l, h, C(2)));
            using (var b = new LinearGradientBrush(new RectangleF(l - 1, 0, r - l + 2, 10), UI.A, UI.B, 0f))
                g.FillPolygon(b, Gfx.Para(l, cy - h / 2, Math.Max(C(4), x - l), h, C(2)));
            float k = C(hover || drag ? 9 : 8);
            var kr = new RectangleF(x - k, cy - k, k * 2, k * 2);
            using (var path = new GraphicsPath())
            {
                path.AddPolygon(new[] { new PointF(x, cy - k), new PointF(x + k, cy), new PointF(x, cy + k), new PointF(x - k, cy) });
                if (hover || drag) using (var pen = new Pen(Gfx.A(UI.A, 0.3f), C(6)) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
                using (var b = new SolidBrush(UI.Text)) g.FillPath(b, path);
                using (var pen = new Pen(UI.A, C(2))) g.DrawPath(pen, path);
            }
            var vr = new RectangleF(Width - C(62), (Height - C(26)) / 2, C(62), C(26));
            using (var path = Gfx.Chamfer(vr, C(6)))
            {
                using (var b = new SolidBrush(UI.Card)) g.FillPath(b, path);
                using (var pen = new Pen(UI.Border)) g.DrawPath(pen, path);
            }
            using (var b = new SolidBrush(UI.A)) g.DrawString(Format(val), Font, b, vr, UI.Center);
        }
    }

    // =====================================================================
    class ColorButton : GControl
    {
        Color col;
        public event EventHandler ColorChanged;
        public ColorButton(Color c) { col = c; }
        public Color Value { get { return col; } set { col = value; Invalidate(); } }

        protected override void OnClick(EventArgs e)
        {
            using (var d = new ColorDialog { FullOpen = true, Color = col, AnyColor = true })
                if (d.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    col = d.Color; Invalidate();
                    if (ColorChanged != null) ColorChanged(this, EventArgs.Empty);
                }
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; UI.Prep(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Gfx.Chamfer(r, C(7)))
            {
                using (var b = new SolidBrush(hover ? UI.Card2 : UI.Card)) g.FillPath(b, path);
                using (var pen = new Pen(hover ? UI.A : UI.Border)) g.DrawPath(pen, path);
            }
            float s = Height - C(14);
            var sr = new RectangleF(C(7), C(7), s, s);
            using (var path = Gfx.Chamfer4(sr, C(4)))
            {
                using (var pen = new Pen(Gfx.A(col, 0.35f), C(5)) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
                using (var b = new SolidBrush(col)) g.FillPath(b, path);
            }
            using (var b = new SolidBrush(UI.Text))
                g.DrawString(Text, Font, b, new RectangleF(sr.Right + C(9), 0, Width - sr.Right - C(12), Height), UI.Left);
        }
    }

    // =====================================================================
    class ThemePicker : GControl
    {
        readonly Settings cfg;
        int hov = -1;
        public event EventHandler Picked;
        public ThemePicker(Settings cfg) { this.cfg = cfg; }

        RectangleF Card(int i)
        {
            int cols = 4; float gap = C(8);
            float w = (Width - 1 - gap * (cols - 1)) / cols, h = (Height - 1 - gap) / 2;
            return new RectangleF((i % cols) * (w + gap) + 0.5f, (i / cols) * (h + gap) + 0.5f, w, h);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = -1;
            for (int i = 0; i < Theme.All.Length; i++) if (Card(i).Contains(e.Location)) h = i;
            if (h != hov) { hov = h; Invalidate(); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { hov = -1; base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            for (int i = 0; i < Theme.All.Length; i++)
                if (Card(i).Contains(e.Location)) { cfg.Theme = Theme.All[i].Id; Invalidate(); if (Picked != null) Picked(this, EventArgs.Empty); }
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; UI.Prep(g);
            for (int i = 0; i < Theme.All.Length; i++)
            {
                var t = Theme.All[i]; var r = Card(i);
                bool sel = cfg.Theme == t.Id;
                Color a = t.Id == "custom" ? cfg.CustomA : t.A, b2 = t.Id == "custom" ? cfg.CustomB : t.B;
                using (var path = Gfx.Chamfer(r, C(9)))
                {
                    if (sel) using (var pen = new Pen(Gfx.A(a, 0.3f), C(6)) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
                    using (var b = new SolidBrush(i == hov || sel ? UI.Card2 : UI.Card)) g.FillPath(b, path);
                    g.SetClip(path);
                    var strip = new RectangleF(r.X, r.Y, r.Width, r.Height * 0.42f);
                    using (var lb = new LinearGradientBrush(new RectangleF(strip.X - 1, strip.Y, strip.Width + 2, strip.Height), a, b2, 0f))
                    {
                        if (t.Id == "rgb")
                        {
                            var cb = new ColorBlend(6);
                            cb.Colors = new[] { Theme.Hsv(330, .9, 1), Theme.Hsv(30, .9, 1), Theme.Hsv(90, .9, 1), Theme.Hsv(180, .9, 1), Theme.Hsv(240, .9, 1), Theme.Hsv(300, .9, 1) };
                            cb.Positions = new[] { 0f, .2f, .4f, .6f, .8f, 1f };
                            lb.InterpolationColors = cb;
                        }
                        g.FillRectangle(lb, strip);
                    }
                    using (var pen = new Pen(Color.FromArgb(40, 0, 0, 0), C(2)))
                        for (float x = strip.X - strip.Height; x < strip.Right; x += C(9)) g.DrawLine(pen, x, strip.Bottom, x + strip.Height, strip.Top);
                    g.ResetClip();
                    using (var pen = new Pen(sel ? a : (i == hov ? Gfx.A(a, 0.7f) : UI.Border), sel ? C(2) : 1)) g.DrawPath(pen, path);
                }
                var tr = new RectangleF(r.X + C(10), r.Y + r.Height * 0.42f, r.Width - C(14), r.Height * 0.58f);
                using (var b = new SolidBrush(sel ? UI.Text : UI.Dim)) g.DrawString(t.Name, Font, b, tr, UI.Left);
                if (sel)
                    using (var f = new Font(UI.Icons, 8f))
                    using (var b = new SolidBrush(a))
                        g.DrawString("", f, b, new RectangleF(r.Right - C(26), tr.Y, C(22), tr.Height), UI.Center);
            }
        }
    }

    // =====================================================================
    class NavButton : GControl
    {
        public string Glyph; public bool Selected;
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; UI.Prep(g);
            var r = new RectangleF(0, 0, Width, Height);
            if (Selected || hover)
                using (var b = new LinearGradientBrush(r, Gfx.A(UI.A, Selected ? 0.16f : 0.06f), Gfx.A(UI.A, 0f), 0f)) g.FillRectangle(b, r);
            if (Selected)
            {
                using (var b = new SolidBrush(Gfx.A(UI.A, 0.35f))) g.FillRectangle(b, 0, C(6), C(7), Height - C(12));
                using (var b = new SolidBrush(UI.A)) g.FillRectangle(b, 0, C(8), C(3), Height - C(16));
            }
            Color tc = Selected ? UI.Text : (hover ? UI.Text : UI.Dim);
            using (var f = new Font(UI.Icons, 11f))
            using (var b = new SolidBrush(Selected ? UI.A : tc))
                g.DrawString(Glyph, f, b, new RectangleF(C(18), 0, C(26), Height), UI.Center);
            using (var b = new SolidBrush(tc))
                g.DrawString(Text, Font, b, new RectangleF(C(54), 0, Width - C(58), Height), UI.Left);
        }
    }

    // =====================================================================
    //  Canlı önizleme: oyun sahnesi üzerinde gerçek gösterge çizicisi
    // =====================================================================
    class PreviewBox : GControl
    {
        readonly Settings cfg;
        readonly OsdRenderer r;
        readonly Timer timer = new Timer { Interval = 16 };
        readonly Stopwatch sw = Stopwatch.StartNew();
        double lastT, idle;
        int step;
        float lvl = 0.46f; bool mute, mic;
        public int DemoMode = -1; // -1 karışık, 0 ses, 1 mikrofon, 2 medya, 3 klavye, 4 fan, 5 kilit tuşları
        public Func<MediaInfo> MediaSource;
        int kbd = 2, fan = 2;
        MediaInfo sample;

        public PreviewBox(Settings cfg)
        {
            this.cfg = cfg;
            Cursor = Cursors.Default;
            r = new OsdRenderer(cfg, LayeredWindow.Dpi * cfg.SizeFactor);
            timer.Tick += Tick;
            timer.Start();
        }

        public void VolumeStep(int dir) { mute = false; lvl = Math.Max(0, Math.Min(1, lvl + dir * cfg.Step / 100f * 3)); r.ShowVolume(lvl, mute, VolMedia()); idle = 0; }
        public void ToggleMute() { mute = !mute; r.ShowVolume(lvl, mute, VolMedia()); idle = 0; }
        public void ToggleMic() { mic = !mic; r.ShowMic(mic); idle = 0; }
        public void ShowMedia() { r.ShowVolume(lvl, mute, CurrentMedia()); idle = 0; }
        MediaInfo VolMedia() { return cfg.MediaOn ? CurrentMedia() : null; }
        public void KbdStep() { kbd = (kbd + 1) % 4; r.ShowKbd(kbd, 3); idle = 0; }
        public void FanStep() { fan = AsusAcpi.NextPerf(fan); r.ShowFan(fan, "CPU 3400  •  GPU 3100 RPM"); idle = 0; }
        int lockStep;
        public void LockStep() { lockStep++; r.ShowLock((lockStep / 2) % 2, lockStep % 2 == 1); idle = 0; }

        MediaInfo CurrentMedia()
        {
            var m = MediaSource != null ? MediaSource() : null;
            if (m != null) return m;
            if (sample == null)
            {
                sample = new MediaInfo { Title = "Gece Yolculuğu (Synthwave Mix)", Artist = "Nova Band", Source = "Spotify", AppId = "demo", Brand = Color.FromArgb(29, 185, 84), Playing = true };
                var bmp = new Bitmap(128, 128);
                using (var g = Graphics.FromImage(bmp))
                {
                    using (var b = new LinearGradientBrush(new Rectangle(0, 0, 128, 128), Color.FromArgb(255, 0, 140), Color.FromArgb(40, 0, 120), 60f)) g.FillRectangle(b, 0, 0, 128, 128);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var b = new LinearGradientBrush(new Rectangle(34, 20, 60, 60), Color.FromArgb(255, 220, 60), Color.FromArgb(255, 60, 120), 90f)) g.FillEllipse(b, 34, 22, 60, 60);
                    using (var pen = new Pen(Color.FromArgb(120, 0, 255, 255), 2))
                        for (int i = 0; i < 6; i++) g.DrawLine(pen, 0, 84 + i * i * 1.5f, 128, 84 + i * i * 1.5f);
                }
                sample.Art = bmp;
            }
            return sample;
        }

        /// Ayar değişince ilgili modu yeniden gösterir
        public void Poke(int mode)
        {
            if (r.Visible && r.Mode == mode) { r.Poke(); return; }
            switch (mode)
            {
                case 1: r.ShowMic(mic); break;
                case 2: r.ShowVolume(lvl, mute, CurrentMedia()); break;
                case 3: r.ShowKbd(kbd, 3); break;
                case 4: r.ShowFan(fan, "CPU 3400  •  GPU 3100 RPM"); break;
                case 5: LockStep(); break;
                default: r.ShowVolume(lvl, mute, VolMedia()); break;
            }
            idle = 0;
        }

        void Demo()
        {
            int m = DemoMode;
            if (m < 0) m = new[] { 0, 0, 1, 2, 0, 1, 3, 4, 5 }[step % 9];
            switch (m)
            {
                case 1: ToggleMic(); break;
                case 2: ShowMedia(); break;
                case 3: KbdStep(); break;
                case 4: FanStep(); break;
                case 5: LockStep(); break;
                default:
                    int k = step % 3;
                    if (k == 0) VolumeStep(1); else if (k == 1) VolumeStep(-1); else if (mute) ToggleMute(); else VolumeStep(1);
                    break;
            }
            step++;
        }

        void Tick(object s, EventArgs e)
        {
            double now = sw.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(0.05, now - lastT); lastT = now;
            float sc = LayeredWindow.Dpi * cfg.SizeFactor;
            sc = Math.Min(sc, (Height - C(20)) / r.LogicalHeight);
            r.SetScale(sc);
            r.Update(dt);
            if (!r.Visible) { idle += dt; if (idle > 0.5) { Demo(); idle = 0; } }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; UI.Prep(g);
            var rc = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color ca = cfg.ColorA(r.Time);
            using (var path = Gfx.Chamfer(rc, C(14)))
            {
                g.SetClip(path);
                using (var b = new LinearGradientBrush(rc, Color.FromArgb(18, 20, 31), Color.FromArgb(6, 7, 10), 90f)) g.FillRectangle(b, rc);
                float hz = Height * 0.52f, vx = Width / 2f;
                using (var b = new System.Drawing.Drawing2D.PathGradientBrush(new[] { new PointF(vx - Width * 0.6f, hz), new PointF(vx, hz - Height * 0.35f), new PointF(vx + Width * 0.6f, hz), new PointF(vx, hz + Height * 0.35f) }))
                {
                    b.CenterColor = Gfx.A(ca, 0.16f); b.SurroundColors = new[] { Color.Transparent };
                    g.FillRectangle(b, rc);
                }
                using (var pen = new Pen(Gfx.A(ca, 0.13f), 1))
                {
                    for (int i = -12; i <= 12; i++) g.DrawLine(pen, vx + i * C(8), hz, vx + i * C(95), Height);
                    double off = (r.Time * 0.6) % 1.0;
                    for (int i = 0; i < 9; i++)
                    {
                        double u = (i + off) / 9.0, y = hz + (Height - hz) * u * u;
                        g.DrawLine(pen, 0, (float)y, Width, (float)y);
                    }
                    g.DrawLine(pen, 0, hz, Width, hz);
                }
                if (r.Visible)
                {
                    r.Render();
                    float op = r.Opacity;
                    float x = (Width - r.Bmp.Width) / 2f, y = (Height - r.Bmp.Height) / 2f + (cfg.Skin == 4 ? C(6) : C(12)) + r.OffsetY * r.Scale * (cfg.Position == 0 ? 1 : -1);
                    using (var ia = new ImageAttributes())
                    {
                        ia.SetColorMatrix(new ColorMatrix { Matrix33 = op });
                        g.DrawImage(r.Bmp, new Rectangle((int)x, (int)y, r.Bmp.Width, r.Bmp.Height), 0, 0, r.Bmp.Width, r.Bmp.Height, GraphicsUnit.Pixel, ia);
                    }
                }
                g.ResetClip();
                using (var pen = new Pen(UI.Border)) g.DrawPath(pen, path);
            }
            float blink = (float)(0.5 + 0.5 * Math.Sin(r.Time * 5));
            using (var b = new SolidBrush(Gfx.A(Color.FromArgb(255, 59, 92), 0.4f + 0.6f * blink))) g.FillEllipse(b, C(20), C(15), C(7), C(7));
            using (var f = UI.F(8f, true))
            using (var b = new SolidBrush(UI.Dim)) g.DrawString("CANLI ÖNİZLEME", f, b, C(32), C(11));
        }

        protected override void Dispose(bool disposing) { if (disposing) { timer.Dispose(); r.Dispose(); } base.Dispose(disposing); }
    }

    // =====================================================================
    //  Koyu tepsi menüsü
    // =====================================================================
    class DarkColors : ProfessionalColorTable
    {
        public override Color MenuItemSelected { get { return UI.Card2; } }
        public override Color MenuItemBorder { get { return UI.A; } }
        public override Color MenuBorder { get { return UI.Border; } }
        public override Color ToolStripDropDownBackground { get { return UI.Side; } }
        public override Color ImageMarginGradientBegin { get { return UI.Side; } }
        public override Color ImageMarginGradientMiddle { get { return UI.Side; } }
        public override Color ImageMarginGradientEnd { get { return UI.Side; } }
        public override Color SeparatorDark { get { return UI.Border; } }
        public override Color SeparatorLight { get { return UI.Side; } }
        public override Color MenuItemSelectedGradientBegin { get { return UI.Card2; } }
        public override Color MenuItemSelectedGradientEnd { get { return UI.Card2; } }
        public override Color MenuItemPressedGradientBegin { get { return UI.Card2; } }
        public override Color MenuItemPressedGradientEnd { get { return UI.Card2; } }
    }

    class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColors()) { RoundedEdges = false; }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Selected ? UI.A : UI.Text;
            base.OnRenderItemText(e);
        }
    }
}
