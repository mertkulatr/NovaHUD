using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace TufKeys
{
    /// Geliştirme aracı: "TufKeys.exe --shots klasör" tüm gösterge stillerinin ve ayarlar
    /// sayfalarının görüntülerini PNG olarak kaydeder (README ekran görüntüleri için).
    static class Shots
    {
        public static void Run(string dir)
        {
            Directory.CreateDirectory(dir);
            var cfg = new Settings();
            float sc = 1.5f;

            string[] vol = { "cubuk", "led", "dairesel", "ekolayzer" };
            for (int s = 0; s < 4; s++)
            {
                cfg.VolStyle = s;
                Save(cfg, sc, dir, "ses-" + vol[s], r => r.ShowVolume(0.64f, false), 0.9f);
            }
            Save(cfg, sc, dir, "ses-sessiz", r => { r.ShowVolume(0.64f, false); }, 0.3f, r => r.ShowVolume(0.64f, true), 0.6f);

            string[] mic = { "nabiz", "glitch", "radar", "dalga" };
            for (int s = 0; s < 4; s++)
            {
                cfg.MicStyle = s;
                Save(cfg, sc, dir, "mik-" + mic[s] + "-acik", r => r.ShowMic(false), 0.35f);
                Save(cfg, sc, dir, "mik-" + mic[s] + "-kapali", r => r.ShowMic(true), 0.9f);
            }

            var cfg2 = new Settings();
            string[] themes = { "neon", "plasma", "rgb" };
            int[] shapes = { 1, 2, 0 };
            for (int i = 0; i < themes.Length; i++)
            {
                cfg2.Theme = themes[i]; cfg2.Shape = shapes[i]; cfg2.VolStyle = i + 1;
                Save(cfg2, sc, dir, "tema-" + themes[i], r => r.ShowVolume(0.8f, false), 0.9f);
            }
        }

        static void Save(Settings cfg, float sc, string dir, string name, Action<OsdRenderer> a1, float t1,
                         Action<OsdRenderer> a2 = null, float t2 = 0)
        {
            using (var r = new OsdRenderer(cfg, sc))
            {
                a1(r); Step(r, t1);
                if (a2 != null) { a2(r); Step(r, t2); }
                r.Render();
                using (var bmp = new Bitmap(r.Bmp.Width + 40, r.Bmp.Height + 40))
                {
                    using (var g = Graphics.FromImage(bmp))
                    {
                        using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, bmp.Width, bmp.Height), Color.FromArgb(52, 60, 78), Color.FromArgb(18, 20, 28), 60f))
                            g.FillRectangle(b, 0, 0, bmp.Width, bmp.Height);
                        g.DrawImage(r.Bmp, 20, 20);
                    }
                    bmp.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
                }
            }
        }

        static void Step(OsdRenderer r, float secs)
        {
            for (float t = 0; t < secs; t += 1 / 60f) r.Update(1 / 60f);
        }

        public static void Form(App app, string dir)
        {
            var f = new SettingsForm(app) { StartPosition = FormStartPosition.Manual, Location = new Point(-4000, -4000), ShowInTaskbar = false };
            f.Show();
            string[] names = { "ayarlar-tema", "ayarlar-ses", "ayarlar-mikrofon", "ayarlar-tuslar", "ayarlar-genel" };
            for (int i = 0; i < names.Length; i++)
            {
                f.ShowPageForShot(i);
                var sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < 1100) { Application.DoEvents(); System.Threading.Thread.Sleep(10); }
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
