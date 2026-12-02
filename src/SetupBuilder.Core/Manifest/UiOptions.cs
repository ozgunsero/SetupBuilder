namespace SetupBuilder.Core.Manifest;

/// <summary>Sihirbaz penceresinin görünüm ayarları.</summary>
public sealed class UiOptions
{
    /// <summary>Pencere başlığı. Boş ise "{ProductName} Kurulumu" üretilir.</summary>
    public string? WindowTitle { get; set; }

    /// <summary>
    /// Vurgu rengi (#RRGGBB).
    /// </summary>
    /// <remarks>
    /// GERİYE UYUMLULUK: Tema sisteminden önce tek renk ayarı buydu.
    /// Artık asıl kaynak <see cref="Theme"/>; bu alan eski paketler için korunuyor.
    /// </remarks>
    public string AccentColor { get; set; } = "#0078D4";

    /// <summary>Karşılama ekranındaki dikey görsel; "assets/" altındaki dosya adı (opsiyonel).</summary>
    public string? BannerAssetName { get; set; }

    /// <summary>Arayüz dili. "tr" veya "en".</summary>
    public string Language { get; set; } = "tr";

    /// <summary>Sihirbazın görsel teması: renkler, görseller, yazı tipleri, düğme stili.</summary>
    public ThemeOptions Theme { get; set; } = new();

    /// <summary>
    /// Tanıtım sayfasında gösterilecek ekran görüntüleri.
    /// Liste boşsa bu sihirbaz adımı hiç oluşturulmaz.
    /// </summary>
    public List<ScreenshotInfo> Screenshots { get; set; } = [];

    /// <summary>Ekran görüntüleri sayfasının başlığı. Boş ise dil paketindeki varsayılan.</summary>
    public string? ScreenshotsTitle { get; set; }

    /// <summary>Ekran görüntüleri sayfasının açıklaması. Boş ise dil paketindeki varsayılan.</summary>
    public string? ScreenshotsSubtitle { get; set; }
}
