# NovaHUD

Windows için animasyonlu ekran göstergesi (OSD). Ses, mikrofon, **şu an izlenen / dinlenen medya**, klavye ışığı ve fan modu değiştiğinde ekranda şık bir gösterge çıkar. Beş farklı görünüm (Gaming, Ofis, Windows XP, Windows 7, macOS), renk temaları ve animasyon stilleriyle özelleştirilebilir.

Her Windows 10 / 11 bilgisayarda çalışır. Klavye ışığı, fan modu ve klavye RGB rengi gibi donanım özellikleri şu an **ASUS** laptoplarda desteklenir (ASUS TUF Gaming A15 FA507NU üzerinde test edildi).

> Bu proje önceden **TufKeys** adını taşıyordu. Eski ayarlar ve "Windows ile başlat" kaydı ilk açılışta kendiliğinden taşınır.

*English summary at the bottom.*

![Ayarlar penceresi](docs/ayarlar-gorunum.png)

## Görünümler

Her satır bir görünüm (Gaming, Ofis, Windows XP, Windows 7, macOS), her sütun bir gösterge (ses, mikrofon, ses + çalan medya, klavye ışığı, fan):

![Tüm görünümler](docs/gorunumler.png)

## Özellikler

### Ses ve mikrofon
- Ses tuşları her basışta ses düzeyini %2 değiştirir (adım 1–10 arası ayarlanabilir). Windows'un kendi ses göstergesinin yerine NovaHUD göstergesi çıkar.
- Mikrofon tuşu bilgisayardaki tüm aktif mikrofonları birlikte kapatır / açar. Mikrofon başka bir yerden değiştirilse de gösterge çıkar.
- Mikrofon kapalıyken ekran köşesinde hafifçe yanıp sönen küçük bir rozet kalır.

### Şu an çalan medya
- Ses göstergesinin altında, o an çalan şarkı / videonun başlığı, sanatçısı / kanalı, platformu ve kapak görseli görünür. Şarkı değişince de bu gösterge açılır. YouTube, YouTube Music, Spotify, Twitch, Kick, Netflix, Prime Video, Disney+, SoundCloud, Deezer, Apple Music, BluTV, Exxen, puhutv, VLC ve Windows'a medya bilgisi gönderen diğer uygulamalarda çalışır.
- **Çift basma:** Ses açma tuşuna çift basınca sonraki parçaya, ses kısma tuşuna çift basınca önceki parçaya geçer (süre ayarlanabilir).
- **Medya tuşu atama:** Oynat / duraklat, sonraki ve önceki parça için istediğiniz tuşu (Ctrl / Alt / Shift / Win kombinasyonları dahil) Ayarlar → Tuşlar'dan atayabilirsiniz.
- Uzun başlıklar kayan yazı olarak gösterilir. Gösterge, platformun renginde parlar.
- Medya tuşlarına (oynat / duraklat, sonraki, önceki) basınca da çıkabilir.

![Ses ve medya göstergesi](docs/gaming-ses-medya.png)

### Klavye ışığı ve fan (ASUS)
- Klavye ışığı tuşlarıyla (Fn + ↑ / ↓) parlaklık değişince seviye göstergesi çıkar.
- **Klavye rengi:** RGB aydınlatmalı ASUS klavyelerde renk, mod (sabit, nefes, renk döngüsü) ve hız seçilip uygulanabilir.
- Fan modu Fn + F5 ya da ayarlardan değişince (Sessiz, Dengeli, Turbo) dönen fan simgeli gösterge çıkar; isterseniz anlık CPU / GPU fan hızları (RPM) da gösterilir. Armoury Crate yüklüyse mod onun kaydından okunur.

| | |
|---|---|
| ![Klavye ışığı](docs/gaming-klavye.png) | ![Fan modu](docs/gaming-fan.png) |

### Gaming görünümü seçenekleri

| Ses | |
|---|---|
| ![Neon çubuk](docs/ses-cubuk.png) | ![LED segment](docs/ses-led.png) |
| **Neon Çubuk** | **LED Segment** |
| ![Dairesel](docs/ses-dairesel.png) | ![Ekolayzer](docs/ses-ekolayzer.png) |
| **Dairesel** | **Ekolayzer** (çubuklar canlı oynar) |

| Mikrofon | |
|---|---|
| ![Nabız](docs/mik-nabiz-kapali.png) | ![Radar](docs/mik-radar-acik.png) |
| **Nabız** | **Radar** |
| ![Glitch](docs/mik-glitch-acik.png) | ![Dalga](docs/mik-dalga-acik.png) |
| **Glitch** | **Dalga** |

- 8 renk teması: Altın Sarı, Neon Mavi, Mor Plazma, Kızıl Alev, Toksik Yeşil, Buz, sürekli renk değiştiren **RGB Dalga** ve kendi iki renginizle **Özel**
- Panel şekli (HUD, Kapsül, Keskin), neon parlama, tarama çizgileri, köşe çerçeveleri

| | |
|---|---|
| ![Neon Mavi, kapsül](docs/tema-neon.png) | ![Mor Plazma, keskin](docs/tema-plasma.png) |

### Genel
- Konum (alt orta, üst orta, sağ üst, sol üst), boyut, giriş animasyonu (kayma, büyüme, açılma), ekranda kalma süresi, arka plan opaklığı.
- Ayarlar penceresindeki **canlı önizleme** her değişikliği anında gösterir; **Ekranda dene** gerçek göstergeyi açar.
- Gösterge pencereye odaklanmaz, tıklamalar içinden geçer.
- Ek kurulum gerekmez: Windows 10 / 11 ile gelen .NET Framework 4 yeterlidir.

## Kurulum

1. [Releases](../../releases) sayfasından `NovaHUD.exe` dosyasını indirin.
2. Kalıcı bir klasöre koyun (ör. `Belgeler\NovaHUD`). "Windows ile başlat" bu konumu kullanır; sonradan taşırsanız seçeneği kapatıp yeniden açın.
3. Çift tıklayıp çalıştırın. Saatin yanında tema renginde bir simge belirir. Ayarlar için simgeye çift tıklayın.

> **"Windows bilgisayarınızı korudu" uyarısı:** Program dijital olarak imzalı olmadığı için SmartScreen ilk açılışta bu uyarıyı gösterir. **Ek bilgi → Yine de çalıştır** deyin. İsterseniz aşağıdaki gibi kaynak koddan kendiniz derleyebilirsiniz.

## Kaynak koddan derleme

Visual Studio gerekmez. Depoyu indirip `build.bat` dosyasına çift tıklayın; Windows'ta yüklü gelen C# derleyicisi (`csc.exe`) ile `NovaHUD.exe` oluşturulur.

| Dosya | İçerik |
|---|---|
| `src/App.cs` | Tepsi simgesi, klavye kancası, ASUS sinyalleri, ses / mikrofon / medya / donanım eylemleri |
| `src/OsdRenderer.cs` | Gösterge durumu, animasyonlar, Gaming ses ve mikrofon stilleri |
| `src/OsdSkins.cs` | Medya, klavye, fan çizimleri; Ofis, XP, Windows 7, macOS görünümleri; simgeler |
| `src/Media.cs` | Windows medya oturumlarından şu an çalanı okuma ve platformu tanıma |
| `src/Hardware.cs` | ASUS ACPI: klavye ışığı, fan modu, fan hızı, klavye RGB |
| `src/OsdWindows.cs` | Saydam gösterge penceresi ve mikrofon rozeti |
| `src/SettingsForm.cs`, `src/Controls.cs` | Koyu temalı ayarlar penceresi ve özel kontroller |
| `src/Settings.cs`, `src/Native.cs`, `src/Gfx.cs` | Ayarlar, Windows ses API'si, çizim yardımcıları |
| `src/Shots.cs` | `NovaHUD.exe --shots klasör` ile README ekran görüntülerini üretir |

## Kullanım

| Ne | Nasıl |
|---|---|
| Ayarlar | Tepsi simgesine çift tıklayın |
| O anki ses seviyesini göster | Tepsi simgesine tek tıklayın |
| Mikrofonu aç / kapat, çıkış | Tepsi simgesine sağ tıklayın |

Ayarlar `%APPDATA%\NovaHUD\ayarlar.ini` dosyasında tutulur ve değiştirdiğiniz anda kaydedilir.

## Mikrofon tuşu nasıl algılanıyor?

1. **ASUS sinyali:** Birçok ASUS modelinde mikrofon tuşu ASUS'un sistem sinyali (`AsusAtkWmiEvent`, kod `0x7C`) olarak gelir. **ASUS System Control Interface** sürücüsü gerekir. ASUS yazılımı mikrofonu zaten kendisi değiştiriyorsa NovaHUD ikinci kez değiştirmez.
2. **Windows mikrofon komutu (APPCOMMAND):** Bazı klavyeler bu standart komutu gönderir.
3. **Klavye tuşu:** Tuş normal bir tuş kodu gönderiyorsa Ayarlar → Tuşlar → **Öğren** ile atayın. Bu yol her marka bilgisayarda çalışır.

## Sorun giderme

- **Gösterge çıkmıyor, Windows'un kendi ses göstergesi çıkıyor:** Önde yönetici olarak çalışan bir pencere varken Windows, normal programların tuşları yakalamasına izin vermez.
- **Tam ekran oyunlarda gösterge görünmüyor:** "Özel tam ekran" modunda hiçbir pencere oyunun üstüne çıkamaz; oyunu "Kenarlıksız pencere" moduna alın.
- **Medya göstergesi çıkmıyor:** Ayarlar → Medya → "Şu an çalan" kutusuna bakın. Boşsa o uygulama Windows'a medya bilgisi göndermiyordur. Tarayıcılarda platform adı, medya sekmesi açıkken tanınır; değilse tarayıcının adı yazar.
- **Klavye ışığı / fan sayfası "bulunamadı" diyor:** Bu özellikler şu an yalnızca ASUS laptoplarda, ASUS System Control Interface sürücüsüyle çalışır.
- **Klavye rengi geri değişiyor:** Armoury Crate / Aura Sync rengi kendi ayarına döndürebilir. "Açılışta otomatik uygula" seçeneğini açın.
- **Günlük:** `%APPDATA%\NovaHUD\log.txt` dosyası ASUS sinyallerini ve ses / medya tuşlarını kaydeder.

## Kaldırma

1. Ayarlar → Genel → **Windows ile başlat** işaretini kaldırın.
2. Tepsi simgesi → **Çıkış**.
3. `NovaHUD.exe` dosyasını ve `%APPDATA%\NovaHUD` klasörünü silin.

## Gizlilik

- NovaHUD internete bağlanmaz, hiçbir veri göndermez.
- Ses tuşlarını yakalamak için klavyeyi dinler, ama **harf tuşlarını hiçbir yere kaydetmez**. Günlüğe yalnızca ses / medya tuşları, F13–F24 ve ASUS sinyalleri yazılır.
- Medya bilgisi yalnızca göstergede kullanılır, kaydedilmez. Platformu tanımak için açık pencerelerin başlıklarına bakılır; bu başlıklar da kaydedilmez.

## Lisans

[MIT](LICENSE)

---

## English

**NovaHUD** is an animated on-screen display for Windows 10/11. It shows a stylish overlay when the volume, microphone, **currently playing media** (YouTube, Spotify, Twitch, Kick, Netflix and more, with title, artist/channel, platform and cover art), keyboard backlight or fan mode changes.

- **5 looks:** Gaming, Office, Windows XP, Windows 7 and macOS. The Gaming look has 8 color themes (including animated RGB and a custom theme), 4 volume styles, 4 mic animations, 3 panel shapes and glow / scanline / bracket effects.
- **Hardware (ASUS laptops):** keyboard backlight level, keyboard RGB color / mode / speed, fan mode (Silent / Balanced / Turbo) and fan RPM, via the ASUS System Control Interface driver. Volume, mic and media features work on any PC.
- Mic badge in a screen corner while muted, live preview in settings, position / size / entry animation / duration options.
- No install needed. Download `NovaHUD.exe` from Releases or run `build.bat`. The executable is unsigned, so SmartScreen will warn on first launch.
- No network connections; typed keys are never recorded.
