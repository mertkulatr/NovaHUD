using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace NovaHUD
{
    /// ASUS ACPI arayüzü (\\.\ATKACPI). "ASUS System Control Interface" sürücüsü olan
    /// ASUS laptoplarda klavye ışığı, fan modu, fan hızı ve klavye RGB rengine erişir.
    /// Başka marka bilgisayarlarda Available=false olur ve hiçbir şey yapılmaz.
    static class AsusAcpi
    {
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr CreateFile(string n, uint access, uint share, IntPtr sec, uint disp, uint flags, IntPtr tmpl);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool DeviceIoControl(IntPtr h, uint code, byte[] inBuf, uint inSize, byte[] outBuf, uint outSize, ref uint ret, IntPtr ov);

        const uint IOCTL = 0x0022240C, DEVS = 0x53564544, DSTS = 0x53545344;
        public const uint KbdLight = 0x00050021, PerfMode = 0x00120075, CpuFan = 0x00110013, GpuFan = 0x00110014,
                          TufRgb = 0x00100056, TufRgb2 = 0x0010005A;

        static IntPtr h = new IntPtr(-1);
        static bool tried;
        static readonly object sync = new object();

        public static bool Available { get { Open(); return h != new IntPtr(-1); } }

        static void Open()
        {
            if (tried) return;
            tried = true;
            try { h = CreateFile(@"\\.\ATKACPI", 0xC0000000, 3, IntPtr.Zero, 3, 0x80, IntPtr.Zero); } catch { }
        }

        static byte[] Call(uint method, byte[] args)
        {
            Open();
            if (h == new IntPtr(-1)) return null;
            var buf = new byte[8 + args.Length];
            BitConverter.GetBytes(method).CopyTo(buf, 0);
            BitConverter.GetBytes((uint)args.Length).CopyTo(buf, 4);
            args.CopyTo(buf, 8);
            var o = new byte[16]; uint r = 0;
            lock (sync)
                if (!DeviceIoControl(h, IOCTL, buf, (uint)buf.Length, o, (uint)o.Length, ref r, IntPtr.Zero)) return null;
            return o;
        }

        /// Ham değer; desteklenmiyorsa -1
        public static int Get(uint dev)
        {
            var a = new byte[8]; BitConverter.GetBytes(dev).CopyTo(a, 0);
            var o = Call(DSTS, a);
            if (o == null) return -1;
            int v = BitConverter.ToInt32(o, 0);
            if (v == unchecked((int)0x80000000) || (v & 0x10000) == 0 && (v & 0x40000) == 0) return -1; // aygıt yok
            return v;
        }

        public static bool Set(uint dev, int status)
        {
            var a = new byte[8]; BitConverter.GetBytes(dev).CopyTo(a, 0); BitConverter.GetBytes(status).CopyTo(a, 4);
            var o = Call(DEVS, a);
            return o != null && BitConverter.ToInt32(o, 0) == 1;
        }

        public static bool Set(uint dev, byte[] p)
        {
            var a = new byte[4 + p.Length]; BitConverter.GetBytes(dev).CopyTo(a, 0); p.CopyTo(a, 4);
            var o = Call(DEVS, a);
            return o != null && BitConverter.ToInt32(o, 0) == 1;
        }

        // ---------- Klavye ışığı (0-3) ----------
        public static int KbdLevel { get { int v = Get(KbdLight); return v < 0 ? -1 : v & 0x0F; } }
        public static bool SetKbdLevel(int lvl) { return Set(KbdLight, 0x80 | Math.Max(0, Math.Min(3, lvl))); }

        // ---------- Fan / performans modu ----------
        // Mod kodları Armoury Crate ile aynıdır: 0 Windows, 1 Sessiz, 2 Dengeli (Performans), 3 Turbo, 4 Manuel.
        public const int FanWindows = 0, FanSilent = 1, FanBalanced = 2, FanTurbo = 3, FanManual = 4;

        /// Modu donanıma yazar. ACPI değerleri modele göre değişir:
        /// standart: 0 dengeli, 1 turbo, 2 sessiz — alternatif (birçok yeni TUF / Vivobook): 0 dengeli, 1 sessiz, 2 turbo
        public static bool SetPerf(int mode, bool alt)
        {
            int v = mode == FanSilent ? (alt ? 1 : 2) : mode == FanTurbo ? (alt ? 2 : 1) : 0;
            return Set(PerfMode, v);
        }

        public static string PerfName(int m)
        {
            switch (m)
            {
                case FanWindows: return "Windows";
                case FanSilent: return "Sessiz";
                case FanBalanced: return "Dengeli";
                case FanTurbo: return "Turbo";
                case FanManual: return "Manuel";
                default: return "Mod " + m;
            }
        }

        /// Sessiz → Dengeli → Turbo → Sessiz (Armoury Crate'in Fn+F5 sırası)
        public static int NextPerf(int m) { return m == FanSilent ? FanBalanced : (m == FanBalanced ? FanTurbo : FanSilent); }

        /// RPM; okunamazsa -1
        public static int FanRpm(bool gpu)
        {
            int v = Get(gpu ? GpuFan : CpuFan);
            return v < 0 ? -1 : (v & 0xFFFF) * 100;
        }

        // ---------- Klavye RGB (TUF) ----------
        public static bool RgbSupported { get { return Get(TufRgb) >= 0 || Get(TufRgb2) >= 0; } }

        /// mode: 0 sabit, 1 nefes, 2 renk döngüsü; speed: 0 yavaş, 1 normal, 2 hızlı
        public static bool SetRgb(Color c, int mode, int speed)
        {
            byte sp = speed == 0 ? (byte)0xE1 : (speed == 2 ? (byte)0xF5 : (byte)0xEB);
            var p = new byte[] { 0xB4, (byte)mode, c.R, c.G, c.B, sp };
            return Set(TufRgb, p) || Set(TufRgb2, p);
        }
    }
}
