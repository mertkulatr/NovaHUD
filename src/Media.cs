using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace NovaHUD
{
    class MediaInfo
    {
        public string Title = "", Artist = "", Source = "", AppId = "";
        public Color Brand = Color.FromArgb(120, 140, 170);
        public Bitmap Art;
        public bool Playing;
        public string Key { get { return AppId + "|" + Title + "|" + Artist; } }
    }

    /// Windows'un medya oturumlarını (SMTC) izler: YouTube, Spotify, Twitch, Kick, Netflix vb.
    /// Windows 10 1809 ve sonrasında çalışır; daha eski sistemlerde sessizce devre dışı kalır.
    class MediaWatcher
    {
        public event Action<MediaInfo> TrackChanged;
        public MediaInfo Current { get; private set; }
        public bool Supported = true;
        volatile bool force, stop;
        Thread thread;
        string lastKey;

        public void Start()
        {
            thread = new Thread(Loop) { IsBackground = true, Name = "NovaHUD medya" };
            thread.Start();
        }
        public void Stop() { stop = true; }

        /// Bir sonraki taramada parça değişmemiş olsa bile bildir (medya tuşları için)
        public void RequestNow() { force = true; }

        void Loop()
        {
            int fails = 0;
            while (!stop)
            {
                try
                {
                    Poll();
                    fails = 0;
                }
                catch (TypeLoadException) { Supported = false; return; }
                catch (FileNotFoundException) { Supported = false; return; }
                catch { if (++fails > 20) Thread.Sleep(5000); }
                for (int i = 0; i < 8 && !force && !stop; i++) Thread.Sleep(100);
            }
        }

        GlobalSystemMediaTransportControlsSessionManager mgr;

        static T Wait<T>(IAsyncOperation<T> op)
        {
            int n = 0;
            while (op.Status == AsyncStatus.Started && n++ < 400) Thread.Sleep(5);
            return op.Status == AsyncStatus.Completed ? op.GetResults() : default(T);
        }

        void Poll()
        {
            if (mgr == null) mgr = Wait(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
            if (mgr == null) return;
            var s = mgr.GetCurrentSession();
            bool forced = force; force = false;
            if (s == null) { Current = null; return; }

            var p = Wait(s.TryGetMediaPropertiesAsync());
            if (p == null || string.IsNullOrEmpty(p.Title)) return;
            var info = new MediaInfo
            {
                Title = p.Title.Trim(),
                Artist = (p.Artist ?? "").Trim(),
                AppId = s.SourceAppUserModelId ?? "",
                Playing = s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing
            };
            Identify(info);

            bool changed = info.Key != lastKey;
            if (!changed && !forced) { if (Current != null) Current.Playing = info.Playing; return; }
            if (changed && !info.Playing && !forced) return; // duraklatılmış yeni parçayı bildirme

            if (changed || Current == null) info.Art = LoadArt(p.Thumbnail);
            else info.Art = Current.Art;
            lastKey = info.Key;
            Current = info;
            if (TrackChanged != null) TrackChanged(info);
        }

        static Bitmap LoadArt(IRandomAccessStreamReference r)
        {
            if (r == null) return null;
            try
            {
                var st = Wait(r.OpenReadAsync());
                if (st == null || st.Size == 0 || st.Size > 8 * 1024 * 1024) return null;
                var reader = new DataReader(st.GetInputStreamAt(0));
                uint n = Wait(reader.LoadAsync((uint)st.Size));
                var bytes = new byte[n];
                reader.ReadBytes(bytes);
                using (var ms = new MemoryStream(bytes))
                using (var img = Image.FromStream(ms))
                {
                    // ortadan kare kırp (YouTube küçük resimleri 16:9)
                    int s = Math.Min(img.Width, img.Height);
                    var bmp = new Bitmap(128, 128);
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.DrawImage(img, new Rectangle(0, 0, 128, 128), new Rectangle((img.Width - s) / 2, (img.Height - s) / 2, s, s), GraphicsUnit.Pixel);
                    }
                    return bmp;
                }
            }
            catch { return null; }
        }

        // ---------- Kaynağı tanıma ----------
        static readonly string[][] Platforms =
        {
            new[] { "YouTube Music", "FF0033" }, new[] { "YouTube", "FF0033" }, new[] { "Twitch", "9146FF" },
            new[] { "Kick", "53FC18" }, new[] { "Netflix", "E50914" }, new[] { "Prime Video", "00A8E1" },
            new[] { "Disney+", "1F80E0" }, new[] { "Spotify", "1DB954" }, new[] { "SoundCloud", "FF5500" },
            new[] { "Deezer", "A238FF" }, new[] { "Apple Music", "FA2D48" }, new[] { "BluTV", "00B3E6" },
            new[] { "Exxen", "FFC800" }, new[] { "puhutv", "F5A623" }, new[] { "Dailymotion", "0D65F2" },
            new[] { "Vimeo", "1AB7EA" }, new[] { "TikTok", "FE2C55" }, new[] { "Facebook", "1877F2" },
            new[] { "Instagram", "E1306C" }, new[] { "Tidal", "33FFEE" }, new[] { "Amazon Music", "25D1DA" },
        };

        static Color Hex(string h) { int v = Convert.ToInt32(h, 16); return Color.FromArgb((v >> 16) & 255, (v >> 8) & 255, v & 255); }

        static void Identify(MediaInfo m)
        {
            string id = m.AppId.ToLowerInvariant();
            string browser = null;
            if (id.Contains("spotify")) { Set(m, "Spotify"); return; }
            if (id.Contains("chrome")) browser = "Chrome";
            else if (id.Contains("msedge")) browser = "Edge";
            else if (id.Contains("firefox") || id.Contains("308046b0af4a39cb")) browser = "Firefox";
            else if (id.Contains("opera")) browser = "Opera";
            else if (id.Contains("brave")) browser = "Brave";
            else if (id.Contains("vivaldi")) browser = "Vivaldi";
            else if (id.Contains("yandex")) browser = "Yandex";

            if (browser != null)
            {
                string plat = FromWindows(m.Title);
                if (plat == null && m.Artist.EndsWith(" - Topic")) plat = "YouTube Music";
                if (plat != null) { Set(m, plat); return; }
                m.Source = browser; m.Brand = Color.FromArgb(120, 150, 200);
                return;
            }
            foreach (var pl in Platforms)
                if (id.Contains(pl[0].ToLowerInvariant().Replace(" ", ""))) { Set(m, pl[0]); return; }
            if (id.Contains("zunemusic") || id.Contains("zunevideo") || id.Contains("wmplayer")) { m.Source = "Medya Oynatıcı"; m.Brand = Color.FromArgb(0, 120, 215); return; }
            if (id.Contains("vlc")) { m.Source = "VLC"; m.Brand = Color.FromArgb(255, 136, 0); return; }
            string name = m.AppId;
            int bang = name.IndexOf('!'); if (bang > 0) name = name.Substring(0, bang);
            if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name.Substring(0, name.Length - 4);
            int dot = name.LastIndexOf('.'); if (dot > 0 && dot < name.Length - 1) name = name.Substring(dot + 1);
            int us = name.IndexOf('_'); if (us > 0) name = name.Substring(0, us);
            m.Source = name.Length > 0 ? char.ToUpper(name[0]) + name.Substring(1) : "Medya";
        }

        static void Set(MediaInfo m, string plat)
        {
            m.Source = plat;
            foreach (var pl in Platforms) if (pl[0] == plat) { m.Brand = Hex(pl[1]); return; }
        }

        // Tarayıcı pencere başlıklarında medya başlığını arayıp platform adını bul
        delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc fn, IntPtr l);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);

        static string FromWindows(string title)
        {
            string probe = title.Length > 24 ? title.Substring(0, 24) : title;
            var titles = new List<string>();
            EnumWindows((hw, l) =>
            {
                if (!IsWindowVisible(hw)) return true;
                var sb = new StringBuilder(512);
                if (GetWindowText(hw, sb, 512) > 0) titles.Add(sb.ToString());
                return true;
            }, IntPtr.Zero);
            foreach (var t in titles)
            {
                if (t.IndexOf(probe, StringComparison.OrdinalIgnoreCase) < 0) continue;
                foreach (var pl in Platforms)
                {
                    string k = pl[0];
                    if (k == "Kick") { if (t.Contains("| Kick") || t.Contains("- Kick") || t.EndsWith(" Kick")) return k; continue; }
                    if (t.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) return k;
                }
            }
            return null;
        }
    }
}
