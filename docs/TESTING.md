# Uçtan Uca Test Kılavuzu

Bu doküman, Setup Builder'ın tüm zincirini gerçek bir kurulum/kaldırma turuyla
doğrular. Sırayı atlamayın — her adım bir öncekinin çıktısını kullanır.

> **Önemli:** Testleri tercihen bir **sanal makinede** veya en azından bir geri
> yükleme noktası aldıktan sonra yapın. Kurulum gerçekten `Program Files`'a yazar,
> gerçekten registry kaydı oluşturur.

---

## 0. Ön hazırlık

```powershell
cd D:\SetupBuilder
.\build\build-all.ps1
```

Bu komut solution'ı derler ve Engine şablonunu
`artifacts\engine\win-x64\InstallerEngine.exe` olarak yayınlar.

**Beklenen:** Hata yok. Engine boyutu ~45-60 MB (self-contained, .NET Runtime gerekmez).

---

## 1. Örnek uygulamayı yayınla

```powershell
.\samples\publish-demo.ps1
```

**Beklenen:** `samples\DemoApp\publish\` klasörü oluştu, içinde `DemoApp.exe` ve
`Assets\readme.txt` var.

---

## 2. Builder ile Setup.exe üret

```powershell
dotnet run --project src\SetupBuilder.App -c Release
```

Sekmeleri şöyle doldurun:

### Ürün
| Alan | Değer |
|---|---|
| Uygulama adı | `Demo App` |
| Yayıncı | `Ozgun Sero` |
| Sürüm | `1.4.2` |
| Ürün kodu | (otomatik gelen GUID — **not edin**, adım 6'da lazım) |
| Açıklama | `Setup Builder test uygulaması` |

### Kaynak & Kurulum
| Alan | Değer |
|---|---|
| Kaynak klasör | `D:\SetupBuilder\samples\DemoApp\publish` |
| Ana çalıştırılabilir | `DemoApp.exe` (listeden seçilmeli) |
| Varsayılan dizin | `{ProgramFiles}\{Publisher}\{ProductName}` |
| Kapsam | `PerMachine` |

### Kısayollar & Lisans
| Alan | Değer |
|---|---|
| Masaüstü kısayolu | işaretli |
| Başlat Menüsü kısayolu | işaretli |
| Başlat Menüsü klasörü | `Ozgun Sero` |
| Lisans adımını göster | işaretli |
| Lisans dosyası | `D:\SetupBuilder\samples\DemoApp\license.txt` |

### Görünüm
| Alan | Değer |
|---|---|
| Uygulama ikonu | `D:\SetupBuilder\samples\DemoApp\app.ico` |
| Vurgu rengi | `#0078D4` |

### Derleme
| Alan | Değer |
|---|---|
| Engine şablonu | `D:\SetupBuilder\artifacts\engine\win-x64\InstallerEngine.exe` |
| Çıktı | `D:\SetupBuilder\artifacts\DemoAppSetup.exe` |
| Sıkıştırma | `Brotli` |

**Setup.exe Üret**'e basın.

**Beklenen özet:**
- Dosya sayısı > 100
- Sıkıştırma oranı %30-45 arası (Brotli)
- SHA-256 dolu

> **Kontrol:** `Deflate` ile bir kez daha üretip boyutları karşılaştırın.
> Brotli belirgin şekilde küçük olmalı.

---

## 3. Kurulum turu

`artifacts\DemoAppSetup.exe` dosyasına çift tıklayın.

| # | Kontrol | Beklenen |
|---|---|---|
| 3.1 | UAC istemi | Çıkmalı (`PerMachine` olduğu için). **Reddedin** → nazik bir uyarı, çökme yok. Tekrar açıp onaylayın. |
| 3.2 | Pencere ikonu | Sol üstte `app.ico` görünmeli |
| 3.3 | Hoş geldiniz | Ad, sürüm, yayıncı doğru |
| 3.4 | Lisans | Metin okunabilir; kutu işaretlenmeden **İleri pasif** |
| 3.5 | Dizin | Varsayılan `C:\Program Files\Ozgun Sero\Demo App`; gerekli/boş alan gösteriliyor |
| 3.6 | Dizin — hata yolu | `Z:\yok` yazın → "sürücü bulunamadı"; `demo` yazın → "tam bir yol girin" |
| 3.7 | Kısayollar | İki kutu da işaretli gelmeli; düğme metni **"Kur"** olmalı |
| 3.8 | İlerleme | Çubuk ilerlerken dosya adları akmalı, pencere donmamalı |
| 3.9 | Bitiş | "Kurulum Tamamlandı" + "şimdi çalıştır" kutusu |
| 3.10 | Son | DemoApp penceresi açılmalı; **`Assets\readme : BULUNDU`** yazmalı |

---

## 4. Sistem entegrasyonu kontrolü

| # | Nerede | Beklenen |
|---|---|---|
| 4.1 | Masaüstü | `Demo App.lnk` var, ikonu doğru, çift tıklayınca açılıyor |
| 4.2 | Başlat Menüsü | `Ozgun Sero` klasörü altında kısayol var |
| 4.3 | Ayarlar > Uygulamalar | "Demo App" görünüyor; yayıncı, sürüm, boyut doğru |
| 4.4 | Kurulum dizini | `Uninstall.exe`, `install.log.json`, `app.ico`, `Assets\readme.txt` var |
| 4.5 | `install.log.json` | Dosya listesi, kısayollar, registry anahtarı dolu |

Registry'yi doğrulamak için (ürün kodunu adım 2'den alın):

```powershell
$code = '{XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX}'
Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\$code" |
    Select-Object DisplayName, DisplayVersion, Publisher, EstimatedSize, UninstallString
```

**Dikkat:** `EstimatedSize` **kilobayt** cinsindendir. Panelde gösterilen boyutla
tutarlı olmalı — bayt yazılsaydı panel saçmalardı.

---

## 5. Payload bütünlüğü testi (negatif senaryo)

Setup.exe'yi bilerek bozup nazik hata verdiğini doğrulayın:

```powershell
Copy-Item artifacts\DemoAppSetup.exe artifacts\Bozuk.exe
$fs = [IO.File]::Open("$PWD\artifacts\Bozuk.exe", 'Open', 'ReadWrite')
$fs.Seek(-2000, 'End') | Out-Null      # payload'ın ortasına denk gelir
$fs.WriteByte(0); $fs.WriteByte(0); $fs.WriteByte(0)
$fs.Close()
.\artifacts\Bozuk.exe
```

**Beklenen:** "bütünlük doğrulaması başarısız … lütfen yeniden indirin" iletisi.
Çökme veya yarım kurulum **olmamalı**.

---

## 6. Kaldırma turu

**Ayarlar > Uygulamalar > Demo App > Kaldır**

| # | Kontrol | Beklenen |
|---|---|---|
| 6.1 | Onay | "Demo App 1.4.2 kaldırılacak" |
| 6.2 | UAC | Çıkmalı ve onaylanmalı |
| 6.3 | İlerleme | Kısa bir pencere açılıp kapanmalı |
| 6.4 | Masaüstü / Başlat Menüsü | Kısayollar **ve** `Ozgun Sero` klasörü gitmiş olmalı |
| 6.5 | Kurulum dizini | Tamamen silinmiş olmalı |
| 6.6 | Ayarlar > Uygulamalar | Kayıt gitmiş olmalı |
| 6.7 | `%TEMP%` | `sbuninst_*.exe` birkaç saniye sonra kendini silmeli |

### 6.8 — Kullanıcı dosyası koruma testi (önemli)

Kaldırmadan **önce** kurulum dizinine elle bir dosya bırakın:

```powershell
"kullanici verisi" | Set-Content "C:\Program Files\Ozgun Sero\Demo App\benim-ayarlarim.txt"
```

**Beklenen:** Kaldırma sonrası klasör **duruyor** ve içinde yalnızca
`benim-ayarlarim.txt` var. Kaldırıcı yalnızca envanterdekileri siler, klasörleri
de sadece boşsa kaldırır.

---

## 7. Kullanıcıya özel kurulum (PerUser)

Builder'da **Kapsam = PerUser** ve varsayılan dizini
`{LocalAppData}\{ProductName}` yapıp yeniden üretin.

| # | Kontrol | Beklenen |
|---|---|---|
| 7.1 | Çalıştırma | **UAC istemi ÇIKMAMALI** |
| 7.2 | Kurulum yeri | `%LocalAppData%\Demo App` |
| 7.3 | Registry | `HKCU\...\Uninstall\` altında (HKLM'de değil) |
| 7.4 | Kısayollar | Yalnızca mevcut kullanıcının masaüstünde |

Bu adım, `app.manifest`'te `requireAdministrator` **yazmama** kararının
karşılığıdır — yönetici olmayan bir kullanıcı da kurabilmelidir.

---

## Sık karşılaşılan sorunlar

| Belirti | Neden | Çözüm |
|---|---|---|
| "InstallerEngine.exe şablonu bulunamadı" | Engine publish edilmemiş | `.\build\publish-engine.ps1` |
| "Ana çalıştırılabilir dosya kaynak klasörde bulunamadı" | Yol kaynak klasörün dışında veya yanlış yazılmış | ComboBox'tan seçin |
| Kısayol oluşmuyor | Kurulum yetkisi yetersiz | `PerMachine` ise yönetici olarak çalıştırın |
| Setup.exe SmartScreen uyarısı veriyor | İmzasız exe (beklenen) | Kod imzalama sertifikası ile imzalayın — **payload eklendikten SONRA** |
| Uninstall.exe silinmiyor | 1. aşama %TEMP%'e kopyalanamadı | `%TEMP%` yazma izinlerini kontrol edin |
