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
    Cancelled,

    /// <summary>Kurulum yönetici yetkisiyle yeniden başlatılan kopyaya devredildi.</summary>
    HandedOff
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

        NormalInstallPath = PathTokens.Expand(Manifest.Install.DefaultInstallPath, Manifest);
        PortableInstallPath = DefaultPortablePath(Manifest);
        InstallPath = NormalInstallPath;
        CreateDesktopShortcut = Manifest.Shortcuts is { OfferDesktopShortcut: true, DesktopShortcutDefaultChecked: true };
        CreateStartMenuShortcut = Manifest.Shortcuts is { OfferStartMenuShortcut: true, StartMenuShortcutDefaultChecked: true };
        RunAfterInstall = Manifest.Install.OfferRunAfterInstall;
        CreateAutoStart = Manifest.Install is { OfferAutoStart: true, AutoStartDefaultChecked: true };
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

    /// <summary>Normal kurulumun varsayılan dizini (jetonlar çözülmüş).</summary>
    public string NormalInstallPath { get; }

    /// <summary>Taşınabilir kurulumun varsayılan dizini: Setup.exe'nin yanında ürün adıyla bir klasör.</summary>
    public string PortableInstallPath { get; }

    /// <summary>
    /// "Geçici klasöre çıkar ve çalıştır" hedefi: %TEMP%\&lt;Ürün&gt;. Sabit bir ad
    /// kullanılır ki her çalıştırmada yeni bir kopya birikmesin.
    /// </summary>
    public string PortableTempPath =>
        Path.Combine(Path.GetTempPath(), PathTokens.SanitizeFolderName(Manifest.Product.Name));

    /// <summary>
    /// Taşınabilir (portable) kurulum mu? Yalnızca dosyalar çıkarılır; kısayol,
    /// kayıt defteri, kaldırıcı ve envanter oluşturulmaz.
    /// </summary>
    public bool PortableMode { get; private set; }

    /// <summary>
    /// Kurulum türü komut satırıyla belirlendi mi? (ör. yükseltilmiş kopyaya
    /// "--mode=normal" ile devredildiğinde). Öyleyse tür seçme adımı gösterilmez.
    /// </summary>
    public bool ModeLocked { get; set; }

    /// <summary>Sihirbaz karşılama sayfasını atlayarak mı başlasın?</summary>
    public bool SkipWelcome { get; set; }

    /// <summary>
    /// Kurulum türünü değiştirir. Kullanıcı yolu elle değiştirmediyse, yol da
    /// yeni türün varsayılanına geçer.
    /// </summary>
    public void SetPortableMode(bool portable)
    {
        if (PortableMode == portable) return;

        var oldDefault = PortableMode ? PortableInstallPath : NormalInstallPath;
        PortableMode = portable;

        if (string.Equals(InstallPath, oldDefault, StringComparison.OrdinalIgnoreCase))
            InstallPath = portable ? PortableInstallPath : NormalInstallPath;
    }

    private static string DefaultPortablePath(InstallManifest manifest)
    {
        // Setup.exe bir USB bellekteyse uygulama da oraya açılır; yazılamayan
        // bir yerdeyse (ör. salt-okunur paylaşım) Belgeler klasörüne düş.
        var setupDir = Path.GetDirectoryName(Environment.ProcessPath);
        var baseDir = string.IsNullOrEmpty(setupDir) || setupDir.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase)
            ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            : setupDir;

        return Path.Combine(baseDir, PathTokens.SanitizeFolderName(manifest.Product.Name));
    }

    /// <summary>Lisans kabul edildi mi?</summary>
    public bool LicenseAccepted { get; set; }

    /// <summary>Masaüstü kısayolu oluşturulsun mu?</summary>
    public bool CreateDesktopShortcut { get; set; }

    /// <summary>Başlat Menüsü kısayolu oluşturulsun mu?</summary>
    public bool CreateStartMenuShortcut { get; set; }

    /// <summary>Kurulum bitince uygulama başlatılsın mı?</summary>
    public bool RunAfterInstall { get; set; }

    /// <summary>Windows ile otomatik başlatma kaydı oluşturulsun mu?</summary>
    public bool CreateAutoStart { get; set; }

    /// <summary>Özel yapılandırma sayfası kullanıcı tarafından atlandı mı?</summary>
    public bool CustomConfigSkipped { get; set; }

    /// <summary>Özel yapılandırma sayfasında girilen alan değerleri.</summary>
    public Dictionary<string, string> CustomConfigValues { get; } = new(StringComparer.Ordinal);

    /// <summary>Kurulum sırasında sessizce kurulacak eksik ön-gereksinimler.</summary>
    public List<PrerequisiteItem> MissingPrerequisites { get; } = [];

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
