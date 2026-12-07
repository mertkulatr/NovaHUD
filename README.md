# TufKeys

ASUS TUF (ve diğer ASUS) laptoplardaki **ses kısma / ses açma** ve **mikrofon açma / kapama** tuşlarını tam çalışır hâle getiren, her basışta **gaming tarzı animasyonlu bir ekran göstergesi** gösteren küçük bir Windows uygulaması. Renkler, gösterge stilleri ve animasyonlar ayarlardan özelleştirilebilir.

ASUS TUF Gaming A15 (FA507NU, RTX 4050) üzerinde, Windows 10'da test edildi.

*English summary at the bottom.*

![Ayarlar penceresi](docs/ayarlar-tema.png)

## Gösterge stilleri

| Ses | |
|---|---|
| ![Neon çubuk](docs/ses-cubuk.png) | ![LED segment](docs/ses-led.png) |
| **Neon Çubuk** | **LED Segment** |
| ![Dairesel](docs/ses-dairesel.png) | ![Ekolayzer](docs/ses-ekolayzer.png) |
| **Dairesel** | **Ekolayzer** (çubuklar canlı oynar) |

| Mikrofon | |
|---|---|
| ![Nabız](docs/mik-nabiz-kapali.png) | ![Radar](docs/mik-radar-acik.png) |
| **Nabız**: açılınca halka yayılır, kapanınca sallanır | **Radar**: dönen tarama ve sinyal çubukları |
| ![Glitch](docs/mik-glitch-acik.png) | ![Dalga](docs/mik-dalga-acik.png) |
| **Glitch**: RGB kayması ve bozulma efekti | **Dalga**: canlı ses dalgası, kapanınca düz çizgi |

| Temalar ve panel şekilleri | |
|---|---|
| ![Neon Mavi, kapsül](docs/tema-neon.png) | ![Mor Plazma, keskin](docs/tema-plasma.png) |

## Özellikler

- **Ses tuşları:** Ses her basışta %2 artar / azalır (adım 1–10 arası ayarlanabilir). Windows'un kendi ses göstergesinin yerine TufKeys göstergesi çıkar.
- **Mikrofon tuşu:** Bilgisayardaki tüm aktif mikrofonları birlikte kapatır / açar. Mikrofon başka bir yerden (ör. Windows ayarları) değiştirilse de gösterge çıkar.
- **Mikrofon rozeti:** Mikrofon kapalıyken ekran köşesinde hafifçe yanıp sönen küçük bir simge kalır, açınca kaybolur.
- **Özelleştirme:**
  - 8 renk teması: TUF Sarı, Neon Mavi, Mor Plazma, Kızıl Alev, Toksik Yeşil, Buz, sürekli renk değiştiren **RGB Dalga** ve kendi iki renginizle **Özel**
  - 4 ses göstergesi stili, 4 mikrofon animasyonu stili
  - Panel şekli: HUD (kesik köşe), Kapsül, Keskin
  - Efektler: neon parlama, tarama çizgileri, köşe çerçeveleri, arka plan opaklığı
  - Sessiz rengi, mikrofon açık / kapalı renkleri
  - Konum (alt orta, üst orta, sağ üst, sol üst), boyut (küçük / normal / büyük)
  - Giriş animasyonu (kayma, büyüme, açılma), ekranda kalma süresi (1–5 sn)
- Ayarlar penceresindeki **canlı önizleme** yaptığınız her değişikliği anında gösterir. **Ekranda dene** düğmesi gerçek göstergeyi ekranda gösterir.
- Gösterge pencereye odaklanmaz, tıklamalar içinden geçer; oyun ya da yazı yazarken araya girmez.
- Sistem tepsisinde çalışır; "Windows ile başlat" seçeneği vardır.
- Ek kurulum gerekmez: Windows 10 / 11 ile gelen .NET Framework 4 yeterlidir.

## Kurulum

1. [Releases](../../releases) sayfasından `TufKeys.exe` dosyasını indirin.
2. Kalıcı bir klasöre koyun (ör. `Belgeler\TufKeys`). "Windows ile başlat" bu konumu kullanır; sonradan taşırsanız seçeneği kapatıp yeniden açın.
3. Çift tıklayıp çalıştırın. Saatin yanında tema renginde bir hoparlör simgesi belirir.

> **"Windows bilgisayarınızı korudu" uyarısı:** Program dijital olarak imzalı olmadığı için SmartScreen ilk açılışta bu uyarıyı gösterir. **Ek bilgi → Yine de çalıştır** deyin. İndirilen dosyaya güvenmek istemiyorsanız aşağıdaki gibi kaynak koddan kendiniz derleyebilirsiniz.

## Kaynak koddan derleme

Visual Studio gerekmez. Depoyu indirip `build.bat` dosyasına çift tıklayın; Windows'ta yüklü gelen C# derleyicisi (`csc.exe`) ile `TufKeys.exe` oluşturulur.

Elle derlemek isterseniz:

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:TufKeys.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll src\*.cs
```

### Kaynak kod düzeni

| Dosya | İçerik |
|---|---|
| `src/App.cs` | Tepsi simgesi, klavye kancası, ASUS sinyali, ses / mikrofon eylemleri |
| `src/OsdRenderer.cs` | Göstergenin tüm çizimi ve animasyonları (stiller burada) |
| `src/OsdWindows.cs` | Saydam gösterge penceresi ve mikrofon rozeti |
| `src/SettingsForm.cs`, `src/Controls.cs` | Koyu temalı ayarlar penceresi ve özel kontroller |
| `src/Settings.cs` | Ayarlar ve renk temaları |
| `src/Native.cs` | Windows ses API'si ve Win32 çağrıları |
| `src/Gfx.cs` | Çizim yardımcıları |
| `src/Shots.cs` | `TufKeys.exe --shots klasör` ile README ekran görüntülerini üretir |

## Kullanım

| Ne | Nasıl |
|---|---|
| Ayarlar | Tepsi simgesine çift tıklayın |
| O anki ses seviyesini göster | Tepsi simgesine tek tıklayın |
| Mikrofonu aç / kapat, çıkış | Tepsi simgesine sağ tıklayın |

Ayarlar penceresinin bölümleri:

- **Tema:** renk teması, özel renkler, panel şekli, efektler, arka plan opaklığı
- **Ses:** gösterge stili, ses adımı, sessiz rengi
- **Mikrofon:** animasyon stili, açık / kapalı renkleri, kapalıyken ekran rozeti ve köşesi
- **Tuşlar:** mikrofon tuşu atama (**Tuşu öğren**), ASUS / Windows sinyallerini dinleme, tuş testi
- **Genel:** konum, boyut, giriş animasyonu, ekranda kalma süresi, Windows ile başlat, varsayılana döndür

Ayarlar `%APPDATA%\TufKeys\ayarlar.ini` dosyasında tutulur ve değiştirdiğiniz anda kaydedilir.

## Mikrofon tuşu nasıl algılanıyor?

Laptop üreticileri bu tuşu farklı şekillerde gönderir. TufKeys üç yolu da dinler:

1. **ASUS sinyali (ASUS laptoplar):** Birçok ASUS modelinde mikrofon tuşu klavye tuşu olarak değil, ASUS'un sistem sinyali (`AsusAtkWmiEvent`, kod `0x7C`) olarak gelir. Bunun için **ASUS System Control Interface** sürücüsünün yüklü olması gerekir (ASUS'un destek sayfasında ya da MyASUS / Armoury Crate ile gelir). ASUS yazılımı mikrofonu zaten kendisi değiştiriyorsa TufKeys ikinci kez değiştirmez, yalnızca animasyonu gösterir.
2. **Windows mikrofon komutu (APPCOMMAND):** Bazı klavyeler mikrofon tuşunu standart Windows komutu olarak gönderir.
3. **Klavye tuşu:** Tuş normal bir tuş kodu gönderiyorsa (ör. F20) Ayarlar → Tuşlar → **Tuşu öğren** ile atayın.

## Sorun giderme

- **Gösterge çıkmıyor, Windows'un kendi ses göstergesi çıkıyor:** Önde **yönetici olarak çalışan** bir pencere (ör. Görev Yöneticisi, bazı oyun başlatıcıları) varken Windows, normal programların tuşları yakalamasına izin vermez. Bu durumda Windows'un kendi göstergesi görünür; ses yine çalışır.
- **Tam ekran oyunlarda gösterge görünmüyor:** "Özel tam ekran" (exclusive fullscreen) modundaki oyunlarda hiçbir pencere oyunun üstüne çıkamaz. Oyunu "Kenarlıksız pencere" (borderless) moduna almak sorunu çözer.
- **Mikrofon tuşu çalışmıyor:** Ayarlar → Tuşlar sayfasını açın, mikrofon tuşuna basın ve `%APPDATA%\TufKeys\log.txt` dosyasına bakın:
  - `ASUS olayı: 0x..` satırı varsa ama kod `0x7C` değilse, bir [issue](../../issues) açıp kodu yazın.
  - Hiçbir şey görünmüyorsa ASUS System Control Interface sürücüsünü kurun veya "Tuşu öğren"i deneyin.
- **Ses aygıtı testi:** `TufKeys.exe --test sonuc.txt` komutu hoparlör ve mikrofon durumunu dosyaya yazar ve kapanır.

## Kaldırma

1. Ayarlar → Genel → **Windows ile başlat** işaretini kaldırın.
2. Tepsi simgesi → **Çıkış**.
3. `TufKeys.exe` dosyasını ve `%APPDATA%\TufKeys` klasörünü (ayarlar ve günlük) silin.

## Gizlilik

- TufKeys internete bağlanmaz, hiçbir veri göndermez.
- Ses tuşlarını yakalamak için klavyeyi dinler, ama **harf tuşlarını hiçbir yere kaydetmez**. Günlük dosyasına (`%APPDATA%\TufKeys\log.txt`) yalnızca ses / medya tuşları, F13–F24 ve ASUS sinyalleri yazılır.
- Ayarlar penceresindeki "Tuş testi" listesi yalnızca bellekte tutulur ve pencere kapanınca silinir.
- Klavyeyi dinlediği için bazı antivirüs programları uyarı verebilir. Kaynak kodun tamamı `src` klasöründedir.

## Lisans

[MIT](LICENSE)

---

## English

**TufKeys** makes the volume and microphone-mute keys on ASUS (TUF) laptops fully work on Windows 10/11 and shows a gaming-style animated on-screen display for each press.

- **Customizable:** 8 color themes (including an animated RGB theme and a custom two-color theme), 4 volume styles (neon bar, LED segments, ring gauge, live equalizer), 4 mic animations (pulse, glitch, radar, waveform), 3 panel shapes, glow / scanline / bracket effects, OSD position, size, entry animation and duration. The settings window has a live preview.
- **Mic badge:** a small blinking icon stays in a screen corner while the microphone is muted.
- No install needed. It uses the .NET Framework 4 that ships with Windows. Download `TufKeys.exe` from Releases, or run `build.bat` to compile `src\*.cs`.
- The ASUS mic key is read from the `AsusAtkWmiEvent` WMI event (code `0x7C`), which requires the *ASUS System Control Interface* driver. A standard `APPCOMMAND` mic toggle and any custom key (Settings → Tuşlar → *Tuşu öğren* / "learn key") are also supported.
- The executable is unsigned, so SmartScreen will warn on first launch.
- It makes no network connections and does not record typed keys.
