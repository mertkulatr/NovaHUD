using System;
using System.Runtime.InteropServices;

namespace NovaHUD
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
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int idx);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int idx, int val);
        [DllImport("user32.dll")] public static extern short GetKeyState(int vk);
    }
}
