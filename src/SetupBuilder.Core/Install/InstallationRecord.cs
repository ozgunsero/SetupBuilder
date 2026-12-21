namespace SetupBuilder.Core.Install;

/// <summary>
/// Kurulumun yaptığı HER değişikliğin envanteri. Kurulum dizinine
/// <c>install.log.json</c> olarak yazılır; Uninstall.exe yalnızca bu kayda bakarak
/// temizlik yapar (tahmin yürütmez).
/// </summary>
/// <remarks>
/// Kaldırma sırası önemlidir: kısayollar -> registry -> dosyalar -> klasörler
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

    /// <summary>
    /// Kaldırmadan önce çalıştırılacak komutlar (manifest'teki
    /// <see cref="Manifest.InstallOptions.PreUninstallCommands"/> kopyası).
    /// </summary>
    public List<Manifest.InstallCommand> UninstallCommands { get; set; } = [];

    /// <summary>
    /// Yalnızca kurulum sırasında kullanılır: kurulum sonrası komutlar başladı mı?
    /// Geri almada kaldırma komutlarının çalıştırılıp çalıştırılmayacağını belirler.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool PostInstallCommandsStarted { get; set; }

    /// <summary>Kurulum zamanı (UTC).</summary>
    public DateTimeOffset InstalledAtUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Kurulumun dil kodu ("tr"/"en"); kaldırıcı ve güncelleyici iletileri için.</summary>
    public string? Language { get; set; }

    /// <summary>Güncelleme ayarları (manifest'ten kopya); güncelleyici bunları okur.</summary>
    public Manifest.UpdateOptions? Update { get; set; }

    /// <summary>Oturum açılışında güncelleme denetimi için yazılan HKCU Run değer adı (varsa).</summary>
    public string? UpdateCheckRegistryValueName { get; set; }

    /// <summary>Oluşturulduysa HKCU\...\Run altındaki otomatik başlatma kayıt adı.</summary>
    public string? AutoStartRegistryValueName { get; set; }

    /// <summary>Eski kapatma kancası: kaldırma öncesi çalıştırılacak yürütülebilir dosya yolu.</summary>
    public string? PreUninstallExecutable { get; set; }

    /// <summary>Eski kapatma kancası: kaldırma öncesi gönderilecek argümanlar.</summary>
    public string? PreUninstallArguments { get; set; }

    /// <summary>Eski kapatma kancası: kaldırma öncesi sonlanması beklenecek süreç adı.</summary>
    public string? PreUninstallProcessName { get; set; }

    /// <summary>Eski kapatma kancası: maksimum bekleme süresi (saniye).</summary>
    public int PreUninstallTimeoutSeconds { get; set; } = 10;
}
