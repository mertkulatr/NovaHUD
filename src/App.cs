using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace NovaHUD
{
    class App : ApplicationContext
    {
        const int WH_KEYBOARD_LL = 13, WM_KEYDOWN = 0x100, WM_KEYUP = 0x101, WM_SYSKEYDOWN = 0x104, WM_SYSKEYUP = 0x105;
        const int VK_VOLUME_MUTE = 0xAD, VK_VOLUME_DOWN = 0xAE, VK_VOLUME_UP = 0xAF;
        const int APPCOMMAND_MICROPHONE_VOLUME_MUTE = 24, APPCOMMAND_MIC_ON_OFF_TOGGLE = 44;

        public readonly Settings Cfg;
        public Icon TrayIcon;
        public event Action<int> Learned;
        public event Action<string> KeyLogged;

        readonly Osd osd;
        readonly MicBadge badge;
        readonly NotifyIcon tray;
        readonly Native.LowLevelKeyboardProc proc;
        readonly IntPtr hook;
        readonly System.Windows.Forms.Timer poll;
        readonly Stopwatch sinceStart = Stopwatch.StartNew();
        SettingsForm settingsForm;
        System.Management.ManagementEventWatcher asusWatcher;
        bool learning;
        int lastMic = -2, lastVolDir;
        double lastVolMs = -1000, lastAsusMicMs = -1000;
        DateTime lastAppCmd = DateTime.MinValue;
        string lastIconTheme;

        public App() : this(false) { }

        /// quiet: ekran görüntüsü modu; kanca, tepsi ve dinleyiciler kurulmaz
        public App(bool quiet)
        {
            Cfg = Settings.Load();
            UI.A = Cfg.UiA; UI.B = Cfg.UiB;
            osd = new Osd(Cfg);
            osd.AppCommand += OnAppCommand;
            osd.MediaButton += i => SendMediaKey(i == 0 ? (byte)0xB1 : i == 1 ? (byte)0xB3 : (byte)0xB0);
            badge = new MicBadge(Cfg);

            RefreshIcon();
            var menu = new ContextMenuStrip { Renderer = new DarkMenuRenderer(), ShowImageMargin = false, Font = UI.F(10f, false), BackColor = UI.Side, ForeColor = UI.Text };
            menu.Items.Add("Ayarlar", null, delegate { OpenSettings(); });
            menu.Items.Add("Mikrofonu aç / kapat", null, delegate { ToggleMic(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Çıkış", null, delegate { ExitThread(); });
            foreach (ToolStripItem it in menu.Items) it.Padding = new Padding(6, 5, 18, 5);
            tray = new NotifyIcon { Icon = TrayIcon, Text = "NovaHUD - ses, mikrofon ve medya göstergesi", Visible = !quiet, ContextMenuStrip = menu };
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) PreviewVolume(); };
            tray.DoubleClick += delegate { OpenSettings(); };

            Cfg.Changed += OnSettingsChanged;
            poll = new System.Windows.Forms.Timer { Interval = 200 };
            hwPoll = new System.Windows.Forms.Timer { Interval = 500 };
            Media = new MediaWatcher();
            if (quiet) return;

            Settings.MigrateAutoStart();
            Media.TrackChanged += m => osd.BeginInvoke(new Action(() => { if (Cfg.MediaOn) PreviewVolume(); }));
            try { Media.Start(); } catch { Media.Supported = false; }
            StartHardware();

            proc = HookProc;
            hook = Native.SetWindowsHookEx(WH_KEYBOARD_LL, proc, Native.GetModuleHandle(null), 0);

            lastMic = Audio.GetMic();
            if (lastMic == 1) badge.SetMuted(true);
            poll.Tick += delegate
            {
                // ses başka bir yoldan (ör. masaüstünde, tepsi kaydırıcısı) değiştiyse de göster
                float sl; bool sm;
                if (Audio.GetSpeaker(out sl, out sm))
                {
                    bool changed = lastSpk >= 0 && (Math.Abs(sl - lastSpk) > 0.004f || sm != lastSpkMute);
                    if (changed && Cfg.ExtVolOsd && sinceStart.Elapsed.TotalMilliseconds - ourVolMs > 700)
                        osd.ShowVolume(sl, sm, CurrentMedia);
                    lastSpk = sl; lastSpkMute = sm;
                }
                int m = Audio.GetMic();
                if (m >= 0 && lastMic >= 0 && m != lastMic)
                {
                    Log("Mikrofon durumu dışarıdan değişti: " + (m == 1 ? "kapalı" : "açık"));
                    osd.ShowMic(m == 1);
                    badge.SetMuted(m == 1);
                }
                lastMic = m;
            };
            poll.Start();
            CheckLocks();
            lockTimer = new System.Windows.Forms.Timer { Interval = 120 };
            lockTimer.Tick += delegate { CheckLocks(); };
            lockTimer.Start();
            StartAsusWatcher();
            winOsdTimer = new System.Windows.Forms.Timer { Interval = 2000 };
            winOsdTimer.Tick += delegate { if (Cfg.HideWinOsd) WinOsd.Hide(); };
            winOsdTimer.Start();
            ApplyWinOsd();

            tray.ShowBalloonTip(2500, "NovaHUD çalışıyor", "Ayarlar, görünüm ve tema seçimi için tepsi simgesine çift tıklayın.", ToolTipIcon.Info);
        }

        // ---------- Caps Lock / Num Lock ----------
        System.Windows.Forms.Timer lockTimer;
        static readonly int[] LockVk = { 0x14, 0x90 };
        readonly int[] lockState = { -1, -1 };

        void CheckLocks()
        {
            for (int i = 0; i < LockVk.Length; i++)
            {
                int on = (Native.GetKeyState(LockVk[i]) & 1) != 0 ? 1 : 0;
                if (lockState[i] >= 0 && on != lockState[i])
                {
                    Log(OsdRenderer.LockName(i) + ": " + (on == 1 ? "açık" : "kapalı"));
                    if (Cfg.LockOsd) osd.ShowLock(i, on == 1);
                }
                lockState[i] = on;
            }
        }

        public void PreviewLock(int i) { osd.ShowLock(i, (Native.GetKeyState(LockVk[i]) & 1) != 0); }

        // ---------- Medya ----------
        public MediaWatcher Media;
        readonly System.Windows.Forms.Timer hwPoll;

        // ---------- ASUS donanımı: klavye ışığı ve fan modu ----------
        public bool HasAsus { get { return AsusAcpi.Available && AsusAcpi.KbdLevel >= 0; } }
        int lastKbd = -2, lastPerf = -2, regPerf = -2;
        double lastKbdEvMs = -1000, kbdShownMs = -1000;
        const string ThrottleKey = @"SOFTWARE\ASUS\Armoury Crate Service\ThrottlePlugin\ROG ATKStatus";

        /// ASUS yazılımı (Armoury Crate / ASUS Optimization) tuşları kendisi işliyor mu?
        static bool AsusSoftware
        {
            get
            {
                try { return Process.GetProcessesByName("AsusOptimization").Length > 0 || Process.GetProcessesByName("ArmouryCrate.Service").Length > 0; }
                catch { return false; }
            }
        }

        /// Armoury Crate'in seçili modu (prizdeyken / pilde ayrı tutulur); yoksa -1
        static int ReadRegPerf()
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(ThrottleKey))
                {
                    if (k == null) return -1;
                    bool ac = SystemInformation.PowerStatus.PowerLineStatus != PowerLineStatus.Offline;
                    object v = k.GetValue(ac ? "ThrottleModeOnAC" : "ThrottleModeOnDC");
                    return v is int ? (int)v : -1;
                }
            }
            catch { return -1; }
        }

        /// Geçerli fan modu: Armoury Crate kaydı değiştiyse onu, yoksa en son bizim ayarladığımızı döndürür
        public int FanMode()
        {
            int r = ReadRegPerf();
            if (r >= 0 && r != regPerf) { regPerf = r; lastPerf = r; }
            if (lastPerf < 0) lastPerf = r >= 0 ? r : AsusAcpi.FanBalanced;
            return lastPerf;
        }

        void StartHardware()
        {
            if (!AsusAcpi.Available) { Log("ASUS ACPI arayüzü yok: klavye ışığı / fan özellikleri kapalı"); return; }
            lastKbd = AsusAcpi.KbdLevel;
            regPerf = ReadRegPerf();
            lastPerf = regPerf >= 0 ? regPerf : AsusAcpi.FanBalanced;
            Log("ASUS: klavye ışığı=" + lastKbd + " fan modu (Armoury)=" + regPerf + " RGB=" + AsusAcpi.RgbSupported + " ASUS yazılımı=" + AsusSoftware);
            if (Cfg.KbdApplyOnStart && AsusAcpi.RgbSupported) AsusAcpi.SetRgb(Cfg.KbdColor, Cfg.KbdMode, Cfg.KbdSpeed);
            hwPoll.Tick += delegate
            {
                double now = sinceStart.Elapsed.TotalMilliseconds;
                int k = AsusAcpi.KbdLevel;
                if (k >= 0 && lastKbd >= 0 && k != lastKbd && Cfg.KbdOsd && now - kbdShownMs > 600) osd.ShowKbd(k, 3);
                if (k >= 0) lastKbd = k;
                int before = lastPerf, p = FanMode();
                if (p != before && before >= 0 && Cfg.FanOsd) osd.ShowFan(p, FanText());
            };
            hwPoll.Start();
        }

        public string FanText()
        {
            int c = AsusAcpi.FanRpm(false), g = AsusAcpi.FanRpm(true);
            if (c < 0 && g < 0) return null;
            if (g <= 0) return "CPU " + c + " RPM";
            return "CPU " + c + "  •  GPU " + g + " RPM";
        }

        /// Klavye ışığı tuşu (ASUS olayı 0xC4 / 0xC5). ASUS yazılımı çalışıyorsa seviyeyi o değiştirir,
        /// biz yalnızca gösteririz (aksi hâlde her basış iki kez sayılırdı).
        void KbdKey(int dir)
        {
            double now = sinceStart.Elapsed.TotalMilliseconds;
            if (now - lastKbdEvMs < 120) return;
            lastKbdEvMs = now;
            int before = lastKbd;
            bool soft = AsusSoftware;
            var t = new System.Windows.Forms.Timer { Interval = 260 };
            t.Tick += delegate
            {
                t.Stop(); t.Dispose();
                int cur = AsusAcpi.KbdLevel;
                if (cur < 0) return;
                if (!soft && cur == before)
                {
                    cur = Math.Max(0, Math.Min(3, before + dir));
                    if (cur != before) AsusAcpi.SetKbdLevel(cur);
                }
                lastKbd = cur;
                kbdShownMs = sinceStart.Elapsed.TotalMilliseconds;
                if (Cfg.KbdOsd) osd.ShowKbd(cur, 3);
            };
            t.Start();
        }

        /// Fn+F5 (ASUS olayı 0xAE). Armoury Crate modu kendisi değiştirir; biz kaydından okuyup gösteririz.
        /// Armoury Crate yoksa modu biz döndürürüz.
        void FanKey()
        {
            bool armoury = ReadRegPerf() >= 0 && AsusSoftware;
            var t = new System.Windows.Forms.Timer { Interval = 700 };
            t.Tick += delegate
            {
                t.Stop(); t.Dispose();
                int cur;
                if (armoury) cur = FanMode();
                else { cur = AsusAcpi.NextPerf(lastPerf < 0 ? AsusAcpi.FanBalanced : lastPerf); AsusAcpi.SetPerf(cur, Cfg.FanAlt); lastPerf = cur; }
                Log("Fan modu: " + cur + " (" + AsusAcpi.PerfName(cur) + "), Armoury kaydı AC/DC = " + RegRaw());
                if (Cfg.FanOsd) osd.ShowFan(cur, FanText());
            };
            t.Start();
        }

        static string RegRaw()
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(ThrottleKey))
                    return k == null ? "yok" : k.GetValue("ThrottleModeOnAC") + "/" + k.GetValue("ThrottleModeOnDC");
            }
            catch { return "?"; }
        }

        public void SetKbdLevel(int lvl) { if (AsusAcpi.SetKbdLevel(lvl)) { lastKbd = lvl; kbdShownMs = sinceStart.Elapsed.TotalMilliseconds; if (Cfg.KbdOsd) osd.ShowKbd(lvl, 3); } }
        public void SetPerf(int mode) { Log("Fan modu ayarlanıyor: " + AsusAcpi.PerfName(mode)); if (AsusAcpi.SetPerf(mode, Cfg.FanAlt)) { lastPerf = mode; if (Cfg.FanOsd) osd.ShowFan(mode, FanText()); } }
        public void PreviewMedia() { PreviewVolume(); }
        public void PreviewKbd() { int k = AsusAcpi.KbdLevel; if (k >= 0) osd.ShowKbd(k, 3); }
        public void PreviewFan() { if (HasAsus) osd.ShowFan(FanMode(), FanText()); }
        public int CurrentPerf { get { return lastPerf; } }
        public int CurrentKbd { get { return lastKbd; } }
        // ---------- Windows'un kendi ses göstergesi ----------
        System.Windows.Forms.Timer winOsdTimer;
        float lastSpk = -1; bool lastSpkMute; double ourVolMs = -10000;
        bool winOsdApplied;

        void ApplyWinOsd()
        {
            if (winOsdTimer == null) return;
            if (!Cfg.HideWinOsd)
            {
                if (winOsdApplied) { WinOsd.Restore(); winOsdApplied = false; Log("Windows ses göstergesi geri getirildi"); }
                return;
            }
            winOsdApplied = true;
            if (WinOsd.Hide()) { Log("Windows ses göstergesi gizlendi"); return; }
            // pencere henüz yok: sesi bir artırıp azaltarak oluştur, sonra eski sese dön ve gizle
            float lvl; bool mute;
            bool had = Audio.GetSpeaker(out lvl, out mute);
            ourVolMs = sinceStart.Elapsed.TotalMilliseconds + 800;
            WinOsd.CreateAndHide();
            var t = new System.Windows.Forms.Timer { Interval = 400 };
            t.Tick += delegate
            {
                t.Stop(); t.Dispose();
                if (had) Audio.SetSpeaker(lvl, mute);
                Log(WinOsd.Hide() ? "Windows ses göstergesi gizlendi" : "Windows ses göstergesi penceresi bulunamadı");
            };
            t.Start();
        }

        void OnSettingsChanged()
        {
            UI.A = Cfg.UiA; UI.B = Cfg.UiB;
            ApplyWinOsd();
            badge.Refresh2();
            RefreshIcon();
        }

        // ---------- Günlük ----------
        static string LogPath { get { return Path.Combine(Settings.Dir, "log.txt"); } }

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

        // ---------- ASUS ATK WMI (mikrofon tuşu: EventID 0x7C) ----------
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
            if (id == 0xC4) { KbdKey(1); return; }
            if (id == 0xC5) { KbdKey(-1); return; }
            if (id == 0xAE) { FanKey(); return; }
            if (id != 0x7C || !Cfg.AsusWmi) return;
            double nowMs = sinceStart.Elapsed.TotalMilliseconds;
            if (nowMs - lastAsusMicMs < 250) return;
            lastAsusMicMs = nowMs;
            int before = Audio.GetMic();
            var t = new System.Windows.Forms.Timer { Interval = 350 };
            t.Tick += delegate
            {
                t.Stop(); t.Dispose();
                if (Audio.GetMic() == before) ToggleMic();
                else Log("Mikrofonu ASUS yazılımı değiştirdi");
            };
            t.Start();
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
                if (k.dwExtraInfo == (IntPtr)(long)WinOsd.Marker.ToUInt64()) return Native.CallNextHookEx(hook, nCode, wParam, lParam); // kendi gönderdiğimiz tuş
                int vk = (int)k.vkCode;
                bool down = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;
                bool up = msg == WM_KEYUP || msg == WM_SYSKEYUP;
                if (up && (vk == 0x14 || vk == 0x90)) osd.BeginInvoke(new Action(CheckLocks));   // Caps / Num Lock: hemen kontrol et

                // Özel tuşlar (medya/ses, F13-F24) dosyaya da yazılır; normal tuşlar yalnızca ayarlar penceresinde görünür.
                bool special = (vk >= 0xA6 && vk <= 0xB7) || (vk >= 0x7C && vk <= 0x87) || vk == 0xFF;
                if (down && (special || KeyLogged != null))
                {
                    string line = string.Format("Tuş VK 0x{0:X2}  scan 0x{1:X2}  {2,-18}{3}", vk, k.scanCode, ((Keys)vk).ToString(),
                        (k.flags & 0x10) != 0 ? " [enjekte]" : "");
                    if (special) osd.BeginInvoke(new Action(() => Log(line)));
                    else osd.BeginInvoke(new Action(() => { if (KeyLogged != null) KeyLogged(line); }));
                }

                if (learning && down && !IsModifier(vk))
                {
                    learning = false;
                    int target = learnTarget;
                    if (vk == 0x1B) { osd.BeginInvoke(new Action(() => { if (Learned != null) Learned(target); })); return new IntPtr(1); }
                    int mods = CurrentMods();
                    osd.BeginInvoke(new Action(() =>
                    {
                        // aynı tuş başka bir eyleme atanmışsa oradan kaldır
                        for (int i = 0; i < Cfg.BindVk.Length; i++)
                            if (i != target && Cfg.BindVk[i] == vk && Cfg.BindMods[i] == mods) Cfg.BindVk[i] = 0;
                        Cfg.BindVk[target] = vk; Cfg.BindMods[target] = mods; Cfg.Save();
                        if (Learned != null) Learned(target);
                    }));
                    heldBound.Add(vk);   // bu tuşun bırakılmasını da yut
                    return new IntPtr(1);
                }

                if (vk == VK_VOLUME_UP || vk == VK_VOLUME_DOWN || vk == VK_VOLUME_MUTE)
                {
                    if (down)
                    {
                        int dir = vk == VK_VOLUME_UP ? 1 : (vk == VK_VOLUME_DOWN ? -1 : 0);
                        bool repeat = volHeld.Contains(vk);
                        volHeld.Add(vk);
                        osd.BeginInvoke(new Action(() => VolumeKey(dir, repeat)));
                    }
                    else if (up) volHeld.Remove(vk);
                    return new IntPtr(1);   // Windows'un kendi göstergesini engelle
                }

                // Medya tuşları (sonraki, önceki, durdur, oynat/duraklat): yutulmaz, yalnızca gösterge tetiklenir
                if (down && vk >= 0xB0 && vk <= 0xB3 && Cfg.MediaOn && Cfg.MediaKeys)
                    osd.BeginInvoke(new Action(MediaKey));

                // Atanmış tuşlar: 0 mikrofon, 1 oynat/duraklat, 2 sonraki, 3 önceki
                if (up && heldBound.Remove(vk)) return new IntPtr(1);
                if (down)
                {
                    int mods = -1;
                    for (int i = 0; i < Cfg.BindVk.Length; i++)
                    {
                        if (Cfg.BindVk[i] == 0 || Cfg.BindVk[i] != vk) continue;
                        if (mods < 0) mods = CurrentMods();
                        if (mods != Cfg.BindMods[i]) continue;
                        bool repeat = !heldBound.Add(vk);
                        if (!repeat)
                        {
                            int act = i;
                            osd.BeginInvoke(new Action(() => RunBinding(act)));
                        }
                        return new IntPtr(1);
                    }
                }
            }
            return Native.CallNextHookEx(hook, nCode, wParam, lParam);
        }

        readonly System.Collections.Generic.HashSet<int> volHeld = new System.Collections.Generic.HashSet<int>();
        readonly System.Collections.Generic.HashSet<int> heldBound = new System.Collections.Generic.HashSet<int>();
        int learnTarget;

        void RunBinding(int act)
        {
            switch (act)
            {
                case 0: ToggleMic(); break;
                case 1: SendMediaKey(0xB3); break;
                case 2: SendMediaKey(0xB0); break;
                case 3: SendMediaKey(0xB1); break;
            }
        }

        /// Sistem medya tuşu gönderir (0xB3 oynat/duraklat, 0xB0 sonraki, 0xB1 önceki)
        static void SendMediaKey(byte vk)
        {
            Native.keybd_event(vk, 0, 1, UIntPtr.Zero);       // KEYEVENTF_EXTENDEDKEY
            Native.keybd_event(vk, 0, 1 | 2, UIntPtr.Zero);   // + KEYUP
        }

        void MediaKey()
        {
            var t = new System.Windows.Forms.Timer { Interval = 700 };
            t.Tick += delegate { t.Stop(); t.Dispose(); Media.RequestNow(); };
            t.Start();
        }

        void OnAppCommand(int cmd)
        {
            Log("APPCOMMAND: " + cmd);
            if (!Cfg.AppCommand) return;
            if (cmd != APPCOMMAND_MICROPHONE_VOLUME_MUTE && cmd != APPCOMMAND_MIC_ON_OFF_TOGGLE) return;
            if ((DateTime.Now - lastAppCmd).TotalMilliseconds < 150) return;
            lastAppCmd = DateTime.Now;
            ToggleMic();
        }

        // ---------- Eylemler ----------
        MediaInfo CurrentMedia { get { return Cfg.MediaOn && Media != null ? Media.Current : null; } }

        int tapDir; double tapMs = -10000; float tapLevel; bool tapMute;

        void VolumeKey(int dir, bool repeat)
        {
            float lvl; bool mute;
            if (!Audio.GetSpeaker(out lvl, out mute)) return;
            ourVolMs = sinceStart.Elapsed.TotalMilliseconds;
            if (dir == 0)
            {
                mute = !mute;
                Audio.SetSpeakerMute(mute);
            }
            else
            {
                double nowMs = sinceStart.Elapsed.TotalMilliseconds;
                if (dir == lastVolDir && nowMs - lastVolMs < 25) return;   // sürücüden çift gelen tuş
                lastVolDir = dir; lastVolMs = nowMs;

                // çift basma: ses ↑ sonraki parça, ses ↓ önceki parça (ilk basıştaki ses değişimi geri alınır)
                if (Cfg.DoubleTap && !repeat)
                {
                    if (dir == tapDir && nowMs - tapMs < Cfg.TapMs)
                    {
                        tapMs = -10000;
                        Audio.SetSpeaker(tapLevel, tapMute ? (bool?)true : null);
                        SendMediaKey(dir > 0 ? (byte)0xB0 : (byte)0xB1);
                        Log("Çift basma: " + (dir > 0 ? "sonraki parça" : "önceki parça"));
                        osd.ShowVolume(tapLevel, tapMute, CurrentMedia);
                        return;
                    }
                    tapDir = dir; tapMs = nowMs; tapLevel = lvl; tapMute = mute;
                }
                else if (repeat) tapMs = -10000;

                int cur = (int)Math.Round(lvl * 100);
                int np = Math.Max(0, Math.Min(100, cur + dir * Cfg.Step));
                float nl = np / 100f;
                bool? newMute = null;
                if (mute && dir > 0) { newMute = false; mute = false; }
                Audio.SetSpeaker(nl, newMute);
                lvl = nl;
            }
            osd.ShowVolume(lvl, mute, CurrentMedia);
        }

        public void ToggleMic()
        {
            int cur = Audio.GetMic();
            if (cur < 0) { tray.ShowBalloonTip(2000, "NovaHUD", "Mikrofon bulunamadı.", ToolTipIcon.Warning); return; }
            bool mute = cur == 0;
            Audio.SetMic(mute);
            lastMic = mute ? 1 : 0;
            osd.ShowMic(mute);
            badge.SetMuted(mute);
        }

        public void PreviewVolume()
        {
            float lvl; bool mute;
            if (Audio.GetSpeaker(out lvl, out mute)) osd.ShowVolume(lvl, mute, CurrentMedia);
        }

        public void PreviewMic()
        {
            int m = Audio.GetMic();
            if (m >= 0) osd.ShowMic(m == 1);
        }

        /// target: 0 mikrofon, 1 oynat/duraklat, 2 sonraki, 3 önceki
        public void StartLearning(int target) { learnTarget = target; learning = true; }
        public void CancelLearning() { learning = false; }

        public void OpenSettings()
        {
            if (settingsForm == null || settingsForm.IsDisposed)
            {
                settingsForm = new SettingsForm(this);
                settingsForm.Show();
            }
            if (settingsForm.WindowState == FormWindowState.Minimized) settingsForm.WindowState = FormWindowState.Normal;
            settingsForm.Activate();
        }

        // ---------- Tepsi simgesi (tema renginde) ----------
        void RefreshIcon()
        {
            string key = Cfg.Theme + Cfg.UiA.ToArgb() + Cfg.UiB.ToArgb();
            if (key == lastIconTheme) return;
            lastIconTheme = key;
            var old = TrayIcon;
            TrayIcon = MakeIcon(Cfg.UiA, Cfg.UiB);
            if (tray != null) tray.Icon = TrayIcon;
            if (old != null) old.Dispose();
        }

        static Icon MakeIcon(Color a, Color b)
        {
            using (var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var br = new LinearGradientBrush(new Rectangle(0, 0, 32, 32), a, b, 45f))
                    using (var p = Gfx.Chamfer4(new RectangleF(1, 1, 30, 30), 7))
                        g.FillPath(br, p);
                    var dark = UI.On(a);
                    using (var br = new SolidBrush(dark))
                        g.FillPolygon(br, new[] { new PointF(6, 12.5f), new PointF(11, 12.5f), new PointF(17, 6.5f), new PointF(17, 25.5f), new PointF(11, 19.5f), new PointF(6, 19.5f) });
                    using (var pen = Gfx.RoundPen(dark, 2.4f))
                    {
                        g.DrawArc(pen, 15, 11, 10, 10, -50, 100);
                        g.DrawArc(pen, 12, 7, 18, 18, -50, 100);
                    }
                }
                IntPtr h = bmp.GetHicon();
                var ic = (Icon)Icon.FromHandle(h).Clone();
                Native.DestroyIcon(h);
                return ic;
            }
        }

        protected override void ExitThreadCore()
        {
            if (hook != IntPtr.Zero) Native.UnhookWindowsHookEx(hook);
            try { if (asusWatcher != null) { asusWatcher.Stop(); asusWatcher.Dispose(); } } catch { }
            poll.Stop(); hwPoll.Stop(); Media.Stop();
            if (lockTimer != null) lockTimer.Stop();
            if (winOsdTimer != null) { winOsdTimer.Stop(); if (winOsdApplied) WinOsd.Restore(); }
            tray.Visible = false;
            tray.Dispose();
            if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.Close();
            badge.Dispose();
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

            if (args.Length == 2 && args[0] == "--shots")
            {
                try { Native.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                UI.S = LayeredWindow.Dpi;
                Shots.Run(args[1]);
                var qa = new App(true);
                Shots.Form(qa, args[1]);
                return;
            }

            bool created;
            using (var mutex = new Mutex(true, "NovaHUD_SingleInstance", out created))
            {
                if (!created)
                {
                    MessageBox.Show("NovaHUD zaten çalışıyor (sistem tepsisine bakın).", "NovaHUD", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                try { Native.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                UI.S = LayeredWindow.Dpi;
                var app = new App();
                if (args.Length == 1 && args[0] == "--settings") app.OpenSettings();
                Application.Run(app);
            }
        }
    }
}
