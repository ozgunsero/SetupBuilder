# Custom Installer & Setup Builder

Geliştiricilerin kendi uygulama çıktılarını tek bir dağıtılabilir `Setup.exe`
haline getirmesini sağlayan .NET 10 araç zinciri.

## Durum

- [x] **Adım 1** – Proje yapılandırması ve manifest şeması
- [x] **Adım 2** – Payload paketleme motoru (Writer/Reader)
- [x] **Adım 3** – Installer Engine (UAC, unpack, sihirbaz UI)
- [x] **Adım 4** – Kısayol, registry ve uninstaller
- [x] **Adım 5** – Builder App (WPF + MVVM)
- [x] **Adım 6** – Derleme script'leri ve uçtan uca test

## Hızlı başlangıç

```powershell
# 1) Her şeyi derle + Engine şablonunu yayınla
.\build\build-all.ps1

# 2) Test uygulamasını yayınla
.\samples\demo-yayinla.bat

# 3) Builder'ı aç
dotnet run --project src\SetupBuilder.App -c Release
```

Ayrıntılı uçtan uca test turu için `docs/TESTING.md`.
Tüm özellikler ve ekran görüntüleri için `OZELLIKLER.md`.

Setup Builder'ın kendi kurulum paketi `build/kurulum/SetupBuilder-Kurulum.sbproj`
projesiyle üretilir: `DAGITIM.bat` çalıştırın, ardından projeyi Builder'da açıp
"Setup.exe Üret"e basın.

## Klasör yapısı

```
SetupBuilder/
├── SetupBuilder.sln
├── Directory.Build.props        # tüm projeler için ortak MSBuild ayarları
├── build/
│   ├── build-all.ps1            # derle + Engine'i publish et
│   └── publish-engine.ps1       # yalnızca Engine şablonu
├── artifacts/                   # üretilen çıktılar (git'e girmez)
│   └── engine/win-x64/InstallerEngine.exe
├── docs/
│   ├── ARCHITECTURE.md          # binary düzen, footer biçimi, şema kuralları
│   ├── TESTING.md               # uçtan uca test kılavuzu
│   └── manifest.example.json    # örnek manifest çıktısı
├── samples/
│   ├── demo-yayinla.bat
│   └── DemoApp/                 # test için örnek hedef uygulama
└── src/
    ├── SetupBuilder.Core/       # paylaşılan şema + payload biçimi
    ├── SetupBuilder.App/        # WPF Builder
    └── SetupBuilder.Engine/     # WinForms kurulum motoru
```

## Nasıl çalışır?

```
[ InstallerEngine.exe PE ][ ZIP payload ][ 64 baytlık footer ]
                          ^ PayloadOffset               ^ EOF
```

Builder, kaynak klasörü + `manifest.json`'ı bir arşive paketler ve bu arşivi
Engine şablonunun sonuna ekler. Engine çalıştığında kendi dosyasının son 64
baytını okur, arşivi bulur ve kurulumu yürütür.

`Uninstall.exe` ayrı bir proje değildir: Setup.exe'nin payload'dan önceki dilimi
kurulum dizinine kopyalanır.

Ayrıntılar: `docs/ARCHITECTURE.md`.

## Gereksinimler

- .NET 10 SDK (veya üzeri)
- Windows 10/11
- Visual Studio 2022 (17.8+) veya `dotnet` CLI

## Bilinen sınırlamalar

| Konu | Durum |
|---|---|
| Kod imzalama | Payload eklemek Authenticode imzasını bozar. İmzalama **payload eklendikten sonra** yapılmalıdır. |
| Trimming | .NET SDK, WinForms + trimming'i desteklemez (`NETSDK1175`). Engine ~45-60 MB'dır. |
| Onarma / Değiştirme | Desteklenmiyor; registry'de `NoModify=1`, `NoRepair=1`. |
| Yükseltme (upgrade) | Aynı `ProductCode` ile üzerine kurulum yapılır; eski dosyalar için ayrı temizlik yoktur. |
| Çok dilli paket | Paket başına tek dil (`tr` / `en`). |

## Lisans

Apache License 2.0. Bkz. `LICENSE`, `NOTICE` ve üçüncü taraf bileşenler için
`THIRD-PARTY-NOTICES.txt`.
