# Setup Builder — Özellikler

**Setup Builder**, Windows uygulamanızın yayın (publish) klasörünü tek dosyalık,
temalı ve profesyonel görünümlü bir **`Setup.exe`** kurulum paketine dönüştüren
masaüstü aracıdır. Kod yazmadan, sekmeli bir arayüzden yapılandırılır; ürettiği
kurulum dosyası hedef bilgisayarda **.NET veya başka bir bileşen gerektirmez.**

![Setup Builder ana ekranı](docs/ekran-goruntuleri/builder-01-urun.png)

---

## Öne çıkanlar

| | |
|---|---|
| **Tek dosya** | Uygulamanızın tüm dosyaları, kurulum motoru ve ayarlar tek bir `Setup.exe` içinde. |
| **Normal + Taşınabilir** | Aynı `Setup.exe` ile kullanıcı ister bilgisayara kurar, ister USB belleğe taşınabilir olarak açar. |
| **Bağımsız çalışır** | Kurulum motoru self-contained .NET 10; hedef makinede runtime gerekmez. |
| **Temalı sihirbaz** | 10 hazır tema, tam ekran arka plan görselleri, renk/yazı tipi/düğme özelleştirmesi. |
| **Tanıtım sayfası** | Kurulum sırasında uygulamanızın ekran görüntülerini altyazılarla gösterin. |
| **Temiz kaldırma** | Uninstall.exe, Ayarlar > Uygulamalar kaydı ve envantere dayalı, iz bırakmayan kaldırma. |
| **Açık kaynak** | Apache License 2.0; özellikler, lisans ve üçüncü taraf bildirimleri uygulama içinden görülebilir. |
| **Güvenli** | SHA-256 bütünlük doğrulaması, ZIP-slip koruması, hata/iptal durumunda otomatik geri alma. |

---

## 1. Ürün bilgileri

Uygulama adı, yayıncı, sürüm, açıklama ve destek adresi tek ekranda girilir.
**Ürün kodu (GUID)** kaldırma kaydının anahtarıdır; yükseltmelerde aynı kalır.
Böylece yeni sürüm eskinin üzerine kurulur.

- Sürüm biçimi doğrulaması (`1.0`, `1.0.0`, `1.0.0.0`)
- Tek tıkla yeni GUID üretimi
- Destek bağlantısı, Program Ekle/Kaldır'da "Destek" olarak görünür

## 2. Kaynak ve kurulum

![Kaynak ve kurulum ayarları](docs/ekran-goruntuleri/builder-02-kaynak-kurulum.png)

- **Kaynak klasör:** alt klasörler dahil tüm içerik pakete girer
- **Ana exe** otomatik algılanır (klasörde tek exe varsa kendiliğinden seçilir)
- **Hariç tutma kalıpları:** `*.pdb`, `logs\*` gibi joker karakterli filtreler
- **Yol jetonları:** `{ProgramFiles}`, `{ProgramFilesX86}`, `{LocalAppData}`,
  `{AppData}`, `{ProgramData}`, `{ProductName}`, `{Publisher}`. Paket
  taşınabilir kalır; yollar hedef makinede çözülür.
- **Kapsam:**
  - *PerMachine:* Program Files, HKLM, tüm kullanıcılar (yönetici izni gerekir; UAC
    otomatik istenir)
  - *PerUser:* LocalAppData, HKCU (yönetici izni gerekmez)
- **Mimari:** x64 / x86 / ARM64
- Kullanıcının dizini değiştirmesine izin verme, Program Ekle/Kaldır kaydı,
  Uninstall.exe, "şimdi çalıştır" seçeneği, üzerine yazma izni
- **Çalışan uygulamayı kapatma:** "Kur" düğmesine basıldığında kurulum
  klasöründen çalışan süreçler algılanır; kullanıcı onaylarsa önce düzgünce
  kapatılır (kaydetme şansı tanınır), 8 sn içinde kapanmazsa sonlandırılır.
  Klasör dışındaki yardımcı süreçler (ör. `AcmeTray.exe`) adla eklenebilir.
  Aynı denetim kaldırmadan önce de yapılır.

### Taşınabilir (portable) kurulum

"Sihirbazda 'Taşınabilir (portable)' kurulum seçeneği sun" kutusu işaretlenirse
**tek bir `Setup.exe`** iki şekilde kullanılabilir:

| | Normal kurulum | Taşınabilir |
|---|---|---|
| Hedef | Program Files (veya seçilen klasör) | Seçilen herhangi bir klasör, ör. USB bellek |
| Yönetici izni | Makine geneli pakette gerekir | **Gerekmez** |
| Kısayollar | Masaüstü ve Başlat Menüsü | Oluşturulmaz |
| Ayarlar > Uygulamalar kaydı | Var | Yok |
| Uninstall.exe | Var | Yok; kaldırmak için klasörü silmek yeterli |

Makine geneli bir pakette yönetici izni sihirbazın başında istenmez. Kullanıcı
"Normal kurulum"u seçtiğinde istenir; taşınabilir modu seçen kullanıcı UAC
penceresi görmez.

Taşınabilir seçildiğinde hedef aynı sayfada belirlenir ve düğme
**"Çıkar ve Çalıştır"** olur. Tanıtım, konum ve kısayol adımları atlanır;
dosyalar çıkarılır, uygulama **otomatik başlatılır** ve sihirbaz kapanır:

- **Geçici klasöre çıkar ve çalıştır** (varsayılan): `%TEMP%\<Ürün adı>`; kurmadan
  denemek için. Her çalıştırmada aynı klasör kullanılır, kopyalar birikmez.
- **Şu klasöre çıkar ve çalıştır:** ör. USB bellek. Varsayılan öneri
  `Setup.exe`'nin yanıdır; klasöre yazma izni önceden kontrol edilir.

Lisans kabulü zorunlu tutulmuşsa lisans sayfası bu akışta da gösterilir.

Komut satırından tür önceden seçilebilir:

```
Setup.exe --mode=portable
Setup.exe --mode=normal
```

## 3. Kısayollar ve lisans

![Kısayollar ve lisans](docs/ekran-goruntuleri/builder-03-kisayollar-lisans.png)

- Masaüstü ve Başlat Menüsü kısayolları (sunulsun mu / varsayılan işaretli mi)
- Başlat Menüsü klasör adı ve kısayol görünen adı
- Başlat Menüsüne **"Ürün Kaldır"** kısayolu, kendine özgü kaldırma simgesiyle
- **Lisans sözleşmesi:** `.txt` veya `.rtf`; isteğe bağlı "kabul etmeden devam edilemez"

## 4. Ekran görüntüleri (tanıtım sayfası)

![Ekran görüntüleri sekmesi](docs/ekran-goruntuleri/builder-04-ekran-goruntuleri.png)

Kurulum sihirbazına, uygulamanızı tanıtan bir galeri sayfası ekleyin:

- Birden çok görsel (PNG, JPG, BMP, GIF), her biri için altyazı
- Yukarı/aşağı düğmeleriyle sıralama (sihirbazdaki gösterim sırası)
- Sihirbazda oklar ve klavye ile gezinme
- Görsel eklenmezse sayfa hiç gösterilmez

## 5. Tema

![Tema sekmesi](docs/ekran-goruntuleri/builder-05-tema.png)

- **Düz renkli hazır temalar:** Mavi, Koyu, Kurumsal, Klasik (Wise), Kağıt
- **Görselli hazır temalar:** Gece Mavisi, Derin Mavi, Veri Ağı, Işık İzleri, Mor Ufuk
- 13 ayrı renk (üst şerit, gövde, alt şerit, birincil ve ikincil düğmeler, vurgu)
- Üst şerit görseli, tam ekran arka plan, içerik arka planı, filigran
- Görsel yerleşimi (Cover / Contain / Stretch / Center / Tile) ve karartma perdesi
- Başlık ve gövde yazı tipi, boyut
- Pencere ve üst şerit boyutları, düğme stili (sistem / düz / çerçeveli), köşe yuvarlaklığı

## 6. Görünüm

![Görünüm sekmesi](docs/ekran-goruntuleri/builder-06-gorunum.png)

- Pencere başlığı, vurgu rengi, karşılama görseli
- Uygulama simgesi (`.ico`): sihirbaz penceresi, kısayollar ve Ayarlar > Uygulamalar'da kullanılır
- **Sihirbaz dili:** Türkçe veya İngilizce

## 7. Derleme

![Derleme sekmesi](docs/ekran-goruntuleri/builder-07-derleme.png)

- **Setup.exe simgesi:** `.ico`, `.png`, `.jpg` veya `.bmp` seçin; motor
  şablonunun simgesi yerinde değiştirilir
- **Sıkıştırma:** *Deflate* (hızlı) veya *Brotli* (en küçük çıktı)
- İlerleme çubuğu, ayrıntılı günlük ve derleme özeti (dosya sayısı, boyutlar,
  sıkıştırma oranı, SHA-256)
- **Doğrula** düğmesi: derlemeden önce tüm ayarları denetler

### Proje dosyaları (`.sbproj`)

Tüm ayarlar `Projeyi Kaydet` ile `.sbproj` dosyasına yazılır. Sonraki sürümde
`Proje Aç` ile ya da komut satırından açılır ve tek tıkla yeni `Setup.exe`
üretilir:

```
SetupBuilder.exe C:\Projelerim\Uygulamam.sbproj
```

Pencere açmadan derlemek için (betiklerde ve CI'da):

```
SetupBuilder.exe --build C:\Projelerim\Uygulamam.sbproj [--log günlük.txt]
```

Çıkış kodu `0` başarılıdır; günlük varsayılan olarak `<Setup>.build.log`
dosyasına yazılır.

### Gerekli bileşenler (ön koşullar)

"Kaynak & Kurulum" sekmesinde tek tıkla seçilen hazır bileşenler:

| Grup | Bileşenler |
|---|---|
| .NET | .NET 10 / 9 / 8 Masaüstü Çalışma Zamanı, .NET 10 / 9 Çalışma Zamanı, ASP.NET Core 10 / 9 |
| Diğer | Visual C++ 2015-2022 (x64), .NET Framework 4.8, Edge WebView2, DirectX (Haziran 2010), Node.js LTS |
| Java | Eclipse Temurin JRE 21 / 25 (LTS) |
| Python | Python 3.13 / 3.14 / 3.15 (64 bit) — sürüm seçilebilir |

- Kurulum sırasında hedef bilgisayarda denetlenir; sihirbaz durumlarını
  "✓ Yüklü" / "⬇ İndirilecek" olarak gösterir
- Eksik olanlar **resmî adresinden arka planda indirilir** (ilerleme ve MB
  göstergesiyle, bağlantı hatasında 3 kez yeniden denenir) ve sessizce kurulur;
  Setup.exe'nin boyutu büyümez
- .NET bağlantıları kanalın her zaman en son yamasını indirir
- Kullanıcıya özel kurulumda yönetici isteyen bileşen için yalnızca o kurucuya
  UAC onayı sorulur; Python kullanıcıya kurulduğu için izin gerektirmez
- Kurulumdan sonra bileşenin gerçekten algılandığı denetlenir; algılanmazsa
  kurulum geri alınır
- Sessiz kurulumda (`/silent`) da çalışır; taşınabilir modda atlanır

### Kurulum komutları

"Kaynak & Kurulum" sekmesindeki **Komutlar** bölümü:

- **Kurulum sonrası komutlar:** dosyalar, kısayollar ve kayıt yazıldıktan sonra
  sırayla çalışır (ör. `Uygulama.exe --register` ile bağlam menüsü/COM kaydı).
  `{InstallDir}` jetonu kurulum klasörüne çözülür.
- **Kaldırma öncesi komutlar:** dosyalar silinmeden önce çalışır (ör.
  `--unregister`). Envantere kopyalanır; kurulum sonrası bir komut başarısız
  olup kurulum geri alınırken de çalıştırılır.
- Her komut için zaman aşımı ve "hata olursa yok say" seçeneği.

### Manifest ile ek özellikler

Arayüzü olmayan ama `.sbproj` içindeki `manifest` bölümünde tanımlanabilen
özellikler (Builder bunları kaydederken korur):

- **Elle tanımlı ön koşullar (`prerequisites`):** hazır listede olmayan
  bileşenler (ör. WinFsp) kayıt defteri ya da klasörle denetlenir; pakete gömülü
  kurulum dosyasıyla veya `downloadUrl` ile indirilerek kurulur (`.msi`
  desteklenir, isteğe bağlı `downloadSha256` doğrulaması).
- **Özel yapılandırma sayfası (`customConfig`):** sihirbazda kullanıcıdan alan
  değerleri (ör. API anahtarı) alır; doğrulama deseni, zorunlu alan, "sonra
  gireceğim" seçeneği ve yardım bağlantısı desteklenir. Değerler hedef JSON
  dosyasına yazılır; istenen alanlar Windows DPAPI ile şifrelenir.
- **Windows ile başlat:** "Kısayollar & Lisans" sekmesinden açılır; ek görevler
  sayfasında seçenek olarak sunulur, `HKCU\...\Run` kaydı kaldırmada silinir.
- **Eski kapatma kancası (`preUninstallArguments`):** kaldırmadan önce çalışan
  uygulamaya kapatma argümanı gönderir (ör. sanal diski ayırma), kapanmasını
  bekler.

### Yayın & Güncelleme sekmesi

- **Kod imzalama:** Setup.exe (ve web paketi) derlemeden sonra signtool ile
  Authenticode imzalanır; .pfx dosyası + parola ya da depodaki sertifikanın
  parmak izi (EV/donanım anahtarı), RFC 3161 zaman damgası. signtool Windows
  SDK'da otomatik bulunur. Parola proje dosyasına yazılmaz; `--build` ile
  `SETUPBUILDER_SIGN_PASSWORD` ortam değişkeninden okunur. İmza payload'un
  arkasına eklenir; motor paketi imzalı dosyada da bulur, bütünlük korunur.
- **Web kurulum paketi:** tam Setup.exe'nin yanında dosya içermeyen küçük bir
  `<ad>-Web.exe` üretilir. Kurulum sırasında tam paketi verilen https adresinden
  indirir (`{version}`/`{file}` yer tutucuları), SHA-256 ve ürün/sürüm eşleşmesini
  doğrular, dosyaları oradan kurar. Sessiz ve taşınabilir kurulumda da çalışır.
- **Otomatik güncelleme:** kaynak GitHub deposu (en son yayın, dosya kalıbı ile)
  ya da bir JSON akışı. Güncelleyici kurulum klasöründeki `Uninstall.exe --update`:
  yeni sürüm varsa sorar, indirir, SHA-256 doğrular (GitHub dosya özeti ya da
  `SHA256SUMS.txt`) ve kurulumu başlatır. İsteğe bağlı "Güncelleştirmeleri
  Denetle" Başlat Menüsü kısayolu ve oturum açılışında arka planda denetim.

### Sürüm yükseltme

Aynı Ürün Kodu ile kurulmuş önceki sürüm otomatik algılanır: karşılama sayfası
"1.0 kurulu → 1.1'e yükseltilecek" (ya da onarım) bilgisini gösterir, kurulum
mevcut klasöre yapılır ve yeni sürümde artık bulunmayan eski dosyalar,
kısayollar ve kayıtlar temizlenir. Daha yeni bir sürüm kuruluysa kurulum durur
(çıkış kodu 1638); "Kaynak & Kurulum" sekmesinden sürüm düşürmeye izin
verilebilir. Ön koşullar dosyalardan önce kurulur; bir bileşen kurulamazsa
eski sürüme dokunulmaz.

### Hakkında penceresi

Sağ üstteki **Hakkında** düğmesi, üç sekmeli bir pencere açar:

- **Özellikler:** uygulamanın yeteneklerinin özeti
- **Lisans (Apache 2.0):** Türkçe kısa açıklama ve bağlayıcı İngilizce lisans metni
- **Üçüncü Taraf Yazılımlar:** kullanılan açık kaynak bileşenler ve lisansları

| | |
|---|---|
| ![Hakkında: özellikler](docs/ekran-goruntuleri/hakkinda-1-ozellikler.png) | ![Hakkında: lisans](docs/ekran-goruntuleri/hakkinda-2-lisans.png) |
| ![Hakkında: üçüncü taraf](docs/ekran-goruntuleri/hakkinda-3-ucuncu-taraf.png) | |

---

## Son kullanıcının gördüğü kurulum sihirbazı

| | |
|---|---|
| ![Hoş geldiniz](docs/ekran-goruntuleri/setup-01-hosgeldiniz.png) | ![Kurulum türü](docs/ekran-goruntuleri/setup-02-kurulum-turu-normal.png) |
| **Hoş geldiniz:** ürün adı, sürüm, yayıncı, açıklama | **Kurulum türü:** normal ya da taşınabilir |
| ![Tanıtım](docs/ekran-goruntuleri/setup-03-tanitim.png) | ![Lisans](docs/ekran-goruntuleri/setup-04-lisans.png) |
| **Tanıtım:** altyazılı ekran görüntüsü galerisi | **Lisans:** .txt veya .rtf, isteğe bağlı kabul zorunluluğu |
| ![Konum](docs/ekran-goruntuleri/setup-05-konum-normal.png) | ![Taşınabilir konum](docs/ekran-goruntuleri/setup-05-konum-portable.png) |
| **Konum:** klasör seçimi, gerekli ve boş alan kontrolü | **Taşınabilir konum:** varsayılan olarak Setup.exe'nin yanı |
| ![Ek görevler](docs/ekran-goruntuleri/setup-06-ek-gorevler.png) | ![Kuruluyor](docs/ekran-goruntuleri/setup-07-kuruluyor.png) |
| **Ek görevler:** masaüstü ve Başlat Menüsü kısayolları | **Kuruluyor:** canlı ilerleme, istenirse iptal ve geri alma |
| ![Tamamlandı](docs/ekran-goruntuleri/setup-08-tamamlandi-normal.png) | ![Taşınabilir tamamlandı](docs/ekran-goruntuleri/setup-08-tamamlandi-portable.png) |
| **Tamamlandı:** "şimdi çalıştır" seçeneği | **Taşınabilir:** dosyaların açıldığı klasör bilgisi |

### Kurulum motorunun yaptıkları

1. Paket bütünlüğünü SHA-256 ile doğrular (bozuk indirmeyi yakalar)
2. Gerekirse yönetici izni ister (UAC)
3. Dosyaları çıkarır, zaman damgalarını korur
4. `Uninstall.exe`, kısayollar ve Ayarlar > Uygulamalar kaydını oluşturur (normal mod)
5. Yapılan her şeyi `install.log.json` envanterine yazar

Herhangi bir adım başarısız olursa ya da kullanıcı iptal ederse **o ana kadar
yapılan her şey geri alınır.** Yarım kurulum kalmaz.

### Kaldırma

- Ayarlar > Uygulamalar, Başlat Menüsü'ndeki "Kaldır" kısayolu veya `Uninstall.exe`
- Sessiz kaldırma: `Uninstall.exe --uninstall /silent`
  (Ayarlar'a `QuietUninstallString` olarak da yazılır)
- Yalnızca kurulumun oluşturduğu dosyalar silinir; kullanıcının sonradan
  eklediği dosyalar (ayarlar, kayıtlar) korunur
- Çalışan exe kendini silemediği için kaldırıcı kendini geçici klasöre kopyalayıp
  oradan çalışır; iş bitince kendini de temizler

### Komut satırı

| Komut | Açıklama |
|---|---|
| `Setup.exe --mode=normal` | Normal kurulumu önceden seçer |
| `Setup.exe --mode=portable` | Taşınabilir kurulumu önceden seçer |
| `Setup.exe /silent [--dir=<klasör>]` | Sessiz kurulum |
| `Uninstall.exe --uninstall` | Kaldırma sihirbazı |
| `Uninstall.exe --uninstall /silent` | Sessiz kaldırma |
| `Uninstall.exe --update` | Güncellemeleri denetle (sonucu her durumda bildirir) |
| `Uninstall.exe --update --background` | Yalnızca yeni sürüm varsa sorar |
| `Uninstall.exe --update /silent` | Sormadan indirir ve sessiz kurar |

Setup.exe'nin çıkış kodları: `0` başarılı, `1223` iptal, `1603` hata, `5` yönetici
izni reddedildi, `1638` daha yeni sürüm zaten kurulu.

Kurulum yönetici olarak çalıştıysa "şimdi çalıştır" seçeneği uygulamayı
standart kullanıcı oturumunda başlatır (yönetici olarak açılmaz).

### Yayın (GitHub Releases)

`v*` etiketi gönderildiğinde `.github/workflows/release.yml`,
`build/release-packages.ps1` ile iki tek EXE üretip release oluşturur:

- `SetupBuilder-<sürüm>-Setup.exe`: kendi motoruyla hazırlanmış kurulum paketi
- `SetupBuilder-<sürüm>-Portable.exe`: motor şablonu, kaldırma simgesi ve
  temalar içine gömülü, kurulum gerektirmeyen tek dosya
- `SHA256SUMS.txt`

---

## Teknik özet

- **Builder:** WPF + MVVM (CommunityToolkit.Mvvm), .NET 10
- **Kurulum motoru:** WinForms, .NET 10, self-contained tek dosya
- **Paket biçimi:** `[ Motor PE ][ ZIP/Brotli payload ][ 64 baytlık footer ]`
- **Uninstall.exe:** ayrı derleme değil; Setup.exe'nin payload'dan önceki dilimi
- Yüksek DPI (PerMonitorV2) desteği
- Ayrıntılar: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)

## Sistem gereksinimleri

- Windows 10 / 11 (x64)
- Builder ve üretilen Setup.exe için ek bileşen gerekmez

## Lisans

Setup Builder, **Apache License 2.0** ile lisanslanmıştır. Ticari veya kişisel
amaçla kullanabilir, değiştirebilir ve dağıtabilirsiniz. Lisans metni `LICENSE`,
telif bildirimi `NOTICE` dosyasındadır.

Kullanılan üçüncü taraf bileşenlerin tamamı MIT lisanslıdır:

| Bileşen | Lisans | Kullanım |
|---|---|---|
| CommunityToolkit.Mvvm 8.4.0 | MIT | Builder MVVM altyapısı |
| .NET Runtime 10 | MIT | Builder ve kurulum motoru (self-contained) |
| Windows Presentation Foundation | MIT | Builder arayüzü |
| Windows Forms | MIT | Kurulum sihirbazı ve kaldırıcı |

Ayrıntılar ve lisans metinleri: `THIRD-PARTY-NOTICES.txt`.

## Bilinen sınırlamalar

- Kod imzalama için bir sertifika gerekir; SmartScreen itibarı sertifikaya zamanla bağlanır.
- Uninstall.exe imzasızdır (Setup.exe'nin dilimi olduğu için imzası taşınamaz).
- Onarma ve değiştirme (Repair/Modify) desteklenmez.
- Paket başına tek sihirbaz dili.
