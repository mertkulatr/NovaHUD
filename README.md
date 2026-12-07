# TufKeys

ASUS TUF (ve diğer ASUS) laptoplardaki **ses kısma / ses açma** ve **mikrofon açma / kapama** tuşlarını tam çalışır hâle getiren, her basışta **animasyonlu bir ekran göstergesi** gösteren küçük bir Windows uygulaması.

ASUS TUF Gaming A15 (FA507NU, RTX 4050) üzerinde, Windows 10'da test edildi.

*English summary at the bottom.*

## Özellikler

- **Ses tuşları:** Ses her basışta %2 artar / azalır (adım ayarlanabilir). Windows'un kendi ses göstergesi yerine ekranın alt ortasında koyu, yuvarlak bir gösterge çıkar:
  - sarı-turuncu çubuk yeni seviyeye kayarak ilerler, yüzde sayarak değişir,
  - hoparlör simgesindeki dalgalar ses seviyesine göre 0–3 arası görünür,
  - ses kapatıldığında kırmızı bir çarpı çizilir ve "Sessiz" yazar.
- **Mikrofon tuşu:**
  - kapatınca mikrofonun üstüne kırmızı bir çizgi çizilir, gösterge hafifçe sallanır, "Mikrofon kapalı" yazar,
  - açınca simge yeşile döner, çevresine yayılan bir halka çıkar, "Mikrofon açık" yazar,
  - bilgisayardaki tüm aktif mikrofonlar birlikte kapatılır / açılır.
- Mikrofon başka bir yerden (ör. Windows ayarları) kapatılıp açılsa da gösterge çıkar.
- Gösterge pencereye odaklanmaz, tıklamalar içinden geçer; oyun ya da yazı yazarken araya girmez.
- Sistem tepsisinde çalışır; "Windows ile başlat" seçeneği vardır.
- Ek kurulum gerekmez: Windows 10 / 11 ile gelen .NET Framework 4 yeterlidir.

## Kurulum

1. [Releases](../../releases) sayfasından `TufKeys.exe` dosyasını indirin.
2. Kalıcı bir klasöre koyun (ör. `Belgeler\TufKeys`). "Windows ile başlat" bu konumu kullanır, sonradan taşırsanız seçeneği kapatıp yeniden açın.
3. Çift tıklayıp çalıştırın. Saatin yanında sarı bir hoparlör simgesi belirir.

> **"Windows bilgisayarınızı korudu" uyarısı:** Program dijital olarak imzalı olmadığı için SmartScreen ilk açılışta bu uyarıyı gösterir. **Ek bilgi → Yine de çalıştır** deyin. İndirilen dosyaya güvenmek istemiyorsanız aşağıdaki gibi kaynak koddan kendiniz derleyebilirsiniz.

## Kaynak koddan derleme

Visual Studio gerekmez. Depoyu indirip `build.bat` dosyasına çift tıklayın; Windows'ta yüklü gelen C# derleyicisi (`csc.exe`) ile `TufKeys.exe` oluşturulur.

Elle derlemek isterseniz:

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:TufKeys.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll TufKeys.cs
```

## Kullanım

| Ne | Nasıl |
|---|---|
| Ayarlar | Tepsi simgesine çift tıklayın |
| O anki ses seviyesini göster | Tepsi simgesine tek tıklayın |
| Mikrofonu aç / kapat, çıkış | Tepsi simgesine sağ tıklayın |

**Ayarlar penceresinde:**

- **Tuşu öğren:** Mikrofon tuşunuz kendiliğinden algılanmıyorsa basın, ardından mikrofon tuşuna basın (Esc = iptal). Ctrl / Alt / Shift / Win ile yapılan kombinasyonlar da atanabilir.
- **Ses adımı (%):** 1–10 arası.
- **Gösterge konumu:** Alt orta veya üst orta.
- **Windows ile başlat**
- **Tuş testi:** Pencere açıkken basılan tuşların kodlarını gösterir; mikrofon tuşunuzun ne gönderdiğini anlamak için kullanın.

## Mikrofon tuşu nasıl algılanıyor?

Laptop üreticileri bu tuşu farklı şekillerde gönderir. TufKeys üç yolu da dinler:

1. **ASUS sinyali (ASUS laptoplar):** Birçok ASUS modelinde mikrofon tuşu klavye tuşu olarak değil, ASUS'un sistem sinyali (`AsusAtkWmiEvent`, kod `0x7C`) olarak gelir. Bunun için **ASUS System Control Interface** sürücüsünün yüklü olması gerekir (ASUS'un destek sayfasında ya da MyASUS / Armoury Crate ile gelir). ASUS yazılımı mikrofonu zaten kendisi değiştiriyorsa TufKeys ikinci kez değiştirmez, yalnızca animasyonu gösterir.
2. **Windows mikrofon komutu (APPCOMMAND):** Bazı klavyeler mikrofon tuşunu standart Windows komutu olarak gönderir. Ayarlardan kapatılabilir.
3. **Klavye tuşu:** Tuş normal bir tuş kodu gönderiyorsa (ör. F20) Ayarlar → **Tuşu öğren** ile atayın.

## Sorun giderme

- **Gösterge çıkmıyor, Windows'un kendi ses göstergesi çıkıyor:** Önde **yönetici olarak çalışan** bir pencere (ör. Görev Yöneticisi, bazı oyun başlatıcıları) varken Windows, normal programların tuşları yakalamasına izin vermez. Bu durumda Windows'un kendi göstergesi görünür; ses yine çalışır.
- **Tam ekran oyunlarda gösterge görünmüyor:** "Özel tam ekran" (exclusive fullscreen) modundaki oyunlarda hiçbir pencere oyunun üstüne çıkamaz. Oyunu "Kenarlıksız pencere" (borderless) moduna almak sorunu çözer.
- **Mikrofon tuşu çalışmıyor:** Ayarlar'ı açın, mikrofon tuşuna basın ve `%APPDATA%\TufKeys\log.txt` dosyasına bakın:
  - `ASUS olayı: 0x..` satırı varsa ama kod `0x7C` değilse, bir [issue](../../issues) açıp kodu yazın.
  - Hiçbir şey görünmüyorsa ASUS System Control Interface sürücüsünü kurun veya "Tuşu öğren"i deneyin.
- **Ses aygıtı testi:** `TufKeys.exe --test sonuc.txt` komutu hoparlör ve mikrofon durumunu dosyaya yazar ve kapanır.

## Kaldırma

1. Ayarlar → **Windows ile başlat** işaretini kaldırın.
2. Tepsi simgesi → **Çıkış**.
3. `TufKeys.exe` dosyasını ve `%APPDATA%\TufKeys` klasörünü (ayarlar ve günlük) silin.

## Gizlilik

- TufKeys internete bağlanmaz, hiçbir veri göndermez.
- Ses tuşlarını yakalamak için klavyeyi dinler, ama **harf tuşlarını hiçbir yere kaydetmez**. Günlük dosyasına (`%APPDATA%\TufKeys\log.txt`) yalnızca ses / medya tuşları, F13–F24 ve ASUS sinyalleri yazılır.
- Ayarlar penceresindeki "Tuş testi" listesi yalnızca bellekte tutulur ve pencere kapanınca silinir.
- Klavyeyi dinlediği için bazı antivirüs programları uyarı verebilir. Kaynak kodun tamamı `TufKeys.cs` dosyasındadır.

## Lisans

[MIT](LICENSE)

---

## English

**TufKeys** makes the volume and microphone-mute keys on ASUS (TUF) laptops fully work on Windows 10/11 and shows an animated on-screen display for each press: a sliding volume bar with speaker waves and a mute cross, and a microphone icon that gets an animated slash when muted or a green pulse when unmuted.

- No install needed. It uses the .NET Framework 4 that ships with Windows. Download `TufKeys.exe` from Releases, or run `build.bat` to compile it from source.
- The ASUS mic key is read from the `AsusAtkWmiEvent` WMI event (code `0x7C`), which requires the *ASUS System Control Interface* driver. A standard `APPCOMMAND` mic toggle and any custom key (Settings → *Tuşu öğren* / "learn key") are also supported.
- Double-click the tray icon for settings: volume step, OSD position, start with Windows, and a key tester.
- The executable is unsigned, so SmartScreen will warn on first launch.
- It makes no network connections and does not record typed keys.
