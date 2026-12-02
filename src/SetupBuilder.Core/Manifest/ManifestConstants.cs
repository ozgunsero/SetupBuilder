namespace SetupBuilder.Core.Manifest;

/// <summary>
/// Payload ve manifest ile ilgili sabit değerler.
/// Builder ve Engine bu sabitler üzerinden anlaşır; elle string yazılmaz.
/// </summary>
public static class ManifestConstants
{
    /// <summary>Manifest şemasının güncel sürümü. Kırıcı değişiklikte artırılır.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>Builder App sürümü (teşhis amaçlı manifest'e yazılır).</summary>
    public const string BuilderVersion = "1.0.0";

    // ---- Payload (ZIP) içindeki sabit yollar ----

    /// <summary>Arşiv kökündeki manifest dosyası.</summary>
    public const string ManifestEntryName = "manifest.json";

    /// <summary>Kullanıcının kaynak klasöründen gelen dosyaların arşivdeki kök klasörü.</summary>
    public const string FilesPrefix = "files/";

    /// <summary>Lisans/ikon gibi kuruluma ait yardımcı dosyaların arşivdeki kök klasörü.</summary>
    public const string AssetsPrefix = "assets/";

    // ---- Kurulum dizinine bırakılan dosyalar ----

    /// <summary>Kaldırma işlemi için üretilen envanter dosyası.</summary>
    public const string InstallLogFileName = "install.log.json";

    /// <summary>Kurulum dizinine bırakılan kaldırıcı.</summary>
    public const string UninstallerFileName = "Uninstall.exe";

    /// <summary>Kaldırıcı modunu tetikleyen komut satırı anahtarı.</summary>
    public const string UninstallSwitch = "--uninstall";

    /// <summary>Registry Uninstall kökü (per-machine, 64-bit görünüm).</summary>
    public const string UninstallRegistryRoot =
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
}
