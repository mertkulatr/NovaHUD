using System;
using System.Runtime.InteropServices;
using System.Text;

namespace NovaHUD
{
    /// Windows'un kendi ses / parlaklık göstergesini (explorer içindeki "NativeHWNDHost" penceresi)
    /// küçülterek gizler; NovaHUD kapanınca geri getirir.
    static class WinOsd
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

        const int SW_MINIMIZE = 6, SW_RESTORE = 9;
        static IntPtr host = IntPtr.Zero;

        /// Kendi gönderdiğimiz tuşları işaretlemek için (klavye kancası bunları geçirir)
        public static readonly UIntPtr Marker = new UIntPtr(0x4E4F5641u);

        static IntPtr Find()
        {
            IntPtr h = IntPtr.Zero;
            while ((h = FindWindowEx(IntPtr.Zero, h, "NativeHWNDHost", "")) != IntPtr.Zero)
            {
                if (FindWindowEx(h, IntPtr.Zero, "DirectUIHWND", "") == IntPtr.Zero) continue;
                uint pid; GetWindowThreadProcessId(h, out pid);
                try { if (System.Diagnostics.Process.GetProcessById((int)pid).ProcessName.Equals("explorer", StringComparison.OrdinalIgnoreCase)) return h; }
                catch { }
            }
            return IntPtr.Zero;
        }

        public static bool Hidden { get { return host != IntPtr.Zero && IsWindow(host) && IsIconic(host); } }

        /// Gizler; pencere henüz yoksa (explorer bu oturumda hiç ses göstergesi açmadıysa) false döner
        public static bool Hide()
        {
            if (host == IntPtr.Zero || !IsWindow(host)) host = Find();
            if (host == IntPtr.Zero) return false;
            if (!IsIconic(host)) ShowWindow(host, SW_MINIMIZE);
            return true;
        }

        /// Pencereyi oluşturmak için sesi bir artırıp bir azaltır (net değişiklik yok), sonra gizler
        public static void CreateAndHide()
        {
            if (Hide()) return;
            Native.keybd_event(0xAF, 0, 1, Marker); Native.keybd_event(0xAF, 0, 3, Marker);
            Native.keybd_event(0xAE, 0, 1, Marker); Native.keybd_event(0xAE, 0, 3, Marker);
        }

        public static void Restore()
        {
            if (host != IntPtr.Zero && IsWindow(host) && IsIconic(host)) ShowWindow(host, SW_RESTORE);
        }
    }
}
