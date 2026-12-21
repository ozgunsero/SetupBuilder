# Mimari Genel Bakış

## Projeler

| Proje | Tür | TFM | Rolü |
|---|---|---|---|
| `SetupBuilder.Core` | Sınıf kütüphanesi | `net10.0` | Manifest şeması, payload biçimi, doğrulama. UI'dan bağımsız. |
| `SetupBuilder.App` | WPF (MVVM) | `net10.0-windows` | Geliştirici arayüzü; `Setup.exe` üretir. |
| `SetupBuilder.Engine` | WinForms | `net10.0-windows` | Son kullanıcı sihirbazı; self-contained + single-file yayınlanır. |

Bağımlılık yönü tek yönlüdür: `App → Core ← Engine`.
Core hiçbir UI kütüphanesine referans vermez; böylece Engine'in trim edilmiş
yayınında gereksiz yük oluşmaz.

## Setup.exe binary düzeni

```
+------------------------------------------+  0
| InstallerEngine.exe (PE görüntüsü)       |
+------------------------------------------+  <- PayloadOffset
| ZIP payload                              |
|   manifest.json                          |
|   files/...       (kaynak klasör aynası) |
|   assets/...      (ikon, lisans, banner) |
+------------------------------------------+  <- PayloadOffset + PayloadLength
| 64 baytlık footer                        |
+------------------------------------------+  EOF
```

### Footer düzeni (little-endian, 64 bayt)

| Ofset | Boyut | Alan |
|---|---|---|
| 0  | 8  | Magic `"SBPAYL01"` (ASCII) |
| 8  | 8  | `PayloadOffset` (int64) |
| 16 | 8  | `PayloadLength` (int64) |
| 24 | 32 | Payload'ın SHA-256 özeti |
| 56 | 4  | `FooterVersion` (int32) |
| 60 | 4  | `Compression` (0=Deflate, 1=Brotli) |

Windows PE yükleyicisi dosya sonundaki fazla baytları yok sayar; bu yüzden
exe hem normal çalışır hem de kendi payload'ını okuyabilir.

`Compression` neden manifest'te değil de footer'da? Çünkü `manifest.json` arşivin
**içinde** durur — arşivi açabilmek için sıkıştırma biçimini önceden bilmek gerekir.

## Sıkıştırma modları

| Mod | ZIP girdileri | Dış katman | Not |
|---|---|---|---|
| `Deflate` | Deflate (SmallestSize) | yok | Arşiv herhangi bir zip aracıyla açılır; hata ayıklaması kolay, açılma hızlı. |
| `Brotli` | Stored | tüm ZIP tek blok Brotli q11 | Dosyalar arası tekrarı paylaştığı için oran belirgin daha iyi. Açarken geçici dosyaya çözülür. |

Her ikisi de .NET içinde yerleşiktir; harici NuGet bağımlılığı yoktur (trim güvenli).

> **Not:** Payload eklemek Authenticode imzasını geçersiz kılar.
> Kod imzalama yapılacaksa **payload eklendikten sonra** imzalanmalıdır.

## Yol jetonları

Kurulum yolları Builder makinesine sabitlenmez; `{ProgramFiles}`,
`{LocalAppData}`, `{ProductName}` gibi jetonlarla saklanır ve hedef makinede
`PathTokens.Expand` ile çözümlenir.

## Şema uyumluluğu

- Alan **eklemek** geriye dönük uyumludur.
- Alan **silmek / yeniden adlandırmak** `SchemaVersion` artışı gerektirir.
- Engine, desteklediğinden büyük bir `schemaVersion` görürse kurulumu reddeder.

## Trim / AOT güvenliği

Engine `PublishTrimmed` ile yayınlanacağı için JSON serileştirme
**kaynak üreteci** (`ManifestJsonContext`) üzerinden yapılır. Yansıma tabanlı
`JsonSerializer.Serialize(obj)` aşırı yüklemeleri bu çözümde kullanılmaz.


## Uninstall.exe nasıl üretilir?

Ayrı bir kaldırıcı projesi **yoktur**. Çalışan Setup.exe'nin ilk `PayloadOffset`
baytı, payload eklenmeden önceki Engine'in tam kopyasıdır:

```
[ Engine PE ][ payload ][ footer ]
 \__________/
  Uninstall.exe olarak kopyalanan dilim
```

Bu dilim kurulum dizinine `Uninstall.exe` olarak yazılır. Payload'ı yoktur; zaten
`--uninstall` anahtarıyla çağrıldığı için payload aramaz, doğrudan
`install.log.json` envanterini okur.

### İki aşamalı kaldırma (çalışan exe kendini silemez)

| Aşama | Nerede | Ne yapar |
|---|---|---|
| 1 | `<kurulum dizini>\Uninstall.exe` | Onay alır, kendini `%TEMP%`'e kopyalar, kopyayı `--source "<kurulum dizini>"` ile (gerekiyorsa `runas` ile) başlatır, çıkar |
| 2 | `%TEMP%\sbuninst_*.exe` | Kurulum dizini artık kilitli değil: registry → kısayollar → dosyalar → klasörler sırasıyla siler, sonunda kendini silmesi için ayrı bir `cmd` süreci bırakır |

### Kaldırma ilkesi

Kaldırıcı **hiçbir şeyi tahmin etmez**. Yalnızca `install.log.json`'da listelenen
öğeleri siler, klasörleri de yalnızca **boşsa** kaldırır. Böylece kullanıcının
kurulum dizinine sonradan eklediği ayar/veri dosyaları korunur.
