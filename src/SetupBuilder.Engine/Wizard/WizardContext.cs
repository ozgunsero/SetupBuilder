using SetupBuilder.Core.Install;
using SetupBuilder.Core.Manifest;
using SetupBuilder.Core.Payload;
using SetupBuilder.Engine.Localization;

namespace SetupBuilder.Engine.Wizard;

/// <summary>Kurulumun nasıl sonuçlandığı.</summary>
public enum InstallOutcome
{
    NotStarted,
    Succeeded,
    Failed,
    Cancelled
}

/// <summary>
/// Sihirbaz sayfaları arasında paylaşılan durum.
/// Sayfalar birbirini tanımaz; yalnızca bu nesne üzerinden haberleşir.
/// </summary>
public sealed class WizardContext : IDisposable
{
    public WizardContext(PayloadPackage package)
    {
        Package = package ?? throw new ArgumentNullException(nameof(package));

        // Tema, sayfalardan önce hazır olmalı: sayfalar kurucularında renk/font kullanıyor.
        Theme = new WizardTheme(package, Manifest.Ui.Theme);

        InstallPath = PathTokens.Expand(Manifest.Install.DefaultInstallPath, Manifest);
        CreateDesktopShortcut = Manifest.Shortcuts is { OfferDesktopShortcut: true, DesktopShortcutDefaultChecked: true };
        CreateStartMenuShortcut = Manifest.Shortcuts is { OfferStartMenuShortcut: true, StartMenuShortcutDefaultChecked: true };
        CreateAutoStart = Manifest.Install is { OfferAutoStart: true, AutoStartDefaultChecked: true };
        RunAfterInstall = Manifest.Install.OfferRunAfterInstall;
    }

    /// <summary>Açık payload paketi (dosya çıkarma buradan yapılır).</summary>
    public PayloadPackage Package { get; }

    /// <summary>Kurulum tanımı.</summary>
    public InstallManifest Manifest => Package.Manifest;

    /// <summary>Çözümlenmiş görsel tema. Tüm sayfalar renk/font için buraya bakar.</summary>
    public WizardTheme Theme { get; }

    /// <summary>Geçerli dil paketi (kısayol).</summary>
    public Strings S => Strings.Current;

    /// <summary>Kullanıcının seçtiği kurulum dizini (mutlak yol).</summary>
    public string InstallPath { get; set; }

    /// <summary>Lisans kabul edildi mi?</summary>
    public bool LicenseAccepted { get; set; }

    /// <summary>Masaüstü kısayolu oluşturulsun mu?</summary>
    public bool CreateDesktopShortcut { get; set; }

    /// <summary>Başlat Menüsü kısayolu oluşturulsun mu?</summary>
    public bool CreateStartMenuShortcut { get; set; }

    /// <summary>Windows ile otomatik başlatma kaydı oluşturulsun mu?</summary>
    public bool CreateAutoStart { get; set; }

    /// <summary>Özel yapılandırma sayfası kullanıcı tarafından atlandı mı?</summary>
    public bool CustomConfigSkipped { get; set; }

    /// <summary>Özel yapılandırma sayfasında girilen alan değerleri.</summary>
    public Dictionary<string, string> CustomConfigValues { get; } = new(StringComparer.Ordinal);

    /// <summary>Kurulum sırasında sessizce kurulacak eksik ön-gereksinimler.</summary>
    public List<PrerequisiteItem> MissingPrerequisites { get; } = [];

    /// <summary>Kurulum bitince uygulama başlatılsın mı?</summary>
    public bool RunAfterInstall { get; set; }

    /// <summary>Kurulum sonucu.</summary>
    public InstallOutcome Outcome { get; set; } = InstallOutcome.NotStarted;

    /// <summary>Başarısızlık durumunda oluşan hata.</summary>
    public Exception? Failure { get; set; }

    /// <summary>Kurulumun ürettiği envanter (kaldırma için).</summary>
    public InstallationRecord? Record { get; set; }

    /// <summary>Kurulan ana çalıştırılabilir dosyanın tam yolu.</summary>
    public string MainExecutablePath =>
        Path.Combine(InstallPath, Manifest.Install.MainExecutable.Replace('/', Path.DirectorySeparatorChar));

    public void Dispose() => Theme.Dispose();
}
