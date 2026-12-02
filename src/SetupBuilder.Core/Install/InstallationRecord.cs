namespace SetupBuilder.Core.Install;

/// <summary>
/// Kurulumun yaptığı HER değişikliğin envanteri. Kurulum dizinine
/// <c>install.log.json</c> olarak yazılır; Uninstall.exe yalnızca bu kayda bakarak
/// temizlik yapar (tahmin yürütmez).
/// </summary>
/// <remarks>
/// Kaldırma sırası önemlidir: registry -> kısayollar -> dosyalar -> klasörler
/// (klasörler en derinden köke doğru).
/// </remarks>
public sealed class InstallationRecord
{
    /// <summary>Kayıt biçimi sürümü.</summary>
    public int SchemaVersion { get; set; } = 1;

    /// <summary>Ürün adı (kaldırma onay iletisinde gösterilir).</summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>Ürün sürümü.</summary>
    public string ProductVersion { get; set; } = string.Empty;

    /// <summary>Registry Uninstall alt anahtarının adı.</summary>
    public string ProductCode { get; set; } = string.Empty;

    /// <summary>Kurulumun yapıldığı mutlak dizin.</summary>
    public string InstallPath { get; set; } = string.Empty;

    /// <summary>Kurulum makine geneli mi yapıldı? (HKLM vs HKCU ayrımı için)</summary>
    public bool PerMachine { get; set; } = true;

    /// <summary>Oluşturulan dosyaların mutlak yolları.</summary>
    public List<string> Files { get; set; } = [];

    /// <summary>Oluşturulan klasörler; en derinden köke doğru sıralı.</summary>
    public List<string> Directories { get; set; } = [];

    /// <summary>Oluşturulan .lnk kısayollarının mutlak yolları.</summary>
    public List<string> Shortcuts { get; set; } = [];

    /// <summary>Kısayol için oluşturulan Başlat Menüsü klasörü (varsa).</summary>
    public string? StartMenuFolder { get; set; }

    /// <summary>Yazılan Uninstall registry anahtarının tam yolu (varsa).</summary>
    public string? UninstallRegistryKey { get; set; }

    /// <summary>Kurulum zamanı (UTC).</summary>
    public DateTimeOffset InstalledAtUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Oluşturulduysa HKCU\...\Run altındaki otomatik başlatma kayıt adı.</summary>
    public string? AutoStartRegistryValueName { get; set; }

    /// <summary>Kaldırma öncesi çalıştırılacak kapatma komutu yürütülebilir dosya yolu.</summary>
    public string? PreUninstallExecutable { get; set; }

    /// <summary>Kaldırma öncesi gönderilecek argümanlar.</summary>
    public string? PreUninstallArguments { get; set; }

    /// <summary>Kaldırma öncesi sonlanması beklenecek süreç adı.</summary>
    public string? PreUninstallProcessName { get; set; }

    /// <summary>Kaldırma öncesi maksimum bekleme süresi (saniye).</summary>
    public int PreUninstallTimeoutSeconds { get; set; } = 10;
}
