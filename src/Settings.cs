using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NovaHUD
{
    // =====================================================================
    //  Renk temaları (Gaming görünümü)
    // =====================================================================
    class Theme
    {
        public readonly string Id, Name;
        public readonly Color A, B;
        public Theme(string id, string name, Color a, Color b) { Id = id; Name = name; A = a; B = b; }

        public static readonly Theme[] All =
        {
            new Theme("gold",    "Altın Sarı",   Color.FromArgb(255, 214, 10),  Color.FromArgb(255, 106, 0)),
            new Theme("neon",    "Neon Mavi",    Color.FromArgb(0, 229, 255),   Color.FromArgb(41, 98, 255)),
            new Theme("plasma",  "Mor Plazma",   Color.FromArgb(234, 64, 251),  Color.FromArgb(101, 31, 255)),
            new Theme("crimson", "Kızıl Alev",   Color.FromArgb(255, 23, 68),   Color.FromArgb(255, 145, 0)),
            new Theme("toxic",   "Toksik Yeşil", Color.FromArgb(178, 255, 89),  Color.FromArgb(0, 200, 83)),
            new Theme("ice",     "Buz",          Color.FromArgb(225, 245, 254), Color.FromArgb(79, 195, 247)),
            new Theme("rgb",     "RGB Dalga",    Color.FromArgb(255, 0, 128),   Color.FromArgb(0, 200, 255)),
            new Theme("custom",  "Özel",         Color.White,                   Color.Gray),
        };

        public static Theme Find(string id)
        {
            foreach (var t in All) if (t.Id == id) return t;
            return All[0];
        }

        public static Color Hsv(double h, double s, double v)
        {
            h = ((h % 360) + 360) % 360;
            double c = v * s, x = c * (1 - Math.Abs((h / 60) % 2 - 1)), m = v - c, r, g, b;
            if (h < 60) { r = c; g = x; b = 0; }
            else if (h < 120) { r = x; g = c; b = 0; }
            else if (h < 180) { r = 0; g = c; b = x; }
            else if (h < 240) { r = 0; g = x; b = c; }
            else if (h < 300) { r = x; g = 0; b = c; }
            else { r = c; g = 0; b = x; }
            return Color.FromArgb((int)((r + m) * 255), (int)((g + m) * 255), (int)((b + m) * 255));
        }
    }

    // =====================================================================
    //  Ayarlar
    // =====================================================================
    class Settings
    {
        public const string AppName = "NovaHUD";

        // Tuşlar
        /// Atanabilir tuşlar: 0 mikrofon, 1 oynat/duraklat, 2 sonraki, 3 önceki
        public int[] BindVk = new int[4], BindMods = new int[4];
        public int Step = 2;
        public bool DoubleTap = true;   // ses tuşuna çift basınca parça değiştir
        public bool HideWinOsd = true;  // Windows'un kendi ses göstergesini gizle
        public bool ExtVolOsd = true;   // ses başka yerden değişince de göster
        public bool LockOsd = true;     // Caps Lock / Num Lock göstergesi
        public bool HoverKeep = true;   // fare üzerindeyken gösterge kaybolmasın
        public bool MediaButtons = true; // fare üzerindeyken medya butonları
        public int TapMs = 320;
        public bool AppCommand = true, AsusWmi = true;
        // Görünüm
        public int Skin;                // 0 Gaming, 1 Ofis, 2 Windows XP, 3 Windows 7, 4 macOS
        public string Theme = "gold";
        public Color CustomA = Color.FromArgb(0, 255, 200), CustomB = Color.FromArgb(255, 0, 170);
        public int Shape;               // 0 HUD, 1 Kapsül, 2 Keskin
        public bool Glow = true, Scanlines = true, Brackets = true;
        public int BgOpacity = 92;      // 40..100
        // Ses
        public int VolStyle;            // 0 Neon çubuk, 1 LED segment, 2 Dairesel, 3 Ekolayzer
        public Color MuteColor = Color.FromArgb(255, 59, 92);
        // Mikrofon
        public int MicStyle;            // 0 Nabız, 1 Glitch, 2 Radar, 3 Dalga
        public Color MicOnColor = Color.FromArgb(46, 229, 157), MicOffColor = Color.FromArgb(255, 59, 92);
        public bool MicBadge = true;
        public int BadgeCorner;         // 0 sağ üst, 1 sol üst, 2 sağ alt, 3 sol alt
        // Medya
        public bool MediaOn = true, MediaArt = true, MediaKeys = true;
        // Klavye
        public bool KbdOsd = true, KbdApplyOnStart;
        public Color KbdColor = Color.FromArgb(255, 40, 40);
        public int KbdMode, KbdSpeed = 1; // mod: 0 sabit, 1 nefes, 2 renk döngüsü; hız: 0 yavaş, 1 normal, 2 hızlı
        // Fan
        public bool FanOsd = true, FanRpm = true;
        public bool FanAlt = true;      // alternatif ACPI mod numaraları (1 sessiz, 2 turbo)
        // Genel
        public int Position;            // 0 alt orta, 1 üst orta, 2 sağ üst, 3 sol üst
        public int Size = 1;            // 0 küçük, 1 normal, 2 büyük
        public int Entry;               // 0 kayma, 1 büyüme, 2 açılma
        public int Duration = 16;       // saniyenin onda biri

        public event Action Changed;
        public void Notify() { Save(); if (Changed != null) Changed(); }

        public float SizeFactor { get { return Size == 0 ? 0.85f : (Size == 2 ? 1.25f : 1f); } }

        public Color ColorA(double t)
        {
            if (Theme == "rgb") return NovaHUD.Theme.Hsv(t * 70, 0.85, 1);
            if (Theme == "custom") return CustomA;
            return NovaHUD.Theme.Find(Theme).A;
        }
        public Color ColorB(double t)
        {
            if (Theme == "rgb") return NovaHUD.Theme.Hsv(t * 70 + 75, 0.9, 1);
            if (Theme == "custom") return CustomB;
            return NovaHUD.Theme.Find(Theme).B;
        }
        /// Arayüz için sabit vurgu renkleri (RGB temasında sabit tonlar)
        public Color UiA { get { return Theme == "rgb" ? Color.FromArgb(255, 0, 160) : ColorA(0); } }
        public Color UiB { get { return Theme == "rgb" ? Color.FromArgb(0, 200, 255) : ColorB(0); } }

        public void ResetLook()
        {
            var d = new Settings();
            Skin = d.Skin; Theme = d.Theme; CustomA = d.CustomA; CustomB = d.CustomB; Shape = d.Shape; Glow = d.Glow;
            Scanlines = d.Scanlines; Brackets = d.Brackets; BgOpacity = d.BgOpacity; VolStyle = d.VolStyle;
            MuteColor = d.MuteColor; MicStyle = d.MicStyle; MicOnColor = d.MicOnColor; MicOffColor = d.MicOffColor;
            MicBadge = d.MicBadge; BadgeCorner = d.BadgeCorner; Position = d.Position; Size = d.Size;
            Entry = d.Entry; Duration = d.Duration; Step = d.Step;
        }

        // ---------- Dosya ----------
        public static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName); } }
        static string FilePath { get { return Path.Combine(Dir, "ayarlar.ini"); } }
        static string OldFilePath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TufKeys", "ayarlar.ini"); } }

        static string Hex(Color c) { return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B); }
        static Color ParseColor(string s, Color def)
        {
            int v;
            if (s.StartsWith("#") && s.Length == 7 && int.TryParse(s.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v))
                return Color.FromArgb((v >> 16) & 255, (v >> 8) & 255, v & 255);
            return def;
        }
        static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                string path = FilePath;
                if (!File.Exists(path) && File.Exists(OldFilePath)) path = OldFilePath; // TufKeys'ten taşı
                if (!File.Exists(path)) return s;
                foreach (var line in File.ReadAllLines(path))
                {
                    int i = line.IndexOf('='); if (i < 0) continue;
                    string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                    int n; int.TryParse(v, out n);
                    bool on = n != 0;
                    switch (k)
                    {
                        case "MicVk": s.BindVk[0] = n; break;
                        case "PlayVk": s.BindVk[1] = n; break;
                        case "NextVk": s.BindVk[2] = n; break;
                        case "PrevVk": s.BindVk[3] = n; break;
                        case "PlayMods": s.BindMods[1] = n; break;
                        case "NextMods": s.BindMods[2] = n; break;
                        case "PrevMods": s.BindMods[3] = n; break;
                        case "DoubleTap": s.DoubleTap = on; break;
                        case "HideWinOsd": s.HideWinOsd = on; break;
                        case "ExtVolOsd": s.ExtVolOsd = on; break;
                        case "LockOsd": s.LockOsd = on; break;
                        case "HoverKeep": s.HoverKeep = on; break;
                        case "MediaButtons": s.MediaButtons = on; break;
                        case "TapMs": s.TapMs = Clamp(n, 150, 700); break;
                        case "MicMods": s.BindMods[0] = n; break;
                        case "Step": s.Step = Clamp(n, 1, 10); break;
                        case "AppCommand": s.AppCommand = on; break;
                        case "AsusWmi": s.AsusWmi = on; break;
                        case "Skin": s.Skin = Clamp(n, 0, 4); break;
                        case "Theme": s.Theme = NovaHUD.Theme.Find(v).Id; break;
                        case "CustomA": s.CustomA = ParseColor(v, s.CustomA); break;
                        case "CustomB": s.CustomB = ParseColor(v, s.CustomB); break;
                        case "Shape": s.Shape = Clamp(n, 0, 2); break;
                        case "Glow": s.Glow = on; break;
                        case "Scanlines": s.Scanlines = on; break;
                        case "Brackets": s.Brackets = on; break;
                        case "BgOpacity": s.BgOpacity = Clamp(n, 40, 100); break;
                        case "VolStyle": s.VolStyle = Clamp(n, 0, 3); break;
                        case "MuteColor": s.MuteColor = ParseColor(v, s.MuteColor); break;
                        case "MicStyle": s.MicStyle = Clamp(n, 0, 3); break;
                        case "MicOnColor": s.MicOnColor = ParseColor(v, s.MicOnColor); break;
                        case "MicOffColor": s.MicOffColor = ParseColor(v, s.MicOffColor); break;
                        case "MicBadge": s.MicBadge = on; break;
                        case "BadgeCorner": s.BadgeCorner = Clamp(n, 0, 3); break;
                        case "MediaOn": s.MediaOn = on; break;
                        case "MediaArt": s.MediaArt = on; break;
                        case "MediaKeys": s.MediaKeys = on; break;
                        case "KbdOsd": s.KbdOsd = on; break;
                        case "KbdApplyOnStart": s.KbdApplyOnStart = on; break;
                        case "KbdColor": s.KbdColor = ParseColor(v, s.KbdColor); break;
                        case "KbdMode": s.KbdMode = Clamp(n, 0, 2); break;
                        case "KbdSpeed": s.KbdSpeed = Clamp(n, 0, 2); break;
                        case "FanOsd": s.FanOsd = on; break;
                        case "FanAlt": s.FanAlt = on; break;
                        case "FanRpm": s.FanRpm = on; break;
                        case "Position": s.Position = Clamp(n, 0, 3); break;
                        case "Size": s.Size = Clamp(n, 0, 2); break;
                        case "Entry": s.Entry = Clamp(n, 0, 2); break;
                        case "Duration": s.Duration = Clamp(n, 10, 50); break;
                    }
                }
            }
            catch { }
            return s;
        }

        static string B(bool b) { return b ? "1" : "0"; }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllLines(FilePath, new[] {
                    "MicVk=" + BindVk[0], "MicMods=" + BindMods[0], "PlayVk=" + BindVk[1], "PlayMods=" + BindMods[1],
                    "NextVk=" + BindVk[2], "NextMods=" + BindMods[2], "PrevVk=" + BindVk[3], "PrevMods=" + BindMods[3],
                    "Step=" + Step, "DoubleTap=" + B(DoubleTap), "HideWinOsd=" + B(HideWinOsd), "ExtVolOsd=" + B(ExtVolOsd), "TapMs=" + TapMs,
                    "LockOsd=" + B(LockOsd), "HoverKeep=" + B(HoverKeep), "MediaButtons=" + B(MediaButtons),
                    "AppCommand=" + B(AppCommand), "AsusWmi=" + B(AsusWmi),
                    "Skin=" + Skin, "Theme=" + Theme, "CustomA=" + Hex(CustomA), "CustomB=" + Hex(CustomB),
                    "Shape=" + Shape, "Glow=" + B(Glow), "Scanlines=" + B(Scanlines),
                    "Brackets=" + B(Brackets), "BgOpacity=" + BgOpacity,
                    "VolStyle=" + VolStyle, "MuteColor=" + Hex(MuteColor),
                    "MicStyle=" + MicStyle, "MicOnColor=" + Hex(MicOnColor), "MicOffColor=" + Hex(MicOffColor),
                    "MicBadge=" + B(MicBadge), "BadgeCorner=" + BadgeCorner,
                    "MediaOn=" + B(MediaOn), "MediaArt=" + B(MediaArt), "MediaKeys=" + B(MediaKeys),
                    "KbdOsd=" + B(KbdOsd), "KbdApplyOnStart=" + B(KbdApplyOnStart), "KbdColor=" + Hex(KbdColor),
                    "KbdMode=" + KbdMode, "KbdSpeed=" + KbdSpeed, "FanOsd=" + B(FanOsd), "FanRpm=" + B(FanRpm), "FanAlt=" + B(FanAlt),
                    "Position=" + Position, "Size=" + Size, "Entry=" + Entry, "Duration=" + Duration });
            }
            catch { }
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public static bool AutoStart
        {
            get
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && k.GetValue(AppName) != null;
            }
            set
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    if (value) k.SetValue(AppName, "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue(AppName, false);
                }
            }
        }

        /// Eski "TufKeys" otomatik başlatma kaydını yeni isme taşır
        public static void MigrateAutoStart()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null || k.GetValue("TufKeys") == null) return;
                    k.DeleteValue("TufKeys", false);
                    k.SetValue(AppName, "\"" + Application.ExecutablePath + "\"");
                }
            }
            catch { }
        }

        public static string KeyName(int vk, int mods)
        {
            if (vk == 0) return "Atanmadı";
            var sb = new StringBuilder();
            if ((mods & 1) != 0) sb.Append("Ctrl + ");
            if ((mods & 2) != 0) sb.Append("Alt + ");
            if ((mods & 4) != 0) sb.Append("Shift + ");
            if ((mods & 8) != 0) sb.Append("Win + ");
            sb.Append(((Keys)vk).ToString());
            sb.AppendFormat("   (VK 0x{0:X2})", vk);
            return sb.ToString();
        }
    }
}
