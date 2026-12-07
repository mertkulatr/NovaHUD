// TufKeys - ASUS TUF A15 ses / mikrofon tuşları için animasyonlu gösterge
// Derleme: csc /codepage:65001 /target:winexe /r:System.Windows.Forms.dll /r:System.Drawing.dll TufKeys.cs
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TufKeys
{
    // =====================================================================
    //  Windows Core Audio (COM)
    // =====================================================================
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumeratorCom { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int Item(int index, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int GetChannelCount(out uint count);
        [PreserveSig] int SetMasterVolumeLevel(float levelDB, ref Guid ctx);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid ctx);
        [PreserveSig] int GetMasterVolumeLevel(out float levelDB);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint ch, float levelDB, ref Guid ctx);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint ch, float level, ref Guid ctx);
        [PreserveSig] int GetChannelVolumeLevel(uint ch, out float levelDB);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint ch, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    static class Audio
    {
        const int eRender = 0, eCapture = 1, eConsole = 0, DEVICE_STATE_ACTIVE = 1, CLSCTX_ALL = 23;
        static Guid IID_EPV = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
        static Guid Ctx = Guid.Empty;
        static IMMDeviceEnumerator en;

        static IMMDeviceEnumerator Enum
        {
            get { if (en == null) en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom(); return en; }
        }

        static void Rel(object o) { if (o != null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o); }

        static IAudioEndpointVolume Activate(IMMDevice dev)
        {
            object o; Guid iid = IID_EPV;
            if (dev.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out o) != 0) return null;
            return o as IAudioEndpointVolume;
        }

        static IAudioEndpointVolume Default(int flow)
        {
            IMMDevice dev;
            if (Enum.GetDefaultAudioEndpoint(flow, eConsole, out dev) != 0 || dev == null) return null;
            try { return Activate(dev); } finally { Rel(dev); }
        }

        public static bool GetSpeaker(out float level, out bool mute)
        {
            level = 0; mute = false;
            try
            {
                var v = Default(eRender); if (v == null) return false;
                try { v.GetMasterVolumeLevelScalar(out level); v.GetMute(out mute); return true; }
                finally { Rel(v); }
            }
            catch { en = null; return false; }
        }

        public static void SetSpeaker(float level, bool? mute)
        {
            try
            {
                var v = Default(eRender); if (v == null) return;
                try
                {
                    v.SetMasterVolumeLevelScalar(Math.Max(0f, Math.Min(1f, level)), ref Ctx);
                    if (mute.HasValue) v.SetMute(mute.Value, ref Ctx);
                }
                finally { Rel(v); }
            }
            catch { en = null; }
        }

        public static void SetSpeakerMute(bool mute)
        {
            try
            {
                var v = Default(eRender); if (v == null) return;
                try { v.SetMute(mute, ref Ctx); } finally { Rel(v); }
            }
            catch { en = null; }
        }

        /// -1: mikrofon yok, 0: açık, 1: kapalı
        public static int GetMic()
        {
            try
            {
                var v = Default(eCapture); if (v == null) return -1;
                try { bool m; if (v.GetMute(out m) != 0) return -1; return m ? 1 : 0; }
                finally { Rel(v); }
            }
            catch { en = null; return -1; }
        }

        /// Tüm aktif mikrofonları aynı duruma getirir.
        public static void SetMic(bool mute)
        {
            try
            {
                IMMDeviceCollection col;
                if (Enum.EnumAudioEndpoints(eCapture, DEVICE_STATE_ACTIVE, out col) != 0 || col == null) return;
                try
                {
                    int n; col.GetCount(out n);
                    for (int i = 0; i < n; i++)
                    {
                        IMMDevice d; if (col.Item(i, out d) != 0 || d == null) continue;
                        try
                        {
                            var v = Activate(d);
                            if (v != null) { try { v.SetMute(mute, ref Ctx); } finally { Rel(v); } }
                        }
                        finally { Rel(d); }
                    }
                }
                finally { Rel(col); }
            }
            catch { en = null; }
        }
    }

    // =====================================================================
    //  Win32
    // =====================================================================
    static class Native
    {
        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int id, LowLevelKeyboardProc fn, IntPtr hMod, uint tid);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern bool RegisterShellHookWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool DeregisterShellHookWindow(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int RegisterWindowMessage(string s);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
        [DllImport("user32.dll")]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
            IntPtr hdcSrc, ref POINT pprSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
    }

    // =====================================================================
    //  Ayarlar
    // =====================================================================
    class Settings
    {
        public int MicVk = 0, MicMods = 0, Step = 2, Position = 0;
        public bool AppCommand = true;

        static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TufKeys"); } }
        static string FilePath { get { return Path.Combine(Dir, "ayarlar.ini"); } }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('='); if (i < 0) continue;
                    string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                    int n; int.TryParse(v, out n);
                    if (k == "MicVk") s.MicVk = n;
                    else if (k == "MicMods") s.MicMods = n;
                    else if (k == "Step") s.Step = Math.Max(1, Math.Min(10, n));
                    else if (k == "Position") s.Position = n;
                    else if (k == "AppCommand") s.AppCommand = n != 0;
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllLines(FilePath, new[] {
                    "MicVk=" + MicVk, "MicMods=" + MicMods, "Step=" + Step,
                    "Position=" + Position, "AppCommand=" + (AppCommand ? 1 : 0) });
            }
            catch { }
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public static bool AutoStart
        {
            get
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && k.GetValue("TufKeys") != null;
            }
            set
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    if (value) k.SetValue("TufKeys", "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue("TufKeys", false);
                }
            }
        }

        public static string KeyName(int vk, int mods)
        {
            if (vk == 0) return "Yok";
            var sb = new StringBuilder();
            if ((mods & 1) != 0) sb.Append("Ctrl+");
            if ((mods & 2) != 0) sb.Append("Alt+");
            if ((mods & 4) != 0) sb.Append("Shift+");
            if ((mods & 8) != 0) sb.Append("Win+");
            sb.Append(((Keys)vk).ToString());
            sb.AppendFormat("  (VK 0x{0:X2})", vk);
            return sb.ToString();
        }
    }

    // =====================================================================
    //  Animasyonlu ekran göstergesi (OSD)
    // =====================================================================
    class Osd : Form
    {
        const float LW = 320, LH = 84;
        static readonly Color Amber1 = Color.FromArgb(255, 214, 10), Amber2 = Color.FromArgb(255, 122, 0);
        static readonly Color Red = Color.FromArgb(240, 68, 56), Green = Color.FromArgb(48, 209, 120);

        public event Action<int> AppCommand;
        public int Position;
        readonly float S; readonly int W, H;
        readonly Bitmap bmp;
        readonly System.Windows.Forms.Timer timer;
        readonly Stopwatch sw = Stopwatch.StartNew();
        readonly Font fBig, fSmall, fPct, fBadge;
        readonly int shellMsg;

        int mode;                       // 0: ses, 1: mikrofon
        float target, shown = -1, muteA, micA, pulse = 1, shake = 1, bump, modeFade = 1, textA = 1, appear;
        bool volMuted, micMuted, visibleNow, hiding;
        double lastT, lastShow;
        int baseX, baseY;

        public Osd()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            using (var g = CreateGraphics()) S = g.DpiX / 96f;
            W = (int)(LW * S); H = (int)(LH * S);
            Size = new Size(W, H);
            bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
            fBig = new Font("Segoe UI Semibold", 15, GraphicsUnit.Pixel);
            fSmall = new Font("Segoe UI", 12, GraphicsUnit.Pixel);
            fPct = new Font("Segoe UI Semibold", 16, GraphicsUnit.Pixel);
            fBadge = new Font("Segoe UI", 11, FontStyle.Bold, GraphicsUnit.Pixel);
            timer = new System.Windows.Forms.Timer { Interval = 15 };
            timer.Tick += Tick;
            shellMsg = Native.RegisterWindowMessage("SHELLHOOK");
            Native.RegisterShellHookWindow(Handle);
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                // LAYERED | TOOLWINDOW | TOPMOST | NOACTIVATE | TRANSPARENT (tıklamalar içinden geçer)
                cp.ExStyle |= 0x80000 | 0x80 | 0x8 | 0x08000000 | 0x20;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == shellMsg && shellMsg != 0 && m.WParam.ToInt64() == 12 /*HSHELL_APPCOMMAND*/)
            {
                int cmd = (int)((m.LParam.ToInt64() >> 16) & 0x0FFF);
                if (AppCommand != null) AppCommand(cmd);
            }
            base.WndProc(ref m);
        }

        protected override void Dispose(bool disposing)
        {
            try { Native.DeregisterShellHookWindow(Handle); } catch { }
            base.Dispose(disposing);
        }

        // ---------- Dış API ----------
        public void ShowVolume(float level, bool muted)
        {
            if (visibleNow && mode != 0) modeFade = 0;
            mode = 0;
            if (shown < 0) shown = level;
            target = level; volMuted = muted; bump = 1;
            if (!visibleNow) muteA = muted ? 1 : 0;
            Present();
        }

        public void ShowMic(bool muted)
        {
            if (visibleNow && mode != 1) modeFade = 0;
            bool changed = !visibleNow || mode != 1 || muted != micMuted;
            if (!visibleNow || mode != 1) micA = muted ? 0 : 1;   // ters durumdan başla, animasyon görünsün
            mode = 1;
            if (changed) { if (muted) shake = 0; else pulse = 0; textA = 0; }
            micMuted = muted; bump = 1;
            Present();
        }

        void Present()
        {
            double now = sw.Elapsed.TotalSeconds;
            lastShow = now; hiding = false;
            if (!visibleNow)
            {
                var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
                baseX = wa.Left + (wa.Width - W) / 2;
                baseY = Position == 1 ? wa.Top + (int)(36 * S) : wa.Bottom - H - (int)(56 * S);
                appear = 0; lastT = now; visibleNow = true;
                Render();
                Show();
                timer.Start();
            }
            Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); // TOPMOST, NOSIZE|NOMOVE|NOACTIVATE
        }

        static float Approach(float v, float t, float d) { return v < t ? Math.Min(t, v + d) : Math.Max(t, v - d); }
        static float Clamp01(float v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
        static float EaseOut(float t) { t = 1 - t; return 1 - t * t * t; }
        static float EaseOutBack(float t) { const float c1 = 1.70158f, c3 = c1 + 1; float x = t - 1; return 1 + c3 * x * x * x + c1 * x * x; }

        void Tick(object s, EventArgs e)
        {
            double now = sw.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(0.05, now - lastT); lastT = now;
            if (!hiding && now - lastShow > 1.6) hiding = true;
            appear = hiding ? Math.Max(0, appear - dt / 0.28f) : Math.Min(1, appear + dt / 0.22f);
            shown += (target - shown) * (1 - (float)Math.Exp(-dt * 16));
            muteA = Approach(muteA, volMuted ? 1 : 0, dt / 0.22f);
            micA = Approach(micA, micMuted ? 1 : 0, dt / 0.25f);
            pulse = Math.Min(1, pulse + dt / 0.75f);
            shake = Math.Min(1, shake + dt / 0.45f);
            bump = Math.Max(0, bump - dt / 0.3f);
            modeFade = Math.Min(1, modeFade + dt / 0.2f);
            textA = Math.Min(1, textA + dt / 0.25f);
            if (hiding && appear <= 0)
            {
                timer.Stop(); visibleNow = false; Hide(); return;
            }
            Render();
        }

        // ---------- Çizim ----------
        static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath(); float d = rad * 2;
            if (d > r.Height) d = r.Height; if (d > r.Width) d = r.Width;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }

        static Color A(Color c, float a) { return Color.FromArgb((int)(Clamp01(a) * 255), c.R, c.G, c.B); }
        static Color Lerp(Color x, Color y, float t)
        {
            t = Clamp01(t);
            return Color.FromArgb((int)(x.A + (y.A - x.A) * t), (int)(x.R + (y.R - x.R) * t),
                                  (int)(x.G + (y.G - x.G) * t), (int)(x.B + (y.B - x.B) * t));
        }

        void Render()
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.ScaleTransform(S, S);

                float ea = hiding ? EaseOut(appear) : EaseOutBack(appear);
                float sc = 0.88f + 0.12f * ea;
                g.TranslateTransform(LW / 2, LH / 2); g.ScaleTransform(sc, sc); g.TranslateTransform(-LW / 2, -LH / 2);
                if (mode == 1 && shake < 1)
                    g.TranslateTransform((float)Math.Sin(shake * 38) * 6 * (1 - shake), 0);

                var panel = new RectangleF(12, 12, LW - 24, LH - 24);
                for (int i = 8; i >= 1; i--)
                {
                    var sr = panel; sr.Inflate(i, i); sr.Offset(0, 2);
                    using (var p = Round(sr, sr.Height / 2)) using (var b = new SolidBrush(Color.FromArgb(9, 0, 0, 0))) g.FillPath(b, p);
                }
                using (var p = Round(panel, panel.Height / 2))
                {
                    using (var b = new LinearGradientBrush(panel, Color.FromArgb(242, 38, 38, 46), Color.FromArgb(242, 20, 20, 25), 90f))
                        g.FillPath(b, p);
                    Color edge = mode == 0 ? Lerp(Amber1, Red, muteA) : Lerp(Green, Red, micA);
                    using (var pen = new Pen(A(edge, 0.35f * modeFade), 1.2f)) g.DrawPath(pen, p);
                }

                float cf = modeFade;
                if (mode == 0) DrawVolume(g, cf); else DrawMic(g, cf);
            }
            Push();
        }

        void DrawVolume(Graphics g, float cf)
        {
            float cx = 44, cy = LH / 2;
            Color iconCol = Lerp(Amber2, Red, muteA);
            float r = 20 * (1 + 0.12f * bump);
            using (var b = new SolidBrush(A(iconCol, 0.28f * cf))) g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2);

            float lvl = Clamp01(shown);
            // hoparlör gövdesi
            var body = new[] {
                new PointF(cx - 11, cy - 4), new PointF(cx - 6, cy - 4), new PointF(cx, cy - 9.5f),
                new PointF(cx, cy + 9.5f), new PointF(cx - 6, cy + 4), new PointF(cx - 11, cy + 4) };
            using (var b = new SolidBrush(A(Color.White, cf))) g.FillPolygon(b, body);
            // ses dalgaları
            float[] th = { 0f, 0.34f, 0.67f };
            for (int i = 0; i < 3; i++)
            {
                float vis = (lvl > 0.001f ? Clamp01((lvl - th[i]) * 10 + (i == 0 ? 0.4f : 0)) : 0) * (1 - muteA);
                if (vis <= 0.01f) continue;
                float rr = 4.5f + i * 4.2f + (1 - vis) * -2;
                using (var pen = new Pen(A(Color.White, vis * cf), 2.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawArc(pen, cx - 1 - rr, cy - rr, rr * 2, rr * 2, -48, 96);
            }
            // susturma çarpısı (çizgiler büyüyerek gelir)
            if (muteA > 0.01f)
            {
                float mx = cx + 8, s = 4.6f;
                float p1 = Clamp01(muteA * 2), p2 = Clamp01(muteA * 2 - 1);
                using (var pen = new Pen(A(Red, cf), 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    if (p1 > 0) g.DrawLine(pen, mx - s, cy - s, mx - s + 2 * s * p1, cy - s + 2 * s * p1);
                    if (p2 > 0) g.DrawLine(pen, mx + s, cy - s, mx + s - 2 * s * p2, cy - s + 2 * s * p2);
                }
            }

            // çubuk
            float x0 = 78, x1 = 244, bh = 6;
            var track = new RectangleF(x0, cy - bh / 2, x1 - x0, bh);
            using (var p = Round(track, bh / 2)) using (var b = new SolidBrush(Color.FromArgb((int)(45 * cf), 255, 255, 255))) g.FillPath(b, p);
            float fw = (x1 - x0) * lvl;
            if (fw > 0.5f)
            {
                var fill = new RectangleF(x0, cy - bh / 2, Math.Max(bh, fw), bh);
                Color c1 = Lerp(Amber1, Color.FromArgb(120, 120, 128), muteA), c2 = Lerp(Amber2, Color.FromArgb(90, 90, 98), muteA);
                using (var p = Round(fill, bh / 2))
                using (var b = new LinearGradientBrush(new RectangleF(x0 - 1, 0, x1 - x0 + 2, 10), A(c1, cf), A(c2, cf), 0f))
                    g.FillPath(b, p);
                // parıltı
                using (var p = Round(new RectangleF(x0 + fw - 4, cy - 6, 8, 12), 4))
                using (var b = new SolidBrush(A(c2, 0.18f * cf))) g.FillPath(b, p);
            }
            float kr = 7 * (1 + 0.3f * bump), kx = x0 + fw;
            using (var b = new SolidBrush(A(Lerp(Amber1, Red, muteA), 0.25f * cf * (0.5f + bump)))) g.FillEllipse(b, kx - kr - 4, cy - kr - 4, (kr + 4) * 2, (kr + 4) * 2);
            using (var b = new SolidBrush(A(Color.White, cf))) g.FillEllipse(b, kx - kr, cy - kr, kr * 2, kr * 2);

            // yüzde
            string txt = muteA > 0.5f ? "Sessiz" : "%" + (int)Math.Round(lvl * 100);
            using (var sf = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            using (var b = new SolidBrush(A(Lerp(Color.White, Red, muteA), cf)))
                g.DrawString(txt, muteA > 0.5f ? fBig : fPct, b, new RectangleF(248, cy - 14, 52, 28), sf);
        }

        void DrawMic(Graphics g, float cf)
        {
            float cx = 44, cy = LH / 2;
            Color col = Lerp(Green, Red, micA);

            if (pulse < 1 && !micMuted)
            {
                float pr = 20 + 18 * EaseOut(pulse);
                using (var pen = new Pen(A(Green, (1 - pulse) * 0.8f * cf), 2.2f)) g.DrawEllipse(pen, cx - pr, cy - pr, pr * 2, pr * 2);
            }
            float r = 20 * (1 + 0.12f * bump);
            using (var b = new SolidBrush(A(col, 0.30f * cf))) g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2);

            // mikrofon simgesi
            using (var p = Round(new RectangleF(cx - 4.5f, cy - 11.5f, 9, 15), 4.5f))
            using (var b = new SolidBrush(A(Color.White, cf))) g.FillPath(b, p);
            using (var pen = new Pen(A(Color.White, cf), 2.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawArc(pen, cx - 8.5f, cy - 9, 17, 16, 0, 180);
                g.DrawLine(pen, cx, cy + 7, cx, cy + 11);
                g.DrawLine(pen, cx - 4.5f, cy + 11, cx + 4.5f, cy + 11);
            }
            // çapraz çizgi
            if (micA > 0.01f)
            {
                float l = 22 * EaseOut(micA);
                using (var pen = new Pen(Color.FromArgb((int)(255 * cf), 30, 30, 36), 5.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLine(pen, cx - 11, cy - 11, cx - 11 + l, cy - 11 + l);
                using (var pen = new Pen(A(Red, cf), 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLine(pen, cx - 11, cy - 11, cx - 11 + l, cy - 11 + l);
            }

            // metinler (kayarak gelir)
            float ta = EaseOut(textA), ty = (1 - ta) * 8;
            using (var b = new SolidBrush(A(Color.White, cf * ta)))
                g.DrawString(micMuted ? "Mikrofon kapalı" : "Mikrofon açık", fBig, b, 76, 22 + ty);
            using (var b = new SolidBrush(A(Color.FromArgb(165, 165, 175), cf * ta)))
                g.DrawString(micMuted ? "Sesiniz iletilmiyor" : "Sesiniz iletiliyor", fSmall, b, 77, 43 + ty);

            // rozet
            var badge = new RectangleF(236, cy - 11, 60, 22);
            using (var p = Round(badge, 11)) using (var b = new SolidBrush(A(col, 0.9f * cf))) g.FillPath(b, p);
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var b = new SolidBrush(A(Color.White, cf)))
                g.DrawString(micMuted ? "KAPALI" : "AÇIK", fBadge, b, badge, sf);
        }

        void Push()
        {
            float ea = hiding ? EaseOut(appear) : EaseOut(Clamp01(appear * 1.2f));
            int yOff = (int)((1 - ea) * 22 * S) * (Position == 1 ? -1 : 1);
            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            IntPtr memDc = Native.CreateCompatibleDC(screenDc);
            IntPtr hb = bmp.GetHbitmap(Color.FromArgb(0));
            IntPtr old = Native.SelectObject(memDc, hb);
            try
            {
                var size = new Native.SIZE { cx = W, cy = H };
                var src = new Native.POINT();
                var dst = new Native.POINT { x = baseX, y = baseY + yOff };
                var bl = new Native.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = (byte)(255 * Clamp01(appear * 1.4f)), AlphaFormat = 1 };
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
    //  Ayarlar penceresi
    // =====================================================================
    class SettingsForm : Form
    {
        readonly App app;
        readonly Label micLbl;
        readonly Button learnBtn;
        readonly ListBox log;

        public SettingsForm(App app)
        {
            this.app = app;
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "TufKeys - Ayarlar";
            Font = new Font("Segoe UI", 9f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(470, 500);
            Icon = app.TrayIcon;

            Controls.Add(new Label { Text = "Mikrofon tuşu", Font = new Font("Segoe UI", 10f, FontStyle.Bold), Location = new Point(16, 12), AutoSize = true });
            micLbl = new Label { Location = new Point(16, 38), Size = new Size(440, 20) };
            Controls.Add(micLbl);

            learnBtn = new Button { Text = "Tuşu öğren", Location = new Point(16, 62), Size = new Size(130, 30) };
            learnBtn.Click += delegate { app.StartLearning(); micLbl.Text = "Şimdi mikrofon tuşuna basın...  (Esc = iptal)"; micLbl.ForeColor = Color.DarkOrange; };
            Controls.Add(learnBtn);

            var clearBtn = new Button { Text = "Temizle", Location = new Point(154, 62), Size = new Size(90, 30) };
            clearBtn.Click += delegate { app.Cfg.MicVk = 0; app.Cfg.MicMods = 0; app.Cfg.Save(); RefreshMic(); };
            Controls.Add(clearBtn);

            var testMic = new Button { Text = "Mikrofonu aç / kapat", Location = new Point(252, 62), Size = new Size(160, 30) };
            testMic.Click += delegate { app.ToggleMic(); };
            Controls.Add(testMic);

            Controls.Add(new Label
            {
                Location = new Point(16, 100), Size = new Size(440, 66), ForeColor = Color.DimGray,
                Text = "Mikrofon tuşu zaten mikrofonu kapatıp açıyorsa (ASUS sürücüsü) tuş atamanıza gerek yok: " +
                       "uygulama mikrofon durumu her değiştiğinde animasyonu gösterir. Tuş hiçbir şey yapmıyorsa " +
                       "'Tuşu öğren'e basıp mikrofon tuşuna basın. Hangi kodun geldiğini aşağıdaki tuş testinde görebilirsiniz."
            });

            var appCmd = new CheckBox { Text = "Mikrofon sinyalini (APPCOMMAND) dinle", Location = new Point(16, 170), AutoSize = true, Checked = app.Cfg.AppCommand };
            appCmd.CheckedChanged += delegate { app.Cfg.AppCommand = appCmd.Checked; app.Cfg.Save(); };
            Controls.Add(appCmd);

            Controls.Add(new Label { Text = "Ses adımı (%)", Location = new Point(16, 204), AutoSize = true });
            var step = new NumericUpDown { Minimum = 1, Maximum = 10, Value = app.Cfg.Step, Location = new Point(150, 201), Width = 60 };
            step.ValueChanged += delegate { app.Cfg.Step = (int)step.Value; app.Cfg.Save(); };
            Controls.Add(step);

            Controls.Add(new Label { Text = "Gösterge konumu", Location = new Point(16, 236), AutoSize = true });
            var pos = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(150, 233), Width = 150 };
            pos.Items.AddRange(new object[] { "Alt orta", "Üst orta" });
            pos.SelectedIndex = app.Cfg.Position == 1 ? 1 : 0;
            pos.SelectedIndexChanged += delegate { app.Cfg.Position = pos.SelectedIndex; app.Cfg.Save(); app.ApplyPosition(); app.PreviewVolume(); };
            Controls.Add(pos);

            var auto = new CheckBox { Text = "Windows ile başlat", Location = new Point(16, 266), AutoSize = true, Checked = Settings.AutoStart };
            auto.CheckedChanged += delegate { try { Settings.AutoStart = auto.Checked; } catch { } };
            Controls.Add(auto);

            Controls.Add(new Label { Text = "Tuş testi (bu pencere açıkken son basılan tuşlar):", Location = new Point(16, 298), AutoSize = true });
            log = new ListBox { Location = new Point(16, 320), Size = new Size(440, 124), Font = new Font("Consolas", 9f), IntegralHeight = false };
            Controls.Add(log);

            var close = new Button { Text = "Kapat", Location = new Point(356, 456), Size = new Size(100, 30) };
            close.Click += delegate { Close(); };
            Controls.Add(close);
            AcceptButton = close;

            app.Learned += OnLearned;
            app.KeyLogged += OnKey;
            RefreshMic();
            ResumeLayout(false);
        }

        void RefreshMic()
        {
            micLbl.ForeColor = SystemColors.ControlText;
            micLbl.Text = "Atanan tuş: " + Settings.KeyName(app.Cfg.MicVk, app.Cfg.MicMods);
        }

        void OnLearned(int vk, int mods) { RefreshMic(); }

        void OnKey(string s)
        {
            log.Items.Insert(0, s);
            while (log.Items.Count > 40) log.Items.RemoveAt(log.Items.Count - 1);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            app.Learned -= OnLearned;
            app.KeyLogged -= OnKey;
            app.CancelLearning();
            base.OnFormClosed(e);
        }
    }

    // =====================================================================
    //  Uygulama
    // =====================================================================
    class App : ApplicationContext
    {
        const int WH_KEYBOARD_LL = 13, WM_KEYDOWN = 0x100, WM_KEYUP = 0x101, WM_SYSKEYDOWN = 0x104, WM_SYSKEYUP = 0x105;
        const int VK_VOLUME_MUTE = 0xAD, VK_VOLUME_DOWN = 0xAE, VK_VOLUME_UP = 0xAF;
        const int APPCOMMAND_MICROPHONE_VOLUME_MUTE = 24, APPCOMMAND_MIC_ON_OFF_TOGGLE = 44;

        public readonly Settings Cfg;
        public Icon TrayIcon;
        public event Action<int, int> Learned;
        public event Action<string> KeyLogged;

        readonly Osd osd;
        readonly NotifyIcon tray;
        readonly Native.LowLevelKeyboardProc proc;
        readonly IntPtr hook;
        readonly System.Windows.Forms.Timer poll;
        SettingsForm settingsForm;
        bool learning, micKeyHeld;
        int lastMic = -2;
        DateTime lastAppCmd = DateTime.MinValue;
        readonly Stopwatch sinceStart = Stopwatch.StartNew();
        int lastVolDir; double lastVolMs = -1000, lastAsusMicMs = -1000;
        System.Management.ManagementEventWatcher asusWatcher;
        static string LogPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TufKeys", "log.txt"); } }

        void Log(string s)
        {
            string line = DateTime.Now.ToString("HH:mm:ss.fff") + "  " + s;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
                var fi = new FileInfo(LogPath);
                if (fi.Exists && fi.Length > 200000) fi.Delete();
                File.AppendAllText(LogPath, line + "\r\n");
            }
            catch { }
            if (KeyLogged != null) KeyLogged(line);
        }

        // ASUS ATK WMI olayları (mikrofon tuşu buradan gelir: EventID 0x7C)
        void StartAsusWatcher()
        {
            try
            {
                asusWatcher = new System.Management.ManagementEventWatcher(
                    new System.Management.ManagementScope(@"root\wmi"),
                    new System.Management.WqlEventQuery("SELECT * FROM AsusAtkWmiEvent"));
                asusWatcher.EventArrived += (s, e) =>
                {
                    int id = -1;
                    try { id = Convert.ToInt32(e.NewEvent["EventID"]); } catch { }
                    osd.BeginInvoke(new Action(() => OnAsusEvent(id)));
                };
                asusWatcher.Start();
                Log("ASUS WMI dinleyici başladı");
            }
            catch (Exception ex) { Log("ASUS WMI dinleyici başlatılamadı: " + ex.Message); }
        }

        void OnAsusEvent(int id)
        {
            Log(string.Format("ASUS olayı: 0x{0:X2} ({0})", id));
            if (id != 0x7C) return;
            double nowMs = sinceStart.Elapsed.TotalMilliseconds;
            if (nowMs - lastAsusMicMs < 250) return;
            lastAsusMicMs = nowMs;
            // ASUS yazılımı mikrofonu kendisi değiştirirse ikinci kez değiştirmeyelim
            int before = Audio.GetMic();
            var t = new System.Windows.Forms.Timer { Interval = 350 };
            t.Tick += delegate
            {
                t.Stop(); t.Dispose();
                int after = Audio.GetMic();
                if (after == before) ToggleMic();
                else Log("Mikrofonu ASUS yazılımı değiştirdi");
            };
            t.Start();
        }

        public App()
        {
            Cfg = Settings.Load();
            osd = new Osd();
            osd.Position = Cfg.Position;
            osd.AppCommand += OnAppCommand;

            TrayIcon = MakeIcon();
            var menu = new ContextMenuStrip();
            menu.Items.Add("Ayarlar...", null, delegate { OpenSettings(); });
            menu.Items.Add("Mikrofonu aç / kapat", null, delegate { ToggleMic(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Çıkış", null, delegate { ExitThread(); });
            tray = new NotifyIcon { Icon = TrayIcon, Text = "TufKeys - ses ve mikrofon tuşları", Visible = true, ContextMenuStrip = menu };
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) PreviewVolume(); };
            tray.DoubleClick += delegate { OpenSettings(); };

            proc = HookProc;
            hook = Native.SetWindowsHookEx(WH_KEYBOARD_LL, proc, Native.GetModuleHandle(null), 0);

            lastMic = Audio.GetMic();
            poll = new System.Windows.Forms.Timer { Interval = 200 };
            poll.Tick += delegate
            {
                int m = Audio.GetMic();
                if (m >= 0 && lastMic >= 0 && m != lastMic) { Log("Mikrofon durumu dışarıdan değişti: " + (m == 1 ? "kapalı" : "açık")); osd.ShowMic(m == 1); }
                lastMic = m;
            };
            poll.Start();
            StartAsusWatcher();

            tray.ShowBalloonTip(2500, "TufKeys çalışıyor", "Ses ve mikrofon tuşları artık animasyonlu gösterge ile çalışıyor.", ToolTipIcon.Info);
        }

        // ---------- Klavye kancası ----------
        static int CurrentMods()
        {
            int m = 0;
            if (Native.GetAsyncKeyState(0x11) < 0) m |= 1;
            if (Native.GetAsyncKeyState(0x12) < 0) m |= 2;
            if (Native.GetAsyncKeyState(0x10) < 0) m |= 4;
            if (Native.GetAsyncKeyState(0x5B) < 0 || Native.GetAsyncKeyState(0x5C) < 0) m |= 8;
            return m;
        }

        static bool IsModifier(int vk)
        {
            return vk == 0x10 || vk == 0x11 || vk == 0x12 || (vk >= 0xA0 && vk <= 0xA5) || vk == 0x5B || vk == 0x5C;
        }

        IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                var k = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
                int vk = (int)k.vkCode;
                bool down = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;
                bool up = msg == WM_KEYUP || msg == WM_SYSKEYUP;

                // Özel tuşlar (medya/ses, F13-F24) dosyaya da yazılır; normal tuşlar yalnızca ayarlar penceresinde görünür.
                bool special = (vk >= 0xA6 && vk <= 0xB7) || (vk >= 0x7C && vk <= 0x87) || vk == 0xFF;
                if (down && (special || KeyLogged != null))
                {
                    string line = string.Format("Tuş VK 0x{0:X2}  scan 0x{1:X2}  {2,-18}{3}", vk, k.scanCode, ((Keys)vk).ToString(),
                        (k.flags & 0x10) != 0 ? " [enjekte]" : "");
                    if (special) osd.BeginInvoke(new Action(() => Log(line)));
                    else osd.BeginInvoke(new Action(() => { if (KeyLogged != null) KeyLogged(line); }));
                }

                // öğrenme modu
                if (learning && down && !IsModifier(vk))
                {
                    learning = false;
                    if (vk == 0x1B) { osd.BeginInvoke(new Action(() => { if (Learned != null) Learned(Cfg.MicVk, Cfg.MicMods); })); return new IntPtr(1); }
                    int mods = CurrentMods();
                    osd.BeginInvoke(new Action(() =>
                    {
                        Cfg.MicVk = vk; Cfg.MicMods = mods; Cfg.Save();
                        if (Learned != null) Learned(vk, mods);
                    }));
                    micKeyHeld = true;   // bu tuşun bırakılmasını da yut
                    return new IntPtr(1);
                }

                // ses tuşları
                if (vk == VK_VOLUME_UP || vk == VK_VOLUME_DOWN || vk == VK_VOLUME_MUTE)
                {
                    if (down)
                    {
                        int dir = vk == VK_VOLUME_UP ? 1 : (vk == VK_VOLUME_DOWN ? -1 : 0);
                        osd.BeginInvoke(new Action(() => VolumeKey(dir)));
                    }
                    return new IntPtr(1);   // Windows'un kendi göstergesini engelle
                }

                // mikrofon tuşu
                if (Cfg.MicVk != 0 && vk == Cfg.MicVk)
                {
                    if (down && CurrentMods() == Cfg.MicMods)
                    {
                        if (!micKeyHeld) osd.BeginInvoke(new Action(ToggleMic));
                        micKeyHeld = true;
                        return new IntPtr(1);
                    }
                    if (up && micKeyHeld) { micKeyHeld = false; return new IntPtr(1); }
                }
            }
            return Native.CallNextHookEx(hook, nCode, wParam, lParam);
        }

        void OnAppCommand(int cmd)
        {
            Log("APPCOMMAND: " + cmd);
            if (!Cfg.AppCommand) return;
            if (cmd !=APPCOMMAND_MICROPHONE_VOLUME_MUTE && cmd != APPCOMMAND_MIC_ON_OFF_TOGGLE) return;
            if ((DateTime.Now - lastAppCmd).TotalMilliseconds < 150) return;
            lastAppCmd = DateTime.Now;
            ToggleMic();
        }

        // ---------- Eylemler ----------
        void VolumeKey(int dir)
        {
            float lvl; bool mute;
            if (!Audio.GetSpeaker(out lvl, out mute)) return;
            if (dir == 0)
            {
                mute = !mute;
                Audio.SetSpeakerMute(mute);
            }
            else
            {
                // aynı tuşun çift gelmesini (sürücü + donanım) engelle
                double nowMs = sinceStart.Elapsed.TotalMilliseconds;
                if (dir == lastVolDir && nowMs - lastVolMs < 25) return;
                lastVolDir = dir; lastVolMs = nowMs;

                int cur = (int)Math.Round(lvl * 100);
                int np = Math.Max(0, Math.Min(100, cur + dir * Cfg.Step));
                float nl = np / 100f;
                bool? newMute = null;
                if (mute && dir > 0) { newMute = false; mute = false; }
                Audio.SetSpeaker(nl, newMute);
                lvl = nl;
            }
            osd.ShowVolume(lvl, mute);
        }

        public void ToggleMic()
        {
            int cur = Audio.GetMic();
            if (cur < 0) { tray.ShowBalloonTip(2000, "TufKeys", "Mikrofon bulunamadı.", ToolTipIcon.Warning); return; }
            bool mute = cur == 0;
            Audio.SetMic(mute);
            lastMic = mute ? 1 : 0;
            osd.ShowMic(mute);
        }

        public void PreviewVolume()
        {
            float lvl; bool mute;
            if (Audio.GetSpeaker(out lvl, out mute)) osd.ShowVolume(lvl, mute);
        }

        public void ApplyPosition() { osd.Position = Cfg.Position; }
        public void StartLearning() { learning = true; }
        public void CancelLearning() { learning = false; }

        void OpenSettings()
        {
            if (settingsForm == null || settingsForm.IsDisposed)
            {
                settingsForm = new SettingsForm(this);
                settingsForm.Show();
            }
            settingsForm.Activate();
        }

        static Icon MakeIcon()
        {
            using (var b = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var br = new LinearGradientBrush(new Rectangle(0, 0, 32, 32), Color.FromArgb(255, 214, 10), Color.FromArgb(255, 122, 0), 45f))
                    using (var p = new GraphicsPath())
                    {
                        p.AddArc(1, 1, 12, 12, 180, 90); p.AddArc(19, 1, 12, 12, 270, 90);
                        p.AddArc(19, 19, 12, 12, 0, 90); p.AddArc(1, 19, 12, 12, 90, 90); p.CloseFigure();
                        g.FillPath(br, p);
                    }
                    var dark = Color.FromArgb(30, 30, 36);
                    using (var br = new SolidBrush(dark))
                        g.FillPolygon(br, new[] { new PointF(6, 12), new PointF(11, 12), new PointF(17, 6), new PointF(17, 26), new PointF(11, 20), new PointF(6, 20) });
                    using (var pen = new Pen(dark, 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        g.DrawArc(pen, 15, 11, 10, 10, -50, 100);
                        g.DrawArc(pen, 12, 7, 18, 18, -50, 100);
                    }
                }
                IntPtr h = b.GetHicon();
                var ic = (Icon)Icon.FromHandle(h).Clone();
                Native.DestroyIcon(h);
                return ic;
            }
        }

        protected override void ExitThreadCore()
        {
            if (hook != IntPtr.Zero) Native.UnhookWindowsHookEx(hook);
            try { if (asusWatcher != null) { asusWatcher.Stop(); asusWatcher.Dispose(); } } catch { }
            poll.Stop();
            tray.Visible = false;
            tray.Dispose();
            osd.Dispose();
            base.ExitThreadCore();
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "--test")
            {
                float l; bool m;
                bool ok = Audio.GetSpeaker(out l, out m);
                File.WriteAllText(args[1], string.Format("speaker ok={0} level={1:0.00} mute={2}\r\nmic={3}\r\n", ok, l, m, Audio.GetMic()));
                return;
            }

            bool created;
            using (var mutex = new Mutex(true, "TufKeys_SingleInstance", out created))
            {
                if (!created)
                {
                    MessageBox.Show("TufKeys zaten çalışıyor (sistem tepsisine bakın).", "TufKeys", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                try { Native.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new App());
            }
        }
    }
}
