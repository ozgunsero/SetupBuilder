using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SetupBuilder.App.Models;
using SetupBuilder.App.Services;
using SetupBuilder.Core.Manifest;
using SetupBuilder.Core.Payload;

namespace SetupBuilder.App.ViewModels;

/// <summary>
/// Builder penceresinin tüm durumu ve komutları.
/// </summary>
/// <remarks>
/// Görünüm (XAML) bu sınıfa yalnızca veri bağlama ile bağlıdır; kod arkası boştur.
/// [ObservableProperty] ve [RelayCommand] öznitelikleri, INotifyPropertyChanged ve
/// ICommand kodunu derleme zamanında üretir.
/// </remarks>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly IDialogService _dialogs;

    public MainViewModel(IDialogService dialogs)
    {
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));

        Theme = new ThemeViewModel(dialogs);

        // Builder ile birlikte gelen hazır kaldırma simgesini varsayılan yap.
        UninstallIconSourcePath = UninstallIconLocator.Locate() ?? string.Empty;

        EngineTemplatePath = EngineLocator.Locate() ?? string.Empty;
        AppendLog(string.IsNullOrEmpty(EngineTemplatePath)
            ? "InstallerEngine.exe bulunamadı — Derleme sekmesinden elle seçin."
            : $"Engine şablonu bulundu: {EngineTemplatePath}");
    }

    /// <summary>Görsel tema ayarları (kendi alt görünüm modelinde tutulur).</summary>
    public ThemeViewModel Theme { get; }

    // ===================================================================
    // Ürün bilgileri
    // ===================================================================
    [ObservableProperty] private string _productName = string.Empty;
    [ObservableProperty] private string _publisher = string.Empty;
    [ObservableProperty] private string _version = "1.0.0";
    [ObservableProperty] private string _productCode = Guid.NewGuid().ToString("D");
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private string _helpLink = string.Empty;

    // ===================================================================
    // Kaynak
    // ===================================================================
    [ObservableProperty] private string _sourceDirectory = string.Empty;
    [ObservableProperty] private string _mainExecutable = string.Empty;
    [ObservableProperty] private string _excludePatterns = "*.pdb";

    // ===================================================================
    // Setup.exe simgesi
    // ===================================================================

    /// <summary>
    /// Üretilecek Setup.exe'nin kendi simgesi. Boş bırakılırsa motor şablonunun
    /// simgesi (uygulama logosu) kullanılır.
    /// </summary>
    /// <remarks>
    /// Bu simge, kurulan uygulamanın ya da kısayolun simgesi DEĞİLDİR; yalnızca
    /// kurulum dosyasının Gezgin'de görünen simgesidir. Kurulan uygulamanın simgesi
    /// "Kısayollar &amp; Lisans" sekmesinden ayrı seçilir.
    /// </remarks>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SetupIconPreview))]
    [NotifyPropertyChangedFor(nameof(SetupIconSummary))]
    private string _setupIconSourcePath = string.Empty;

    /// <summary>Seçili simgenin önizlemesi; seçim yoksa null.</summary>
    public System.Windows.Media.ImageSource? SetupIconPreview =>
        IconPreviewLoader.Load(SetupIconSourcePath);

    /// <summary>Simge alanının altında gösterilen açıklama.</summary>
    public string SetupIconSummary =>
        string.IsNullOrWhiteSpace(SetupIconSourcePath)
            ? "Seçilmedi — Setup.exe, motor şablonunun simgesini taşıyacak."
            : Path.GetFileName(SetupIconSourcePath);

    /// <summary>Kaynak klasörde bulunan .exe dosyaları (ana exe seçimi için).</summary>
    public ObservableCollection<string> AvailableExecutables { get; } = [];

    // ===================================================================
    // Kurulum
    // ===================================================================
    [ObservableProperty] private string _defaultInstallPath = @"{ProgramFiles}\{Publisher}\{ProductName}";
    [ObservableProperty] private InstallScope _scope = InstallScope.PerMachine;
    [ObservableProperty] private TargetArchitecture _architecture = TargetArchitecture.X64;
    [ObservableProperty] private bool _allowUserPathChange = true;
    [ObservableProperty] private bool _registerInAddRemovePrograms = true;
    [ObservableProperty] private bool _createUninstaller = true;
    [ObservableProperty] private bool _offerRunAfterInstall = true;
    [ObservableProperty] private bool _allowOverwriteExisting = true;

    /// <summary>Ek görevlerde "Windows ile başlat" seçeneği sunulsun mu?</summary>
    [ObservableProperty] private bool _offerAutoStart;
    [ObservableProperty] private bool _autoStartDefaultChecked;
    /// <summary>Windows ile başlatılırken verilecek argümanlar (ör. --minimized).</summary>
    [ObservableProperty] private string _autoStartArguments = string.Empty;

    // Arayüzde karşılığı olmayan manifest bölümleri: proje dosyasından okunup
    // kaydederken olduğu gibi geri yazılır (elle düzenlenmiş .sbproj kaybolmasın).
    private InstallOptions _korunanKurulum = new();
    private CustomConfigPageOptions? _korunanCustomConfig;
    private List<PrerequisiteItem> _korunanOnKosullar = [];   // yalnızca hazır olmayan (elle yazılmış) ön koşullar

    /// <summary>"Gerekli Bileşenler" bölümündeki hazır ön koşullar.</summary>
    public IReadOnlyList<PrerequisiteChoice> PrerequisiteChoices { get; } =
        PrerequisitePresets.All
            .Select((p, i) => new PrerequisiteChoice(p,
                i == 0 || PrerequisitePresets.All[i - 1].Group != p.Group ? p.Group : null))
            .ToList();

    /// <summary>Projede hazır listede olmayan ön koşullar varsa onların özeti.</summary>
    public string CustomPrerequisitesSummary => _korunanOnKosullar.Count == 0
        ? string.Empty
        : "Projede elle tanımlanmış ön koşullar da var (korunur): " +
          string.Join(", ", _korunanOnKosullar.Select(p => string.IsNullOrWhiteSpace(p.DisplayName) ? p.Id : p.DisplayName));

    /// <summary>Seçili hazır bileşenler + elle tanımlananlar, manifest sırasıyla.</summary>
    private List<PrerequisiteItem> OnKosullariTopla() =>
    [
        .. PrerequisiteChoices.Where(c => c.IsSelected).Select(c => c.Preset.Create()),
        .. _korunanOnKosullar
    ];
    [ObservableProperty] private bool _closeRunningApplications = true;
    [ObservableProperty] private string _additionalProcessesToClose = string.Empty;

    // ===================================================================
    // Komutlar (kurulum sonrası / kaldırma öncesi)
    // ===================================================================

    /// <summary>Kurulumdan sonra çalışacak komutlar; satır başına bir komut.</summary>
    [ObservableProperty] private string _postInstallCommands = string.Empty;

    /// <summary>Kurulum sonrası komut başarısız olursa kurulum yine de tamamlansın mı?</summary>
    [ObservableProperty] private bool _postInstallIgnoreFailure;

    /// <summary>Kaldırmadan önce çalışacak komutlar; satır başına bir komut.</summary>
    [ObservableProperty] private string _preUninstallCommands = string.Empty;

    /// <summary>Kaldırma öncesi komut başarısız olursa kaldırma yine de sürsün mü?</summary>
    [ObservableProperty] private bool _preUninstallIgnoreFailure = true;

    /// <summary>Sihirbazda "Taşınabilir (portable)" kurulum seçeneği sunulsun mu?</summary>
    [ObservableProperty] private bool _allowPortableMode;

    // ===================================================================
    // Kısayollar
    // ===================================================================
    [ObservableProperty] private bool _offerDesktopShortcut = true;
    [ObservableProperty] private bool _desktopShortcutDefaultChecked = true;
    [ObservableProperty] private bool _offerStartMenuShortcut = true;
    [ObservableProperty] private bool _startMenuShortcutDefaultChecked = true;
    [ObservableProperty] private string _startMenuFolderName = string.Empty;
    [ObservableProperty] private string _shortcutDisplayName = string.Empty;

    // ===================================================================
    // Lisans
    // ===================================================================
    [ObservableProperty] private bool _licenseEnabled;
    [ObservableProperty] private string _licenseSourcePath = string.Empty;
    [ObservableProperty] private bool _licenseRequireAcceptance = true;

    // ===================================================================
    // Görünüm
    // ===================================================================
    [ObservableProperty] private string _windowTitle = string.Empty;
    [ObservableProperty] private string _accentColor = "#0078D4";
    [ObservableProperty] private string _language = "tr";
    [ObservableProperty] private string _iconSourcePath = string.Empty;

    /// <summary>
    /// Başlat Menüsündeki "Kaldır" kısayolunun simgesi.
    /// </summary>
    /// <remarks>
    /// Bu simge Uninstall.exe'nin kendi simgesi DEĞİLDİR. Uninstall.exe, Setup.exe'nin
    /// ilk baytlarının dilimi olduğu için simgesi ona bağlıdır; ayrı bir simge vermek
    /// pakete ikinci bir motor şablonu gömmeyi gerektirirdi. Kısayol simgesi ise
    /// hedeften bağımsızdır ve kullanıcının gördüğü yer de zaten kısayoldur.
    /// </remarks>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UninstallIconPreview))]
    private string _uninstallIconSourcePath = string.Empty;

    /// <summary>Başlat Menüsüne "Kaldır" kısayolu konsun mu?</summary>
    [ObservableProperty] private bool _createUninstallShortcut = true;

    /// <summary>Seçili kaldırma simgesinin önizlemesi.</summary>
    public System.Windows.Media.ImageSource? UninstallIconPreview =>
        IconPreviewLoader.Load(UninstallIconSourcePath);
    [ObservableProperty] private string _bannerSourcePath = string.Empty;

    // ===================================================================
    // Ekran görüntüleri (tanıtım sayfası)
    // ===================================================================

    /// <summary>Sihirbazda gösterilecek görseller. SIRA ÖNEMLİDİR.</summary>
    public ObservableCollection<ScreenshotItem> Screenshots { get; } = [];

    [ObservableProperty] private ScreenshotItem? _selectedScreenshot;
    [ObservableProperty] private string _screenshotsTitle = string.Empty;
    [ObservableProperty] private string _screenshotsSubtitle = string.Empty;

    // ===================================================================
    // Derleme
    // ===================================================================
    [ObservableProperty] private string _engineTemplatePath = string.Empty;
    [ObservableProperty] private string _outputSetupPath = string.Empty;
    [ObservableProperty] private CompressionMethod _compression = CompressionMethod.Brotli;

    // --- Sürüm yükseltme -------------------------------------------------
    /// <summary>Daha yeni sürüm kuruluyken eski sürümün kurulmasına izin ver.</summary>
    [ObservableProperty] private bool _allowDowngrade;

    // --- Otomatik güncelleme ---------------------------------------------
    [ObservableProperty] private bool _updateEnabled;
    /// <summary>GitHub deposu ("sahip/depo").</summary>
    [ObservableProperty] private string _updateGitHubRepository = string.Empty;
    /// <summary>GitHub yerine JSON akışı.</summary>
    [ObservableProperty] private string _updateFeedUrl = string.Empty;
    [ObservableProperty] private string _updateAssetPattern = "*Setup*.exe";
    [ObservableProperty] private bool _updateCreateCheckShortcut = true;
    [ObservableProperty] private bool _updateCheckAtLogon;

    // --- Kod imzalama ----------------------------------------------------
    [ObservableProperty] private bool _signingEnabled;
    [ObservableProperty] private string _signingCertificatePath = string.Empty;
    /// <summary>PFX parolası. Proje dosyasına YAZILMAZ.</summary>
    [ObservableProperty] private string _signingPassword = string.Empty;
    [ObservableProperty] private string _signingThumbprint = string.Empty;
    [ObservableProperty] private string _signingTimestampUrl = CodeSigningOptions.DefaultTimestampUrl;
    [ObservableProperty] private string _signToolPath = string.Empty;

    /// <summary>Bulunan signtool.exe (bilgi amaçlı).</summary>
    public string SignToolStatus => CodeSigner.LocateSignTool(NullIfBlank(SignToolPath)) is { } p
        ? "signtool: " + p
        : "signtool.exe bulunamadı (Windows SDK gerekli).";

    partial void OnSignToolPathChanged(string value) => OnPropertyChanged(nameof(SignToolStatus));

    // --- Web kurulum paketi ----------------------------------------------
    [ObservableProperty] private bool _webInstallerEnabled;
    /// <summary>Tam Setup.exe'nin yayınlanacağı adres. {version} ve {file} yer tutucuları desteklenir.</summary>
    [ObservableProperty] private string _webInstallerPackageUrl = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BuildCommand))]
    private bool _isBusy;

    [ObservableProperty] private double _progressValue;
    [ObservableProperty] private string _progressText = string.Empty;
    [ObservableProperty] private string _buildSummary = string.Empty;

    /// <summary>Derleme günlüğü.</summary>
    public ObservableCollection<string> LogLines { get; } = [];

    // Açılır listelerin kaynakları
    public IReadOnlyList<InstallScope> Scopes { get; } = Enum.GetValues<InstallScope>();
    public IReadOnlyList<TargetArchitecture> Architectures { get; } = Enum.GetValues<TargetArchitecture>();
    public IReadOnlyList<CompressionMethod> CompressionMethods { get; } = Enum.GetValues<CompressionMethod>();
    public IReadOnlyList<string> Languages { get; } = ["tr", "en"];

    // ===================================================================
    // Kaynak klasör değişince exe listesini tazele
    // ===================================================================
    partial void OnSourceDirectoryChanged(string value) => RefreshExecutables(value);

    private void RefreshExecutables(string directory)
    {
        AvailableExecutables.Clear();
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory)) return;

        foreach (var exe in Directory.EnumerateFiles(directory, "*.exe", SearchOption.AllDirectories)
                                     .Select(f => Path.GetRelativePath(directory, f))
                                     .OrderBy(f => f.Length))
            AvailableExecutables.Add(exe);

        if (AvailableExecutables.Count == 1 && string.IsNullOrWhiteSpace(MainExecutable))
            MainExecutable = AvailableExecutables[0];
    }

    // ===================================================================
    // Gözat komutları
    // ===================================================================
    [RelayCommand]
    private void BrowseSource()
    {
        var path = _dialogs.PickFolder("Kurulacak uygulamanın çıktı klasörünü seçin", SourceDirectory);
        if (path is not null) SourceDirectory = path;
    }

    [RelayCommand]
    private void BrowseMainExecutable()
    {
        var path = _dialogs.PickFile("Ana çalıştırılabilir dosyayı seçin",
            "Uygulama (*.exe)|*.exe", SourceDirectory);

        if (path is null) return;

        if (string.IsNullOrWhiteSpace(SourceDirectory))
        {
            _dialogs.ShowError("Önce kaynak klasörü seçin.");
            return;
        }

        // Ana exe kaynak klasörün İÇİNDE olmalı; dışarıdaki bir exe pakete girmez.
        var relative = Path.GetRelativePath(SourceDirectory, path);
        if (relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative))
        {
            _dialogs.ShowError("Ana çalıştırılabilir dosya, kaynak klasörün içinde olmalıdır.");
            return;
        }

        MainExecutable = relative;
    }

    [RelayCommand]
    private void BrowseIcon()
    {
        var path = _dialogs.PickFile("Uygulama ikonunu seçin", "Simge (*.ico)|*.ico");
        if (path is not null) IconSourcePath = path;
    }

    /// <summary>
    /// Kaldırma simgesinin arşivdeki dosya adı. Simge seçilmemişse, dosya yoksa
    /// veya kısayol istenmiyorsa null döner — bu durumda ne paketlenir ne de
    /// manifest'e yazılır.
    /// </summary>
    private string? KaldirmaIkonAdi()
    {
        if (!CreateUninstallShortcut) return null;
        if (string.IsNullOrWhiteSpace(UninstallIconSourcePath)) return null;
        if (!File.Exists(UninstallIconSourcePath)) return null;

        return Path.GetFileName(UninstallIconSourcePath);
    }

    [RelayCommand]
    private void BrowseUninstallIcon()
    {
        var path = _dialogs.PickFile("Kaldırma simgesini seçin", "Simge (*.ico)|*.ico");
        if (path is not null) UninstallIconSourcePath = path;
    }

    [RelayCommand]
    private void ResetUninstallIcon()
    {
        UninstallIconSourcePath = UninstallIconLocator.Locate() ?? string.Empty;
        AppendLog(string.IsNullOrEmpty(UninstallIconSourcePath)
            ? "Hazır kaldırma simgesi bulunamadı."
            : "Hazır kaldırma simgesine dönüldü.");
    }

    [RelayCommand]
    private void BrowseLicense()
    {
        var path = _dialogs.PickFile("Lisans metnini seçin", "Lisans metni (*.txt;*.rtf)|*.txt;*.rtf");
        if (path is null) return;

        LicenseSourcePath = path;
        LicenseEnabled = true;
    }

    [RelayCommand]
    private void BrowseBanner()
    {
        var path = _dialogs.PickFile("Karşılama görselini seçin", "Görsel (*.png;*.bmp;*.jpg)|*.png;*.bmp;*.jpg");
        if (path is not null) BannerSourcePath = path;
    }

    [RelayCommand]
    private void BrowseEngine()
    {
        var path = _dialogs.PickFile("InstallerEngine.exe şablonunu seçin", "Uygulama (*.exe)|*.exe");
        if (path is not null) EngineTemplatePath = path;
    }

    [RelayCommand]
    private void BrowseCertificate()
    {
        var path = _dialogs.PickFile("Kod imzalama sertifikasını seçin", "Sertifika (*.pfx;*.p12)|*.pfx;*.p12");
        if (path is not null) SigningCertificatePath = path;
    }

    [RelayCommand]
    private void BrowseSetupIcon()
    {
        var path = _dialogs.PickFile(
            "Setup.exe simgesini seçin",
            "Simge veya görsel (*.ico;*.png;*.jpg;*.bmp)|*.ico;*.png;*.jpg;*.bmp");

        if (path is null) return;

        SetupIconSourcePath = path;
        AppendLog("Setup.exe simgesi seçildi: " + Path.GetFileName(path));
    }

    [RelayCommand]
    private void ClearSetupIcon()
    {
        SetupIconSourcePath = string.Empty;
        AppendLog("Setup.exe simgesi temizlendi; şablonun simgesi kullanılacak.");
    }

    [RelayCommand]
    private void BrowseOutput()
    {
        var suggested = string.IsNullOrWhiteSpace(ProductName)
            ? "Setup.exe"
            : PathTokens.SanitizeFolderName(ProductName) + "Setup.exe";

        var path = _dialogs.PickSaveFile("Setup.exe çıktısını kaydet", "Kurulum dosyası (*.exe)|*.exe", suggested);
        if (path is not null) OutputSetupPath = path;
    }

    [RelayCommand]
    private void NewProductCode() => ProductCode = Guid.NewGuid().ToString("D");

    // ===================================================================
    // Ekran görüntüsü komutları
    // ===================================================================

    [RelayCommand]
    private void AddScreenshots()
    {
        var paths = _dialogs.PickFiles(
            "Ekran görüntülerini seçin",
            "Görsel (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif");

        foreach (var path in paths)
        {
            // Aynı dosyayı iki kez eklemenin anlamı yok.
            if (Screenshots.Any(s => string.Equals(s.SourcePath, path, StringComparison.OrdinalIgnoreCase)))
                continue;

            Screenshots.Add(new ScreenshotItem { SourcePath = path });
        }

        SelectedScreenshot ??= Screenshots.FirstOrDefault();
    }

    [RelayCommand]
    private void RemoveScreenshot()
    {
        if (SelectedScreenshot is null) return;

        var index = Screenshots.IndexOf(SelectedScreenshot);
        Screenshots.Remove(SelectedScreenshot);

        // Silinenin yerindeki öğeyi seç; liste bittiyse sonuncuyu.
        SelectedScreenshot = Screenshots.Count == 0
            ? null
            : Screenshots[Math.Min(index, Screenshots.Count - 1)];
    }

    [RelayCommand]
    private void MoveScreenshotUp() => MoveSelected(-1);

    [RelayCommand]
    private void MoveScreenshotDown() => MoveSelected(+1);

    /// <summary>Seçili görseli listede kaydırır. Sıra, sihirbazdaki gösterim sırasıdır.</summary>
    private void MoveSelected(int delta)
    {
        if (SelectedScreenshot is null) return;

        var from = Screenshots.IndexOf(SelectedScreenshot);
        var to = from + delta;
        if (to < 0 || to >= Screenshots.Count) return;

        Screenshots.Move(from, to);
        SelectedScreenshot = Screenshots[to];
    }

    [RelayCommand]
    private void ClearScreenshots()
    {
        if (Screenshots.Count == 0) return;
        if (!_dialogs.Confirm("Tüm ekran görüntüleri listeden çıkarılsın mı?")) return;

        Screenshots.Clear();
        SelectedScreenshot = null;
    }

    /// <summary>
    /// Görselleri arşiv içi adlarıyla birlikte sıralı olarak verir.
    /// </summary>
    /// <remarks>
    /// Farklı klasörlerden aynı adlı dosyalar (ör. iki tane "ekran1.png")
    /// arşivde çakışırdı; bu yüzden adın başına sıra numarası konur.
    /// Numara aynı zamanda gösterim sırasını da okunur kılar.
    /// </remarks>
    private IEnumerable<(ScreenshotItem Item, string AssetName)> EnumerateScreenshots()
    {
        var index = 1;
        foreach (var item in Screenshots)
        {
            if (string.IsNullOrWhiteSpace(item.SourcePath)) continue;

            var safe = PathTokens.SanitizeFolderName(Path.GetFileName(item.SourcePath));
            yield return (item, $"shot{index:00}_{safe}");
            index++;
        }
    }

    // ===================================================================
    // Proje dosyası
    // ===================================================================
    [RelayCommand]
    private void SaveProject()
    {
        var path = _dialogs.PickSaveFile("Projeyi kaydet", ProjectStore.FileFilter,
            (string.IsNullOrWhiteSpace(ProductName) ? "Project" : PathTokens.SanitizeFolderName(ProductName)) + ".sbproj");

        if (path is null) return;

        try
        {
            ProjectStore.Save(ToProject(), path);
            AppendLog($"Proje kaydedildi: {path}");
        }
        catch (Exception ex)
        {
            _dialogs.ShowError(ex.Message);
        }
    }

    [RelayCommand]
    private void OpenProject()
    {
        var path = _dialogs.PickFile("Proje aç", ProjectStore.FileFilter);
        if (path is null) return;

        OpenProjectFile(path);
    }

    /// <summary>
    /// Verilen .sbproj dosyasını yükler. Komut satırından (ör. dosyaya çift
    /// tıklama: <c>SetupBuilder.exe proje.sbproj</c>) da çağrılır.
    /// </summary>
    public void OpenProjectFile(string path)
    {
        try
        {
            ApplyProject(ProjectStore.Load(path));
            AppendLog($"Proje açıldı: {path}");
        }
        catch (Exception ex)
        {
            _dialogs.ShowError(ex.Message);
        }
    }

    // ===================================================================
    // Doğrulama ve derleme
    // ===================================================================
    [RelayCommand]
    private void Validate()
    {
        var issues = ManifestValidator.Validate(BuildManifest());

        if (issues.Count == 0)
        {
            _dialogs.ShowInfo("Yapılandırma geçerli.", "Doğrulama");
            return;
        }

        _dialogs.ShowError(string.Join(Environment.NewLine, issues), "Doğrulama");
    }

    private bool CanBuild() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanBuild))]
    private async Task BuildAsync()
    {
        LogLines.Clear();
        BuildSummary = string.Empty;
        ProgressValue = 0;

        if (string.IsNullOrWhiteSpace(EngineTemplatePath) || !File.Exists(EngineTemplatePath))
        {
            _dialogs.ShowError("InstallerEngine.exe şablonu bulunamadı. Önce Engine projesini publish edin.");
            return;
        }

        if (string.IsNullOrWhiteSpace(OutputSetupPath))
        {
            _dialogs.ShowError("Çıktı dosyası (Setup.exe) belirtilmedi.");
            return;
        }

        var manifest = BuildManifest();
        var issues = ManifestValidator.Validate(manifest);
        if (issues.Count > 0)
        {
            _dialogs.ShowError(string.Join(Environment.NewLine, issues), "Doğrulama");
            return;
        }

        // --- Ek dosyalar -----------------------------------------------------
        var assets = new List<PayloadAsset>();

        if (!string.IsNullOrWhiteSpace(IconSourcePath) && File.Exists(IconSourcePath))
            assets.Add(new PayloadAsset(Path.GetFileName(IconSourcePath), IconSourcePath));

        if (KaldirmaIkonAdi() is { } kaldirmaIkonu)
            assets.Add(new PayloadAsset(kaldirmaIkonu, UninstallIconSourcePath));

        if (LicenseEnabled && !string.IsNullOrWhiteSpace(LicenseSourcePath) && File.Exists(LicenseSourcePath))
            assets.Add(new PayloadAsset(Path.GetFileName(LicenseSourcePath), LicenseSourcePath));

        if (!string.IsNullOrWhiteSpace(BannerSourcePath) && File.Exists(BannerSourcePath))
            assets.Add(new PayloadAsset(Path.GetFileName(BannerSourcePath), BannerSourcePath));

        // Tema görselleri: üst şerit, içerik arka planı, filigran.
        assets.AddRange(Theme.GetAssets());

        // Ekran görüntüleri: manifest ile AYNI ad üretimini kullanmak zorunda,
        // yoksa Engine görseli bulamaz.
        foreach (var (item, assetName) in EnumerateScreenshots())
        {
            if (!File.Exists(item.SourcePath))
            {
                AppendLog($"UYARI: ekran görüntüsü bulunamadı, atlandı: {item.SourcePath}");
                continue;
            }

            assets.Add(new PayloadAsset(assetName, item.SourcePath));
        }

        var request = new PayloadBuildRequest
        {
            Manifest = manifest,
            SourceDirectory = SourceDirectory,
            EngineTemplatePath = EngineTemplatePath,
            OutputSetupPath = OutputSetupPath,
            Assets = assets,
            ExcludePatterns = ParseExcludePatterns(),

            // Simge seçilmediyse null gider ve şablonun simgesi olduğu gibi kalır.
            SetupIconRasterizer = IconRasterizer.Create(SetupIconSourcePath)
        };

        if (!string.IsNullOrWhiteSpace(SetupIconSourcePath) && request.SetupIconRasterizer is null)
            AppendLog("UYARI: Simge dosyası okunamadı; şablonun simgesi kullanılacak.");

        IsBusy = true;
        AppendLog("Derleme başladı...");

        var progress = new Progress<PayloadProgress>(OnBuildProgress);

        try
        {
            var result = await Task.Run(() => PayloadWriter.Build(request, progress));

            var summary =
                $"Setup.exe üretildi: {result.SetupPath}\n" +
                $"Dosya sayısı: {result.FileCount}\n" +
                $"Ekran görüntüsü: {manifest.Ui.Screenshots.Count}\n" +
                $"Açılmış boyut: {FormatBytes(result.UncompressedBytes)}\n" +
                $"Sıkıştırılmış payload: {FormatBytes(result.CompressedBytes)} (oran %{result.Ratio * 100:0.0})\n" +
                $"Toplam Setup.exe: {FormatBytes(result.TotalSetupBytes)}\n" +
                $"Payload SHA-256: {result.Sha256Hex}";

            if (result.IconMessage is { Length: > 0 } ikonMesaji)
            {
                summary += "\nSimge: " + ikonMesaji;
                AppendLog("Simge: " + ikonMesaji);
            }

            // --- Kod imzalama (payload eklendikten SONRA) -----------------
            var signing = SigningEnabled ? CreateSigningOptions(manifest) : null;
            if (signing is not null)
            {
                ProgressText = "İmzalanıyor...";
                AppendLog("Setup.exe imzalanıyor...");
                await Task.Run(() => CodeSigner.Sign(result.SetupPath, signing));
                summary += "\nİmza: Authenticode ile imzalandı";
                AppendLog("İmzalandı.");
            }

            // --- Web kurulum paketi -----------------------------------------
            if (WebInstallerEnabled)
            {
                var webPath = await BuildWebInstallerAsync(manifest, result.SetupPath, assets, request.SetupIconRasterizer, signing, progress);
                summary += $"\nWeb kurulum paketi: {webPath} ({FormatBytes(new FileInfo(webPath).Length)})";
            }

            ProgressValue = 100;
            ProgressText = "Tamamlandı";
            BuildSummary = summary;
            AppendLog("Derleme başarıyla tamamlandı.");
        }
        catch (PayloadException ex)
        {
            AppendLog("HATA: " + ex.Message);
            _dialogs.ShowError(ex.Message, "Derleme başarısız");
        }
        catch (Exception ex)
        {
            AppendLog("BEKLENMEYEN HATA: " + ex);
            _dialogs.ShowError(ex.Message, "Derleme başarısız");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private CodeSigningOptions CreateSigningOptions(InstallManifest manifest) => new()
    {
        CertificatePath = NullIfBlank(SigningCertificatePath),
        CertificatePassword = NullIfBlank(SigningPassword),
        CertificateThumbprint = NullIfBlank(SigningThumbprint),
        TimestampUrl = NullIfBlank(SigningTimestampUrl),
        SignToolPath = NullIfBlank(SignToolPath),
        Description = manifest.Product.Name
    };

    /// <summary>
    /// Web paketinin indireceği adres: {version} ve {file} yer tutucuları
    /// ürün sürümü ve tam Setup.exe'nin dosya adıyla değiştirilir.
    /// </summary>
    public static string ResolvePackageUrl(string template, string version, string fileName) =>
        template.Trim()
                .Replace("{version}", version, StringComparison.OrdinalIgnoreCase)
                .Replace("{file}", Uri.EscapeDataString(fileName), StringComparison.OrdinalIgnoreCase);

    /// <summary>Tam paketin yanına dosyasız "-Web.exe" üretir.</summary>
    private async Task<string> BuildWebInstallerAsync(
        InstallManifest fullManifest, string fullSetupPath, List<PayloadAsset> assets,
        IconResourcePatcher.Rasterizer? icon, CodeSigningOptions? signing, IProgress<PayloadProgress> progress)
    {
        if (string.IsNullOrWhiteSpace(WebInstallerPackageUrl))
            throw new PayloadException("Web kurulum paketi için tam paketin indirme adresi belirtilmedi.");

        var fileName = Path.GetFileName(fullSetupPath);
        var url = ResolvePackageUrl(WebInstallerPackageUrl, fullManifest.Product.Version, fileName);

        string sha;
        await using (var fs = File.OpenRead(fullSetupPath))
            sha = Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(fs));

        var web = BuildManifest();
        web.Install.RequiredDiskBytes = fullManifest.Install.RequiredDiskBytes;
        web.Payload.FileCount = fullManifest.Payload.FileCount;
        web.Payload.UncompressedBytes = fullManifest.Payload.UncompressedBytes;
        web.Payload.Compression = CompressionMethod.Deflate;   // küçük paket; Brotli'nin geçici dosyasına gerek yok
        web.Payload.RemotePackageUrl = url;
        web.Payload.RemotePackageSha256 = sha;
        web.Payload.RemotePackageBytes = new FileInfo(fullSetupPath).Length;

        var webPath = Path.Combine(Path.GetDirectoryName(fullSetupPath)!,
            Path.GetFileNameWithoutExtension(fullSetupPath) + "-Web.exe");

        AppendLog($"Web kurulum paketi üretiliyor (indirme adresi: {url})...");
        await Task.Run(() => PayloadWriter.Build(new PayloadBuildRequest
        {
            Manifest = web,
            SourceDirectory = SourceDirectory,
            EngineTemplatePath = EngineTemplatePath,
            OutputSetupPath = webPath,
            Assets = assets,
            SetupIconRasterizer = icon,
            MetadataOnly = true
        }, progress));

        if (signing is not null)
        {
            AppendLog("Web paketi imzalanıyor...");
            await Task.Run(() => CodeSigner.Sign(webPath, signing));
        }

        AppendLog("Web paketi hazır. Tam Setup.exe'yi bu adrese yükleyin: " + url);
        return webPath;
    }

    private void OnBuildProgress(PayloadProgress p)
    {
        ProgressValue = p.Percent;

        ProgressText = p.Phase switch
        {
            PayloadPhase.Scanning => "Kaynak klasör taranıyor...",
            PayloadPhase.Compressing => "Sıkıştırılıyor...",
            PayloadPhase.Appending => "Engine'e ekleniyor...",
            PayloadPhase.Verifying => "Doğrulanıyor...",
            PayloadPhase.Completed => "Tamamlandı",
            _ => string.Empty
        };

        if (!string.IsNullOrEmpty(p.CurrentItem)) ProgressText += "  " + p.CurrentItem;
    }

    // ===================================================================
    // Dönüşümler
    // ===================================================================

    /// <summary>Arayüzdeki alanlardan manifest üretir.</summary>
    public InstallManifest BuildManifest()
    {
        Guid.TryParse(ProductCode, out var code);

        return new InstallManifest
        {
            Product = new ProductInfo
            {
                Name = ProductName?.Trim() ?? string.Empty,
                Publisher = Publisher?.Trim() ?? string.Empty,
                Version = Version?.Trim() ?? string.Empty,
                ProductCode = code,
                Description = NullIfBlank(Description),
                HelpLink = NullIfBlank(HelpLink),
                IconAssetName = string.IsNullOrWhiteSpace(IconSourcePath) ? null : Path.GetFileName(IconSourcePath),
                UninstallIconAssetName = KaldirmaIkonAdi()
            },
            Install = new InstallOptions
            {
                DefaultInstallPath = DefaultInstallPath?.Trim() ?? string.Empty,
                AllowUserPathChange = AllowUserPathChange,
                MainExecutable = MainExecutable?.Trim() ?? string.Empty,
                Scope = Scope,
                Architecture = Architecture,
                RegisterInAddRemovePrograms = RegisterInAddRemovePrograms,
                CreateUninstaller = CreateUninstaller,
                CreateUninstallShortcut = CreateUninstallShortcut,
                OfferRunAfterInstall = OfferRunAfterInstall,
                AllowOverwriteExisting = AllowOverwriteExisting,
                AllowPortableMode = AllowPortableMode,
                AllowDowngrade = AllowDowngrade,
                CloseRunningApplications = CloseRunningApplications,
                AdditionalProcessesToClose = (AdditionalProcessesToClose ?? string.Empty)
                    .Split([';', ',', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList(),
                PostInstallCommands = ParseCommands(PostInstallCommands, PostInstallIgnoreFailure),
                PreUninstallCommands = ParseCommands(PreUninstallCommands, PreUninstallIgnoreFailure),
                OfferAutoStart = OfferAutoStart,
                AutoStartDefaultChecked = AutoStartDefaultChecked,
                AutoStartArguments = NullIfBlank(AutoStartArguments),
                // Arayüzü olmayan eski kapatma kancası: projeden okunduğu gibi korunur.
                PreUninstallArguments = _korunanKurulum.PreUninstallArguments,
                PreUninstallProcessName = _korunanKurulum.PreUninstallProcessName,
                PreUninstallTimeoutSeconds = _korunanKurulum.PreUninstallTimeoutSeconds,
                AutoStartRegistryValueName = _korunanKurulum.AutoStartRegistryValueName
            },
            // Arayüzde düzenlenmeyen bölümler: projeden okunduğu gibi korunur.
            CustomConfig = _korunanCustomConfig,
            Prerequisites = OnKosullariTopla(),
            Update = UpdateEnabled
                ? new UpdateOptions
                {
                    GitHubRepository = NullIfBlank(UpdateGitHubRepository),
                    FeedUrl = NullIfBlank(UpdateFeedUrl),
                    AssetPattern = string.IsNullOrWhiteSpace(UpdateAssetPattern) ? "*Setup*.exe" : UpdateAssetPattern.Trim(),
                    CreateCheckShortcut = UpdateCreateCheckShortcut,
                    CheckAtLogon = UpdateCheckAtLogon
                }
                : null,
            Shortcuts = new ShortcutOptions
            {
                OfferDesktopShortcut = OfferDesktopShortcut,
                DesktopShortcutDefaultChecked = DesktopShortcutDefaultChecked,
                OfferStartMenuShortcut = OfferStartMenuShortcut,
                StartMenuShortcutDefaultChecked = StartMenuShortcutDefaultChecked,
                StartMenuFolderName = NullIfBlank(StartMenuFolderName),
                ShortcutDisplayName = NullIfBlank(ShortcutDisplayName)
            },
            License = LicenseEnabled && !string.IsNullOrWhiteSpace(LicenseSourcePath)
                ? new LicenseInfo
                {
                    AssetName = Path.GetFileName(LicenseSourcePath),
                    Format = Path.GetExtension(LicenseSourcePath)
                                 .Equals(".rtf", StringComparison.OrdinalIgnoreCase)
                             ? LicenseFormat.Rtf : LicenseFormat.PlainText,
                    RequireAcceptance = LicenseRequireAcceptance
                }
                : null,
            Ui = new UiOptions
            {
                WindowTitle = NullIfBlank(WindowTitle),
                AccentColor = string.IsNullOrWhiteSpace(AccentColor) ? "#0078D4" : AccentColor.Trim(),
                BannerAssetName = string.IsNullOrWhiteSpace(BannerSourcePath) ? null : Path.GetFileName(BannerSourcePath),
                Language = Language,
                Theme = Theme.ToOptions(),
                ScreenshotsTitle = NullIfBlank(ScreenshotsTitle),
                ScreenshotsSubtitle = NullIfBlank(ScreenshotsSubtitle),
                Screenshots = EnumerateScreenshots()
                    .Select(x => new ScreenshotInfo
                    {
                        AssetName = x.AssetName,
                        Caption = NullIfBlank(x.Item.Caption)
                    })
                    .ToList()
            },
            Payload = new PayloadInfo { Compression = Compression }
        };
    }

    /// <summary>Arayüz durumunu proje nesnesine dönüştürür.</summary>
    public BuilderProject ToProject() => new()
    {
        Manifest = BuildManifest(),
        SourceDirectory = SourceDirectory,
        EngineTemplatePath = EngineTemplatePath,
        OutputSetupPath = OutputSetupPath,
        // Simge yolu proje dosyasinda saklanir; secim yoksa null yazilir.
        SetupIconSourcePath = NullIfBlank(SetupIconSourcePath),
        IconSourcePath = NullIfBlank(IconSourcePath),
        UninstallIconSourcePath = NullIfBlank(UninstallIconSourcePath),
        LicenseSourcePath = NullIfBlank(LicenseSourcePath),
        BannerSourcePath = NullIfBlank(BannerSourcePath),
        Screenshots = Screenshots
            .Select(s => new ScreenshotEntry(s.SourcePath, NullIfBlank(s.Caption)))
            .ToList(),
        ThemeImages = Theme.ToProjectImages(),
        ExcludePatterns = ExcludePatterns,
        Signing = new SigningSettings
        {
            Enabled = SigningEnabled,
            CertificatePath = NullIfBlank(SigningCertificatePath),
            CertificateThumbprint = NullIfBlank(SigningThumbprint),
            TimestampUrl = NullIfBlank(SigningTimestampUrl),
            SignToolPath = NullIfBlank(SignToolPath)
        },
        WebInstaller = new WebInstallerSettings
        {
            Enabled = WebInstallerEnabled,
            PackageUrl = NullIfBlank(WebInstallerPackageUrl)
        }
    };

    /// <summary>Proje nesnesini arayüze yükler.</summary>
    public void ApplyProject(BuilderProject project)
    {
        ArgumentNullException.ThrowIfNull(project);
        var m = project.Manifest;

        ProductName = m.Product.Name;
        Publisher = m.Product.Publisher;
        Version = m.Product.Version;
        ProductCode = m.Product.ProductCode.ToString("D");
        Description = m.Product.Description ?? string.Empty;
        HelpLink = m.Product.HelpLink ?? string.Empty;

        SourceDirectory = project.SourceDirectory;
        MainExecutable = m.Install.MainExecutable;
        ExcludePatterns = project.ExcludePatterns;

        DefaultInstallPath = m.Install.DefaultInstallPath;
        Scope = m.Install.Scope;
        Architecture = m.Install.Architecture;
        AllowUserPathChange = m.Install.AllowUserPathChange;
        RegisterInAddRemovePrograms = m.Install.RegisterInAddRemovePrograms;
        CreateUninstaller = m.Install.CreateUninstaller;
        CreateUninstallShortcut = m.Install.CreateUninstallShortcut;
        OfferRunAfterInstall = m.Install.OfferRunAfterInstall;
        AllowOverwriteExisting = m.Install.AllowOverwriteExisting;
        AllowPortableMode = m.Install.AllowPortableMode;
        CloseRunningApplications = m.Install.CloseRunningApplications;
        AdditionalProcessesToClose = string.Join("; ", m.Install.AdditionalProcessesToClose ?? []);
        PostInstallCommands = FormatCommands(m.Install.PostInstallCommands);
        PostInstallIgnoreFailure = m.Install.PostInstallCommands is { Count: > 0 } post && post.All(c => c.IgnoreFailure);
        PreUninstallCommands = FormatCommands(m.Install.PreUninstallCommands);
        PreUninstallIgnoreFailure = m.Install.PreUninstallCommands is not { Count: > 0 } pre || pre.All(c => c.IgnoreFailure);
        OfferAutoStart = m.Install.OfferAutoStart;
        AutoStartDefaultChecked = m.Install.AutoStartDefaultChecked;
        AutoStartArguments = m.Install.AutoStartArguments ?? string.Empty;
        _korunanKurulum = m.Install;
        _korunanCustomConfig = m.CustomConfig;
        // Hazır listede kimliği olanlar onay kutusuna dönüşür (her derlemede güncel
        // tanımla yeniden üretilir); diğerleri olduğu gibi korunur.
        var yuklenen = m.Prerequisites ?? [];
        foreach (var secim in PrerequisiteChoices)
            secim.IsSelected = yuklenen.Any(p => string.Equals(p.Id, secim.Preset.Id, StringComparison.OrdinalIgnoreCase));
        _korunanOnKosullar = [.. yuklenen.Where(p => PrerequisitePresets.Find(p.Id) is null)];
        OnPropertyChanged(nameof(CustomPrerequisitesSummary));

        OfferDesktopShortcut = m.Shortcuts.OfferDesktopShortcut;
        DesktopShortcutDefaultChecked = m.Shortcuts.DesktopShortcutDefaultChecked;
        OfferStartMenuShortcut = m.Shortcuts.OfferStartMenuShortcut;
        StartMenuShortcutDefaultChecked = m.Shortcuts.StartMenuShortcutDefaultChecked;
        StartMenuFolderName = m.Shortcuts.StartMenuFolderName ?? string.Empty;
        ShortcutDisplayName = m.Shortcuts.ShortcutDisplayName ?? string.Empty;

        LicenseEnabled = m.License is not null;
        LicenseSourcePath = project.LicenseSourcePath ?? string.Empty;
        LicenseRequireAcceptance = m.License?.RequireAcceptance ?? true;

        WindowTitle = m.Ui.WindowTitle ?? string.Empty;
        AccentColor = m.Ui.AccentColor;
        Theme.Apply(m.Ui.Theme, project.ThemeImages);
        Language = m.Ui.Language;
        IconSourcePath = project.IconSourcePath ?? string.Empty;
        BannerSourcePath = project.BannerSourcePath ?? string.Empty;

        ScreenshotsTitle = m.Ui.ScreenshotsTitle ?? string.Empty;
        ScreenshotsSubtitle = m.Ui.ScreenshotsSubtitle ?? string.Empty;

        Screenshots.Clear();
        foreach (var entry in project.Screenshots)
            Screenshots.Add(new ScreenshotItem
            {
                SourcePath = entry.SourcePath,
                Caption = entry.Caption ?? string.Empty
            });
        SelectedScreenshot = Screenshots.FirstOrDefault();

        SetupIconSourcePath = project.SetupIconSourcePath ?? string.Empty;

        // Proje dosyasinda yoksa hazir simgeye dus.
        UninstallIconSourcePath = project.UninstallIconSourcePath
                                  ?? UninstallIconLocator.Locate() ?? string.Empty;

        EngineTemplatePath = string.IsNullOrWhiteSpace(project.EngineTemplatePath)
            ? EngineLocator.Locate() ?? string.Empty
            : project.EngineTemplatePath;

        OutputSetupPath = project.OutputSetupPath;
        Compression = m.Payload.Compression;

        AllowDowngrade = m.Install.AllowDowngrade;

        UpdateEnabled = m.Update is not null;
        UpdateGitHubRepository = m.Update?.GitHubRepository ?? string.Empty;
        UpdateFeedUrl = m.Update?.FeedUrl ?? string.Empty;
        UpdateAssetPattern = m.Update?.AssetPattern ?? "*Setup*.exe";
        UpdateCreateCheckShortcut = m.Update?.CreateCheckShortcut ?? true;
        UpdateCheckAtLogon = m.Update?.CheckAtLogon ?? false;

        var sign = project.Signing ?? new SigningSettings();
        SigningEnabled = sign.Enabled;
        SigningCertificatePath = sign.CertificatePath ?? string.Empty;
        SigningThumbprint = sign.CertificateThumbprint ?? string.Empty;
        SigningTimestampUrl = sign.TimestampUrl ?? string.Empty;
        SignToolPath = sign.SignToolPath ?? string.Empty;

        WebInstallerEnabled = project.WebInstaller?.Enabled ?? false;
        WebInstallerPackageUrl = project.WebInstaller?.PackageUrl ?? string.Empty;
    }

    // ===================================================================
    // Yardımcılar
    // ===================================================================
    private IReadOnlyList<string> ParseExcludePatterns()
        => (ExcludePatterns ?? string.Empty)
            .Split(['\r', '\n', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

    /// <summary>
    /// Satır başına bir komut: <c>"dosya" bağımsız değişkenler</c> ya da <c>dosya bağımsız değişkenler</c>.
    /// Boş satırlar ve # ile başlayan satırlar yok sayılır.
    /// </summary>
    public static List<InstallCommand> ParseCommands(string? text, bool ignoreFailure)
    {
        var list = new List<InstallCommand>();
        foreach (var raw in (text ?? string.Empty).Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;

            string file, args;
            if (line.StartsWith('"'))
            {
                var end = line.IndexOf('"', 1);
                if (end < 0) { file = line.Trim('"'); args = string.Empty; }
                else { file = line[1..end]; args = line[(end + 1)..].Trim(); }
            }
            else
            {
                var space = line.IndexOf(' ');
                file = space < 0 ? line : line[..space];
                args = space < 0 ? string.Empty : line[(space + 1)..].Trim();
            }

            list.Add(new InstallCommand
            {
                FileName = file,
                Arguments = args.Length == 0 ? null : args,
                IgnoreFailure = ignoreFailure
            });
        }
        return list;
    }

    /// <summary><see cref="ParseCommands"/>'ın tersi.</summary>
    public static string FormatCommands(IEnumerable<InstallCommand>? commands)
        => string.Join(Environment.NewLine, (commands ?? []).Select(c =>
        {
            var file = c.FileName.Contains(' ') ? $"\"{c.FileName}\"" : c.FileName;
            return string.IsNullOrWhiteSpace(c.Arguments) ? file : $"{file} {c.Arguments}";
        }));

    private void AppendLog(string message)
        => LogLines.Add($"[{DateTime.Now:HH:mm:ss}] {message}");

    private static string? NullIfBlank(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB"];
        double value = bytes;
        var unit = 0;

        while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
        return unit == 0 ? $"{bytes} B" : $"{value:0.0} {units[unit]}";
    }
}
