using SetupBuilder.Core.Manifest;

namespace SetupBuilder.App.Models;

/// <summary>Projede kayıtlı tek bir ekran görüntüsü (yol + altyazı).</summary>
public sealed record ScreenshotEntry(string SourcePath, string? Caption);

/// <summary>
/// Tema görsellerinin GELİŞTİRİCİ makinesindeki yolları.
/// </summary>
/// <remarks>
/// Manifest'te yalnızca arşiv içi adlar durur; kaynak yolları yalnızca
/// projeyi yeniden açtığınızda görselleri tekrar bulabilmek için saklanır.
/// </remarks>
public sealed class ThemeImagePaths
{
    /// <summary>Üst şerit görseli.</summary>
    public string? HeaderImage { get; set; }

    /// <summary>Pencerenin tamamını kaplayan arka plan görseli.</summary>
    public string? FullBackgroundImage { get; set; }

    /// <summary>İçerik arka plan görseli.</summary>
    public string? BackgroundImage { get; set; }

    /// <summary>Sağ alt filigran.</summary>
    public string? Watermark { get; set; }
}

/// <summary>
/// Builder'ın <c>.sbproj</c> dosyasına kaydettiği tam proje durumu.
/// </summary>
/// <remarks>
/// Manifest'e ek olarak, yalnızca GELİŞTİRİCİ makinesinde anlamlı olan yolları
/// da tutar. Bu yollar pakete GİRMEZ — manifest'e yalnızca arşiv içi adlar yazılır.
/// </remarks>
public sealed class BuilderProject
{
    public int ProjectVersion { get; set; } = 3;

    /// <summary>Pakete gömülecek manifest.</summary>
    public InstallManifest Manifest { get; set; } = new();

    /// <summary>Kurulacak uygulamanın çıktı klasörü.</summary>
    public string SourceDirectory { get; set; } = string.Empty;

    /// <summary>Derlenmiş InstallerEngine.exe şablonunun yolu.</summary>
    public string EngineTemplatePath { get; set; } = string.Empty;

    /// <summary>Üretilecek Setup.exe yolu.</summary>
    public string OutputSetupPath { get; set; } = string.Empty;

    /// <summary>Uygulama ikonu (.ico) — geliştirici makinesindeki yol.</summary>
    public string? IconSourcePath { get; set; }

    /// <summary>Kaldırma kısayolunun simgesi (.ico). Boşsa hazır simge kullanılır.</summary>
    public string? UninstallIconSourcePath { get; set; }

    /// <summary>Üretilecek Setup.exe'nin kendi simgesi (.ico/.png). Boşsa şablonun simgesi kalır.</summary>
    public string? SetupIconSourcePath { get; set; }

    /// <summary>Lisans metni (.txt/.rtf) — geliştirici makinesindeki yol.</summary>
    public string? LicenseSourcePath { get; set; }

    /// <summary>Karşılama görseli — geliştirici makinesindeki yol.</summary>
    public string? BannerSourcePath { get; set; }

    /// <summary>Tanıtım sayfasında gösterilecek ekran görüntüleri (sıralı).</summary>
    public List<ScreenshotEntry> Screenshots { get; set; } = [];

    /// <summary>Tema görsellerinin kaynak yolları.</summary>
    public ThemeImagePaths ThemeImages { get; set; } = new();

    /// <summary>Hariç tutulacak dosya kalıpları (satır başına bir kalıp).</summary>
    public string ExcludePatterns { get; set; } = "*.pdb";

    /// <summary>Kod imzalama ayarları (parola hariç).</summary>
    public SigningSettings Signing { get; set; } = new();

    /// <summary>Web kurulum paketi ayarları.</summary>
    public WebInstallerSettings WebInstaller { get; set; } = new();
}

/// <summary>
/// Kod imzalama ayarları. Parola güvenlik nedeniyle proje dosyasına YAZILMAZ:
/// arayüzde her oturumda girilir ya da <c>SETUPBUILDER_SIGN_PASSWORD</c> ortam
/// değişkeninden okunur.
/// </summary>
public sealed class SigningSettings
{
    public bool Enabled { get; set; }
    public string? CertificatePath { get; set; }
    public string? CertificateThumbprint { get; set; }
    public string? TimestampUrl { get; set; } = Core.Payload.CodeSigningOptions.DefaultTimestampUrl;
    public string? SignToolPath { get; set; }
}

/// <summary>
/// Web kurulum paketi: tam Setup.exe'nin yanında, dosyaları içermeyen küçük bir
/// "-Web.exe" de üretilir. Web paketi kurulum sırasında tam paketi
/// <see cref="PackageUrl"/> adresinden indirir.
/// </summary>
public sealed class WebInstallerSettings
{
    public bool Enabled { get; set; }

    /// <summary>
    /// Tam Setup.exe'nin yayınlanacağı https adresi (ör. GitHub Releases indirme bağlantısı).
    /// </summary>
    public string? PackageUrl { get; set; }
}
