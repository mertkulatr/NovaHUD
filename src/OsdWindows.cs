using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace NovaHUD
{
    /// Odak almayan, tıklamaların içinden geçtiği, piksel başına saydamlık destekli pencere
    class LayeredWindow : Form
    {
        public LayeredWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x80000 | 0x80 | 0x8 | 0x08000000 | 0x20; // LAYERED|TOOLWINDOW|TOPMOST|NOACTIVATE|TRANSPARENT
                return cp;
            }
        }

        public static float Dpi
        {
            get { using (var g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f; }
        }

        protected void Topmost() { Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); }

        protected void Push(Bitmap bmp, int x, int y, float opacity)
        {
            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            IntPtr memDc = Native.CreateCompatibleDC(screenDc);
            IntPtr hb = bmp.GetHbitmap(Color.FromArgb(0));
            IntPtr old = Native.SelectObject(memDc, hb);
            try
            {
                var size = new Native.SIZE { cx = bmp.Width, cy = bmp.Height };
                var src = new Native.POINT();
                var dst = new Native.POINT { x = x, y = y };
                var bl = new Native.BLENDFUNCTION { SourceConstantAlpha = (byte)(255 * Gfx.Clamp01(opacity)), AlphaFormat = 1 };
                Native.UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref bl, 2);
            }
            finally
            {
                Native.SelectObject(memDc, old);
                Native.DeleteObject(hb);
                Native.DeleteDC(memDc);
                Native.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }
    }

    // =====================================================================
    //  Ana gösterge
    // =====================================================================
    class Osd : LayeredWindow
    {
        public event Action<int> AppCommand;
        readonly Settings cfg;
        readonly OsdRenderer r;
        readonly Timer timer;
        readonly Stopwatch sw = Stopwatch.StartNew();
        readonly int shellMsg;
        readonly float dpi;
        double lastT;
        int bx, by;

        public Osd(Settings cfg)
        {
            this.cfg = cfg;
            dpi = Dpi;
            r = new OsdRenderer(cfg, dpi * cfg.SizeFactor);
            timer = new Timer { Interval = 15 };
            timer.Tick += Tick;
            shellMsg = Native.RegisterWindowMessage("SHELLHOOK");
            Native.RegisterShellHookWindow(Handle);
        }

        public void ShowVolume(float level, bool muted, MediaInfo media) { bool was = r.Visible; r.ShowVolume(level, muted, media); Go(was); }
        public void ShowMic(bool muted) { bool was = r.Visible; r.ShowMic(muted); Go(was); }
        public void ShowKbd(int lvl, int max) { bool was = r.Visible; r.ShowKbd(lvl, max); Go(was); }
        public void ShowFan(int mode, string sub) { bool was = r.Visible; r.ShowFan(mode, sub); Go(was); }
        public void ShowLock(int key, bool on) { bool was = r.Visible; r.ShowLock(key, on); Go(was); }

        /// Medya butonuna tıklandı: 0 önceki, 1 oynat/duraklat, 2 sonraki
        public event Action<int> MediaButton;
        int px, py;           // pencerenin ekrandaki son konumu
        bool clickable;

        PointF ToLogical(int sx, int sy) { return new PointF((sx - px) / r.Scale, (sy - py) / r.Scale); }

        /// Fareyi izler: gösterge üzerindeyse açık kalır; medya butonları görünürken tıklanabilir olur
        void TrackMouse()
        {
            var c = Cursor.Position;
            var lp = ToLogical(c.X, c.Y);
            bool inside = r.Visible && cfg.HoverKeep && r.InPanel(lp);
            r.Hover = inside; r.Mouse = lp;
            bool want = inside && cfg.MediaButtons && r.MediaButtonsActive;
            if (want != clickable)
            {
                clickable = want;
                int ex = Native.GetWindowLong(Handle, -20);
                Native.SetWindowLong(Handle, -20, want ? ex & ~0x20 : ex | 0x20);   // WS_EX_TRANSPARENT
            }
            Cursor = want && r.HitButton(lp) >= 0 ? Cursors.Hand : Cursors.Default;
        }

        void Go(bool wasVisible)
        {
            if (!wasVisible)
            {
                r.SetScale(dpi * cfg.SizeFactor);
                Place();
                lastT = sw.Elapsed.TotalSeconds;
                r.Render(); Frame();
                Show();
                timer.Start();
            }
            Topmost();
        }

        void Place()
        {
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            int W = r.Bmp.Width, H = r.Bmp.Height, m = (int)(20 * dpi);
            switch (cfg.Position)
            {
                case 1: bx = wa.Left + (wa.Width - W) / 2; by = wa.Top + m; break;
                case 2: bx = wa.Right - W - m; by = wa.Top + m; break;
                case 3: bx = wa.Left + m; by = wa.Top + m; break;
                default: bx = wa.Left + (wa.Width - W) / 2; by = wa.Bottom - H - (int)(44 * dpi); break;
            }
        }

        void Frame()
        {
            int off = (int)(r.OffsetY * r.Scale) * (cfg.Position == 0 ? 1 : -1);
            px = bx; py = by + off;
            Push(r.Bmp, px, py, r.Opacity);
        }

        void Tick(object s, EventArgs e)
        {
            double now = sw.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(0.05, now - lastT); lastT = now;
            TrackMouse();
            r.Update(dt);
            if (!r.Visible) { r.Hover = false; TrackMouse(); timer.Stop(); Hide(); return; }
            int w = r.Bmp.Width, h = r.Bmp.Height;
            r.Render();
            if (r.Bmp.Width != w || r.Bmp.Height != h) Place();   // boyut değişti (medya satırı, macOS kare)
            Frame();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; }   // WM_MOUSEACTIVATE → MA_NOACTIVATE
            if (m.Msg == 0x201 && clickable)                              // WM_LBUTTONDOWN
            {
                long lp = m.LParam.ToInt64();
                int i = r.HitButton(ToLogical(px + (short)(lp & 0xFFFF), py + (short)((lp >> 16) & 0xFFFF)));
                if (i >= 0) { r.Press(i); if (MediaButton != null) MediaButton(i); }
                return;
            }
            if (shellMsg != 0 && m.Msg == shellMsg && m.WParam.ToInt64() == 12 /*HSHELL_APPCOMMAND*/)
            {
                int cmd = (int)((m.LParam.ToInt64() >> 16) & 0x0FFF);
                if (AppCommand != null) AppCommand(cmd);
            }
            base.WndProc(ref m);
        }

        protected override void Dispose(bool disposing)
        {
            try { Native.DeregisterShellHookWindow(Handle); } catch { }
            if (disposing) { timer.Dispose(); r.Dispose(); }
            base.Dispose(disposing);
        }
    }

    // =====================================================================
    //  Mikrofon kapalıyken köşede duran küçük rozet
    // =====================================================================
    class MicBadge : LayeredWindow
    {
        const float L = 60;
        readonly Settings cfg;
        readonly Timer timer;
        readonly Stopwatch sw = Stopwatch.StartNew();
        readonly float dpi;
        Bitmap bmp;
        bool muted, want;
        float a;
        double t, lastT;
        int bx, by;

        public MicBadge(Settings cfg)
        {
            this.cfg = cfg;
            dpi = Dpi;
            bmp = new Bitmap((int)(L * dpi), (int)(L * dpi), PixelFormat.Format32bppArgb);
            timer = new Timer { Interval = 33 };
            timer.Tick += Tick;
        }

        public void SetMuted(bool isMuted)
        {
            muted = isMuted;
            Refresh2();
        }

        /// Ayar değiştiğinde ya da durum değiştiğinde görünürlüğü yeniden hesaplar
        public void Refresh2()
        {
            want = muted && cfg.MicBadge;
            if (want || a > 0)
            {
                Place();
                if (!Visible) { lastT = sw.Elapsed.TotalSeconds; Render(); Push(bmp, bx, by, a); Show(); }
                Topmost();
                timer.Start();
            }
        }

        void Place()
        {
            var wa = Screen.PrimaryScreen.WorkingArea;
            int S = bmp.Width, m = (int)(10 * dpi);
            bool right = cfg.BadgeCorner == 0 || cfg.BadgeCorner == 2, bottom = cfg.BadgeCorner >= 2;
            bx = right ? wa.Right - S - m : wa.Left + m;
            by = bottom ? wa.Bottom - S - m : wa.Top + m;
        }

        void Tick(object s, EventArgs e)
        {
            double now = sw.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(0.1, now - lastT); lastT = now; t += dt;
            a = Gfx.Approach(a, want ? 1 : 0, dt / 0.25f);
            if (!want && a <= 0) { timer.Stop(); Hide(); return; }
            Render();
            Push(bmp, bx, by, a);
        }

        void Render()
        {
            Color col = cfg.MicOffColor;
            float p = 0.55f + 0.45f * (float)Math.Sin(t * 3);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(dpi, dpi);
                var r = new RectangleF(13, 13, L - 26, L - 26);
                using (var path = cfg.Shape == 1 ? Ell(r) : Gfx.Chamfer4(r, 7))
                {
                    if (cfg.Glow)
                    {
                        float[] w = { 14, 9, 5 }, al = { 0.06f, 0.1f, 0.18f };
                        for (int i = 0; i < w.Length; i++)
                            using (var pen = new Pen(Gfx.A(col, al[i] * (0.5f + 0.5f * p)), w[i]) { LineJoin = LineJoin.Round })
                                g.DrawPath(pen, path);
                    }
                    using (var b = new LinearGradientBrush(r, Color.FromArgb(235, 28, 20, 26), Color.FromArgb(235, 12, 10, 14), 90f)) g.FillPath(b, path);
                    using (var b = new SolidBrush(Gfx.A(col, 0.15f + 0.1f * p))) g.FillPath(b, path);
                    using (var pen = new Pen(Gfx.A(col, 0.6f + 0.4f * p), 1.5f)) g.DrawPath(pen, path);
                }
                OsdRenderer.MicGlyph(g, L / 2, L / 2, 0.78f, 1, 1, col, Color.White, Color.FromArgb(24, 16, 20));
            }
        }

        static GraphicsPath Ell(RectangleF r) { var p = new GraphicsPath(); p.AddEllipse(r); return p; }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { timer.Dispose(); bmp.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
