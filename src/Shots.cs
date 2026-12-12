using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace NovaHUD
{
    /// Geliştirme aracı: "NovaHUD.exe --shots klasör" tüm görünümlerin, gösterge stillerinin ve
    /// ayarlar sayfalarının görüntülerini PNG olarak kaydeder (README ekran görüntüleri için).
    static class Shots
    {
        static readonly string[] SkinNames = { "gaming", "ofis", "xp", "win7", "macos" };
        static readonly string[] ModeNames = { "ses", "mikrofon", "ses-medya", "klavye", "fan", "capslock", "ses-medya-fare" };
        const int NM = 7;

        public static void Run(string dir)
        {
            Directory.CreateDirectory(dir);
            float sc = 1.5f;
            var media = SampleMedia();

            // görünüm x mod
            var cells = new Bitmap[5, NM];
            for (int s = 0; s < 5; s++)
                for (int m = 0; m < NM; m++)
                {
                    var cfg = new Settings { Skin = s };
                    cells[s, m] = Render(cfg, sc, r => Trigger(r, m, media), m == 2 || m == 6 ? 2.4f : 0.9f);
                    cells[s, m].Save(Path.Combine(dir, SkinNames[s] + "-" + ModeNames[m] + ".png"), ImageFormat.Png);
                }
            // tek parça özet
            int cw = 0, ch = 0;
            foreach (var b in cells) { cw = Math.Max(cw, b.Width); ch = Math.Max(ch, b.Height); }
            using (var sheet = new Bitmap(cw * NM, ch * 5))
            {
                using (var g = Graphics.FromImage(sheet))
                {
                    g.Clear(Color.FromArgb(30, 34, 44));
                    for (int s = 0; s < 5; s++) for (int m = 0; m < NM; m++) g.DrawImage(cells[s, m], m * cw, s * ch);
                }
                sheet.Save(Path.Combine(dir, "_ozet.png"), ImageFormat.Png);
            }
            foreach (var b in cells) b.Dispose();

            // Gaming stilleri
            string[] vol = { "cubuk", "led", "dairesel", "ekolayzer" };
            for (int i = 0; i < 4; i++)
                Save(new Settings { VolStyle = i }, sc, dir, "ses-" + vol[i], r => r.ShowVolume(0.64f, false, null), 0.9f);
            string[] mic = { "nabiz", "glitch", "radar", "dalga" };
            for (int i = 0; i < 4; i++)
            {
                Save(new Settings { MicStyle = i }, sc, dir, "mik-" + mic[i] + "-acik", r => r.ShowMic(false), 0.35f);
                Save(new Settings { MicStyle = i }, sc, dir, "mik-" + mic[i] + "-kapali", r => r.ShowMic(true), 0.9f);
            }
            Save(new Settings { Theme = "neon", Shape = 1, VolStyle = 1 }, sc, dir, "tema-neon", r => r.ShowVolume(0.8f, false, null), 0.9f);
            Save(new Settings { Theme = "plasma", Shape = 2, VolStyle = 2 }, sc, dir, "tema-plasma", r => r.ShowVolume(0.8f, false, null), 0.9f);
        }

        static void Trigger(OsdRenderer r, int m, MediaInfo media)
        {
            switch (m)
            {
                case 0: r.ShowVolume(0.64f, false, null); break;
                case 1: r.ShowMic(true); break;
                case 2: r.ShowVolume(0.64f, false, media); break;
                case 3: r.ShowKbd(2, 3); break;
                case 5: r.ShowLock(0, true); break;
                case 6: r.ShowVolume(0.64f, false, media); r.Hover = true; r.Mouse = r.ButtonCenter(1); break;
                default: r.ShowFan(AsusAcpi.FanTurbo, "CPU 4200  •  GPU 3900 RPM"); break;
            }
        }

        public static MediaInfo SampleMedia()
        {
            var m = new MediaInfo { Title = "Gece Yolculuğu (Synthwave Mix)", Artist = "Nova Band", Source = "Spotify", AppId = "demo", Brand = Color.FromArgb(29, 185, 84), Playing = true };
            var bmp = new Bitmap(128, 128);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new LinearGradientBrush(new Rectangle(0, 0, 128, 128), Color.FromArgb(255, 0, 140), Color.FromArgb(40, 0, 120), 60f)) g.FillRectangle(b, 0, 0, 128, 128);
                using (var b = new LinearGradientBrush(new Rectangle(34, 20, 60, 60), Color.FromArgb(255, 220, 60), Color.FromArgb(255, 60, 120), 90f)) g.FillEllipse(b, 34, 22, 60, 60);
                using (var pen = new Pen(Color.FromArgb(120, 0, 255, 255), 2))
                    for (int i = 0; i < 6; i++) g.DrawLine(pen, 0, 84 + i * i * 1.5f, 128, 84 + i * i * 1.5f);
            }
            m.Art = bmp;
            return m;
        }

        static Bitmap Render(Settings cfg, float sc, Action<OsdRenderer> a, float t)
        {
            using (var r = new OsdRenderer(cfg, sc))
            {
                a(r); Step(r, t);
                r.Render();
                var bmp = new Bitmap(r.Bmp.Width + 40, r.Bmp.Height + 40);
                using (var g = Graphics.FromImage(bmp))
                {
                    using (var b = new LinearGradientBrush(new Rectangle(0, 0, bmp.Width, bmp.Height), Color.FromArgb(70, 96, 128), Color.FromArgb(22, 26, 36), 60f))
                        g.FillRectangle(b, 0, 0, bmp.Width, bmp.Height);
                    g.DrawImage(r.Bmp, 20, 20);
                }
                return bmp;
            }
        }

        static void Save(Settings cfg, float sc, string dir, string name, Action<OsdRenderer> a, float t)
        {
            using (var b = Render(cfg, sc, a, t)) b.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
        }

        static void Step(OsdRenderer r, float secs)
        {
            for (float t = 0; t < secs; t += 1 / 60f) r.Update(1 / 60f);
        }

        public static void Form(App app, string dir)
        {
            var f = new SettingsForm(app) { StartPosition = FormStartPosition.Manual, Location = new Point(-4000, -4000), ShowInTaskbar = false };
            f.Show();
            string[] names = { "ayarlar-gorunum", "ayarlar-ses", "ayarlar-mikrofon", "ayarlar-medya", "ayarlar-klavye", "ayarlar-fan", "ayarlar-tuslar", "ayarlar-genel" };
            for (int i = 0; i < names.Length; i++)
            {
                f.ShowPageForShot(i);
                var sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < 1200) { Application.DoEvents(); System.Threading.Thread.Sleep(10); }
                using (var bmp = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                    bmp.Save(Path.Combine(dir, names[i] + ".png"), ImageFormat.Png);
                }
            }
            f.Close();
        }
    }
}
