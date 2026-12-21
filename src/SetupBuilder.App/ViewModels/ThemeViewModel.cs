using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SetupBuilder.App.Models;
using SetupBuilder.App.Services;
using SetupBuilder.Core.Manifest;
using SetupBuilder.Core.Payload;

namespace SetupBuilder.App.ViewModels;

/// <summary>
/// Tema sekmesinin görünüm modeli.
/// </summary>
/// <remarks>
/// Tema ayarları MainViewModel'i şişirmesin diye ayrı tutuldu; XAML'de
/// <c>{Binding Theme.HeaderBackground}</c> şeklinde erişilir.
///
/// Görsellerin arşiv içi adları "theme_" ile başlar; ekran görüntüleri
/// ("shot01_...") ve ürün ikonuyla çakışmasın diye.
/// </remarks>
public sealed partial class ThemeViewModel : ObservableObject
{
    private const string AssetPrefix = "theme_";

    private readonly IDialogService _dialogs;

    public ThemeViewModel(IDialogService dialogs)
        => _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));

    // ================= Renkler =================
    [ObservableProperty] private string _windowBackground = "#FFFFFF";
    [ObservableProperty] private string _headerBackground = "#0078D4";
    [ObservableProperty] private string _headerTitleColor = "#FFFFFF";
    [ObservableProperty] private string _headerSubtitleColor = "#DCEBFA";
    [ObservableProperty] private string _bodyTextColor = "#202020";
    [ObservableProperty] private string _mutedTextColor = "#6B6B6B";
    [ObservableProperty] private string _footerBackground = "#F5F5F5";
    [ObservableProperty] private string _separatorColor = "#E2E2E2";
    [ObservableProperty] private string _accentColor = "#0078D4";
    [ObservableProperty] private string _primaryButtonBackground = "#0078D4";
    [ObservableProperty] private string _primaryButtonForeground = "#FFFFFF";
    [ObservableProperty] private string _secondaryButtonBackground = "#FFFFFF";
    [ObservableProperty] private string _secondaryButtonForeground = "#303030";

    // ================= Görseller =================
    [ObservableProperty] private string _headerImagePath = string.Empty;
    [ObservableProperty] private ImageFit _headerImageFit = ImageFit.Cover;
    [ObservableProperty] private bool _headerImageOverlay = true;
    [ObservableProperty] private int _headerOverlayOpacity = 35;

    [ObservableProperty] private string _fullBackgroundImagePath = string.Empty;
    [ObservableProperty] private ImageFit _fullBackgroundImageFit = ImageFit.Cover;
    [ObservableProperty] private int _fullBackgroundOverlayOpacity = 30;
    [ObservableProperty] private bool _transparentChrome = true;

    [ObservableProperty] private string _backgroundImagePath = string.Empty;
    [ObservableProperty] private ImageFit _backgroundImageFit = ImageFit.Cover;

    [ObservableProperty] private string _watermarkPath = string.Empty;

    // ================= Yazı tipleri =================
    [ObservableProperty] private string _titleFontFamily = "Segoe UI Semibold";
    [ObservableProperty] private double _titleFontSize = 17;
    [ObservableProperty] private bool _titleBold = true;
    [ObservableProperty] private string _bodyFontFamily = "Segoe UI";
    [ObservableProperty] private double _bodyFontSize = 9.75;

    // ================= Pencere ve düğmeler =================
    [ObservableProperty] private int _windowWidth = 760;
    [ObservableProperty] private int _windowHeight = 560;
    [ObservableProperty] private int _headerHeight = 150;
    [ObservableProperty] private WizardButtonStyle _buttonStyle = WizardButtonStyle.Flat;
    [ObservableProperty] private int _buttonCornerRadius = 4;
    [ObservableProperty] private int _buttonWidth = 112;
    [ObservableProperty] private int _buttonHeight = 34;
    [ObservableProperty] private bool _showHeaderIcon = true;

    // Açılır liste kaynakları
    public IReadOnlyList<ImageFit> ImageFits { get; } = Enum.GetValues<ImageFit>();
    public IReadOnlyList<WizardButtonStyle> ButtonStyles { get; } = Enum.GetValues<WizardButtonStyle>();
    public IReadOnlyList<string> FontFamilies { get; } =
    [
        "Segoe UI", "Segoe UI Semibold", "Segoe UI Light",
        "Arial", "Calibri", "Tahoma", "Verdana", "Consolas", "Georgia"
    ];

    // ===================================================================
    // Görsel seçiciler
    // ===================================================================
    private const string ImageFilter = "Görsel (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp";

    [RelayCommand]
    private void BrowseHeaderImage()
    {
        var path = _dialogs.PickFile("Üst şerit görselini seçin", ImageFilter);
        if (path is not null) HeaderImagePath = path;
    }

    [RelayCommand]
    private void BrowseFullBackgroundImage()
    {
        var path = _dialogs.PickFile("Tam ekran arka plan görselini seçin", ImageFilter);
        if (path is not null) FullBackgroundImagePath = path;
    }

    [RelayCommand] private void ClearFullBackgroundImage() => FullBackgroundImagePath = string.Empty;

    [RelayCommand]
    private void BrowseBackgroundImage()
    {
        var path = _dialogs.PickFile("Arka plan görselini seçin", ImageFilter);
        if (path is not null) BackgroundImagePath = path;
    }

    [RelayCommand]
    private void BrowseWatermark()
    {
        var path = _dialogs.PickFile("Filigran görselini seçin", ImageFilter);
        if (path is not null) WatermarkPath = path;
    }

    [RelayCommand] private void ClearHeaderImage() => HeaderImagePath = string.Empty;
    [RelayCommand] private void ClearBackgroundImage() => BackgroundImagePath = string.Empty;
    [RelayCommand] private void ClearWatermark() => WatermarkPath = string.Empty;


    // ===================================================================
    // Hazır tema görselleri
    // ===================================================================

    /// <summary>
    /// Builder ile birlikte gelen hazır arka planların bulunduğu klasör.
    /// </summary>
    /// <remarks>
    /// Builder üç şekilde çalışabilir; üçünde de klasörün bulunması gerekir:
    ///   1. Yayınlanmış exe    -> exe'nin yanındaki "temalar" klasörü
    ///   2. dotnet run         -> solution kökündeki "assets\temalar"
    ///   3. Visual Studio F5   -> aynı şekilde solution kökü üzerinden
    ///
    /// Klasör bulunamazsa hazır temalar yine de çalışır; yalnızca arka plan
    /// görseli boş kalır. Kozmetik bir eksik yüzünden hata vermek anlamsız.
    /// </remarks>
    private static string? TemaKlasoru()
    {
        var yan = Path.Combine(AppContext.BaseDirectory, "temalar");
        if (Directory.Exists(yan)) return yan;

        var dizin = new DirectoryInfo(AppContext.BaseDirectory);
        for (var derinlik = 0; derinlik < 8 && dizin is not null; derinlik++, dizin = dizin.Parent)
        {
            if (!File.Exists(Path.Combine(dizin.FullName, "SetupBuilder.sln"))) continue;

            var aday = Path.Combine(dizin.FullName, "assets", "temalar");
            if (Directory.Exists(aday)) return aday;
            break;
        }

        // Tek EXE taşınabilir sürüm: exe'ye gömülü temalar.
        return Services.EmbeddedBundleExtractor.GetThemesDirectory();
    }

    /// <summary>Hazır arka planın tam yolunu verir; yoksa boş metin.</summary>
    private static string TemaGorseli(string dosyaAdi)
    {
        var klasor = TemaKlasoru();
        if (klasor is null) return string.Empty;

        var yol = Path.Combine(klasor, dosyaAdi);
        return File.Exists(yol) ? yol : string.Empty;
    }

    /// <summary>
    /// Koyu arka plan görseli kullanan temalar için ortak ayarlar.
    /// </summary>
    /// <remarks>
    /// Görsel zaten koyu olduğu için perde düşük tutulur; yüksek perde
    /// görseli tamamen öldürüp düz siyah bir zemin bırakır.
    /// </remarks>
    private void KoyuGorselDuzeni(string dosyaAdi, int perde)
    {
        FullBackgroundImagePath = TemaGorseli(dosyaAdi);
        FullBackgroundImageFit = ImageFit.Cover;
        FullBackgroundOverlayOpacity = perde;
        TransparentChrome = true;

        // Görselli temalarda üst şeride ayrıca görsel koymak kalabalık yapar.
        HeaderImagePath = string.Empty;

        ButtonStyle = WizardButtonStyle.Flat;
        ButtonCornerRadius = 6;
        HeaderHeight = 150;
        TitleFontFamily = "Segoe UI Semibold";
        BodyFontFamily = "Segoe UI";
        TitleFontSize = 17;
        BodyFontSize = 9.75;
    }

    // ===================================================================
    // Hazır temalar
    // ===================================================================

    [RelayCommand]
    private void PresetBlue() => ApplyPalette(
        window: "#FFFFFF", header: "#0078D4", headerTitle: "#FFFFFF", headerSub: "#DCEBFA",
        body: "#202020", muted: "#6B6B6B", footer: "#F5F5F5", separator: "#E2E2E2",
        accent: "#0078D4", primaryBack: "#0078D4", primaryFore: "#FFFFFF",
        secondaryBack: "#FFFFFF", secondaryFore: "#303030");

    [RelayCommand]
    private void PresetDark() => ApplyPalette(
        window: "#1E1E1E", header: "#111111", headerTitle: "#FFFFFF", headerSub: "#B8B8B8",
        body: "#E8E8E8", muted: "#9A9A9A", footer: "#161616", separator: "#333333",
        accent: "#4CC2FF", primaryBack: "#4CC2FF", primaryFore: "#0A0A0A",
        secondaryBack: "#2A2A2A", secondaryFore: "#E8E8E8");

    [RelayCommand]
    private void PresetCorporate() => ApplyPalette(
        window: "#FBFBFB", header: "#123B5E", headerTitle: "#FFFFFF", headerSub: "#BBD2E4",
        body: "#1F2933", muted: "#6E7B87", footer: "#EEF2F5", separator: "#D6DEE5",
        accent: "#1F7A55", primaryBack: "#1F7A55", primaryFore: "#FFFFFF",
        secondaryBack: "#FFFFFF", secondaryFore: "#1F2933");

    [RelayCommand]
    private void PresetClassic()
    {
        // Wise/InstallShield dönemi: gri gövde, lacivert şerit, köşeli düğmeler.
        ApplyPalette(
            window: "#F0F0F0", header: "#2E3B55", headerTitle: "#FFFFFF", headerSub: "#C7CFDD",
            body: "#000000", muted: "#555555", footer: "#E4E4E4", separator: "#B9B9B9",
            accent: "#2E3B55", primaryBack: "#E4E4E4", primaryFore: "#000000",
            secondaryBack: "#E4E4E4", secondaryFore: "#000000");

        ButtonStyle = WizardButtonStyle.Outlined;
        ButtonCornerRadius = 0;
        TitleFontFamily = "Tahoma";
        BodyFontFamily = "Tahoma";
        TitleFontSize = 14;
        BodyFontSize = 9;
        HeaderHeight = 110;
    }


    // ---- Koyu arka plan görselli temalar ----

    [RelayCommand]
    private void PresetGeceMavisi()
    {
        ApplyPalette(
            window: "#0C1725", header: "#0C1725", headerTitle: "#FFFFFF", headerSub: "#AFC6E0",
            body: "#E9F0F8", muted: "#9BB0C6", footer: "#0A1320", separator: "#1E2C3E",
            accent: "#3D8BFD", primaryBack: "#2F7BEA", primaryFore: "#FFFFFF",
            secondaryBack: "#1B2838", secondaryFore: "#DCE7F3");

        KoyuGorselDuzeni("01-gece-mavisi.png", perde: 18);
    }

    [RelayCommand]
    private void PresetDerinMavi()
    {
        ApplyPalette(
            window: "#081426", header: "#081426", headerTitle: "#FFFFFF", headerSub: "#A8C4E6",
            body: "#EAF2FB", muted: "#93AAC6", footer: "#060F1D", separator: "#17273D",
            accent: "#4FA3F7", primaryBack: "#1E6FD9", primaryFore: "#FFFFFF",
            secondaryBack: "#14243A", secondaryFore: "#D9E6F5");

        KoyuGorselDuzeni("02-derin-mavi.png", perde: 15);
    }

    [RelayCommand]
    private void PresetVeriAgi()
    {
        ApplyPalette(
            window: "#0A1020", header: "#0A1020", headerTitle: "#FFFFFF", headerSub: "#A6B6D2",
            body: "#E6EDF8", muted: "#8E9CB6", footer: "#070C19", separator: "#1A2338",
            accent: "#5B8DEF", primaryBack: "#3A6FD8", primaryFore: "#FFFFFF",
            secondaryBack: "#141C2E", secondaryFore: "#D5DEEE");

        KoyuGorselDuzeni("03-veri-agi.png", perde: 22);
    }

    [RelayCommand]
    private void PresetIsikIzleri()
    {
        ApplyPalette(
            window: "#070A0F", header: "#070A0F", headerTitle: "#FFFFFF", headerSub: "#B4BECC",
            body: "#ECEFF4", muted: "#8B94A3", footer: "#05080C", separator: "#171C25",
            accent: "#38A8FF", primaryBack: "#0F7FD4", primaryFore: "#FFFFFF",
            secondaryBack: "#11161F", secondaryFore: "#DCE2EA");

        KoyuGorselDuzeni("04-isik-izleri.png", perde: 12);
    }

    [RelayCommand]
    private void PresetMorUfuk()
    {
        ApplyPalette(
            window: "#0E1020", header: "#0E1020", headerTitle: "#FFFFFF", headerSub: "#C3B4E4",
            body: "#EFEAF9", muted: "#A093BE", footer: "#0A0C19", separator: "#221C3A",
            accent: "#9B6BE8", primaryBack: "#7A4FD1", primaryFore: "#FFFFFF",
            secondaryBack: "#191631", secondaryFore: "#E0D8F2");

        KoyuGorselDuzeni("05-mor-ufuk.png", perde: 16);
    }

    // ---- Görselsiz açık tema ----

    [RelayCommand]
    private void PresetKagit()
    {
        // Görselsiz, yüksek kontrastlı, dingin: kurumsal ortamlarda
        // arka plan görseli istenmeyen durumlar için.
        ApplyPalette(
            window: "#FCFCFA", header: "#F2F0EA", headerTitle: "#23211C", headerSub: "#6B665C",
            body: "#23211C", muted: "#7A756A", footer: "#F2F0EA", separator: "#DED9CE",
            accent: "#B4762B", primaryBack: "#23211C", primaryFore: "#FCFCFA",
            secondaryBack: "#FCFCFA", secondaryFore: "#23211C");

        FullBackgroundImagePath = string.Empty;
        HeaderImagePath = string.Empty;
        BackgroundImagePath = string.Empty;
        TransparentChrome = false;
        ButtonStyle = WizardButtonStyle.Outlined;
        ButtonCornerRadius = 2;
        HeaderHeight = 120;
        TitleFontFamily = "Georgia";
        BodyFontFamily = "Segoe UI";
        TitleFontSize = 18;
        BodyFontSize = 9.75;
    }

    private void ApplyPalette(
        string window, string header, string headerTitle, string headerSub,
        string body, string muted, string footer, string separator,
        string accent, string primaryBack, string primaryFore,
        string secondaryBack, string secondaryFore)
    {
        WindowBackground = window;
        HeaderBackground = header;
        HeaderTitleColor = headerTitle;
        HeaderSubtitleColor = headerSub;
        BodyTextColor = body;
        MutedTextColor = muted;
        FooterBackground = footer;
        SeparatorColor = separator;
        AccentColor = accent;
        PrimaryButtonBackground = primaryBack;
        PrimaryButtonForeground = primaryFore;
        SecondaryButtonBackground = secondaryBack;
        SecondaryButtonForeground = secondaryFore;
    }

    // ===================================================================
    // Dönüşümler
    // ===================================================================

    /// <summary>Arayüzdeki değerlerden manifest tema nesnesi üretir.</summary>
    public ThemeOptions ToOptions() => new()
    {
        WindowBackground = WindowBackground,
        HeaderBackground = HeaderBackground,
        HeaderTitleColor = HeaderTitleColor,
        HeaderSubtitleColor = HeaderSubtitleColor,
        BodyTextColor = BodyTextColor,
        MutedTextColor = MutedTextColor,
        FooterBackground = FooterBackground,
        SeparatorColor = SeparatorColor,
        AccentColor = AccentColor,
        PrimaryButtonBackground = PrimaryButtonBackground,
        PrimaryButtonForeground = PrimaryButtonForeground,
        SecondaryButtonBackground = SecondaryButtonBackground,
        SecondaryButtonForeground = SecondaryButtonForeground,

        HeaderImageAsset = AssetName(HeaderImagePath),
        HeaderImageFit = HeaderImageFit,
        HeaderImageOverlay = HeaderImageOverlay,
        HeaderOverlayOpacity = HeaderOverlayOpacity,
        FullBackgroundImageAsset = AssetName(FullBackgroundImagePath),
        FullBackgroundImageFit = FullBackgroundImageFit,
        FullBackgroundOverlayOpacity = FullBackgroundOverlayOpacity,
        TransparentChrome = TransparentChrome,
        BackgroundImageAsset = AssetName(BackgroundImagePath),
        BackgroundImageFit = BackgroundImageFit,
        WatermarkAsset = AssetName(WatermarkPath),

        TitleFontFamily = TitleFontFamily,
        TitleFontSize = (float)TitleFontSize,
        TitleBold = TitleBold,
        BodyFontFamily = BodyFontFamily,
        BodyFontSize = (float)BodyFontSize,

        WindowWidth = WindowWidth,
        WindowHeight = WindowHeight,
        HeaderHeight = HeaderHeight,
        ButtonStyle = ButtonStyle,
        ButtonCornerRadius = ButtonCornerRadius,
        ButtonWidth = ButtonWidth,
        ButtonHeight = ButtonHeight,
        ShowHeaderIcon = ShowHeaderIcon
    };

    /// <summary>Pakete eklenecek tema görsellerini verir.</summary>
    public IEnumerable<PayloadAsset> GetAssets()
    {
        foreach (var path in new[] { HeaderImagePath, FullBackgroundImagePath, BackgroundImagePath, WatermarkPath })
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) continue;
            yield return new PayloadAsset(AssetName(path)!, path);
        }
    }

    /// <summary>Kaynak yollarını proje dosyasına yazmak için toplar.</summary>
    public ThemeImagePaths ToProjectImages() => new()
    {
        HeaderImage = NullIfBlank(HeaderImagePath),
        FullBackgroundImage = NullIfBlank(FullBackgroundImagePath),
        BackgroundImage = NullIfBlank(BackgroundImagePath),
        Watermark = NullIfBlank(WatermarkPath)
    };

    /// <summary>Projeden okunan tema ayarlarını arayüze yükler.</summary>
    public void Apply(ThemeOptions? options, ThemeImagePaths? images)
    {
        options ??= new ThemeOptions();
        images ??= new ThemeImagePaths();

        WindowBackground = options.WindowBackground;
        HeaderBackground = options.HeaderBackground;
        HeaderTitleColor = options.HeaderTitleColor;
        HeaderSubtitleColor = options.HeaderSubtitleColor;
        BodyTextColor = options.BodyTextColor;
        MutedTextColor = options.MutedTextColor;
        FooterBackground = options.FooterBackground;
        SeparatorColor = options.SeparatorColor;
        AccentColor = options.AccentColor;
        PrimaryButtonBackground = options.PrimaryButtonBackground;
        PrimaryButtonForeground = options.PrimaryButtonForeground;
        SecondaryButtonBackground = options.SecondaryButtonBackground;
        SecondaryButtonForeground = options.SecondaryButtonForeground;

        HeaderImagePath = images.HeaderImage ?? string.Empty;
        HeaderImageFit = options.HeaderImageFit;
        HeaderImageOverlay = options.HeaderImageOverlay;
        HeaderOverlayOpacity = options.HeaderOverlayOpacity;
        FullBackgroundImagePath = images.FullBackgroundImage ?? string.Empty;
        FullBackgroundImageFit = options.FullBackgroundImageFit;
        FullBackgroundOverlayOpacity = options.FullBackgroundOverlayOpacity;
        TransparentChrome = options.TransparentChrome;
        BackgroundImagePath = images.BackgroundImage ?? string.Empty;
        BackgroundImageFit = options.BackgroundImageFit;
        WatermarkPath = images.Watermark ?? string.Empty;

        TitleFontFamily = options.TitleFontFamily;
        TitleFontSize = options.TitleFontSize;
        TitleBold = options.TitleBold;
        BodyFontFamily = options.BodyFontFamily;
        BodyFontSize = options.BodyFontSize;

        WindowWidth = options.WindowWidth;
        WindowHeight = options.WindowHeight;
        HeaderHeight = options.HeaderHeight;
        ButtonStyle = options.ButtonStyle;
        ButtonCornerRadius = options.ButtonCornerRadius;
        ButtonWidth = options.ButtonWidth;
        ButtonHeight = options.ButtonHeight;
        ShowHeaderIcon = options.ShowHeaderIcon;
    }

    /// <summary>Kaynak yoldan arşiv içi ad üretir. Yol boşsa null.</summary>
    private static string? AssetName(string? path)
        => string.IsNullOrWhiteSpace(path)
            ? null
            : AssetPrefix + PathTokens.SanitizeFolderName(Path.GetFileName(path));

    private static string? NullIfBlank(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
