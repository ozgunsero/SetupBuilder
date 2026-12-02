using System.Text.Json.Serialization;

namespace SetupBuilder.Core.Manifest;

/// <summary>Bir görselin alana nasıl yerleştirileceği.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ImageFit>))]
public enum ImageFit
{
    /// <summary>Alanı tamamen doldurur, en-boy oranı bozulabilir.</summary>
    Stretch = 0,

    /// <summary>Oranı koruyarak alanı kaplar, taşan kısım kırpılır.</summary>
    Cover = 1,

    /// <summary>Oranı koruyarak alana sığdırır, boşluk kalabilir.</summary>
    Contain = 2,

    /// <summary>Orijinal boyutta ortalar.</summary>
    Center = 3,

    /// <summary>Döşeyerek tekrarlar.</summary>
    Tile = 4
}

/// <summary>Düğmelerin çizim biçimi.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<WizardButtonStyle>))]
public enum WizardButtonStyle
{
    /// <summary>Windows'un standart düğme görünümü.</summary>
    System = 0,

    /// <summary>Düz renkli, kenarlıksız (modern görünüm).</summary>
    Flat = 1,

    /// <summary>Düz zemin + ince kenarlık.</summary>
    Outlined = 2
}

/// <summary>
/// Kurulum sihirbazının görsel teması.
/// </summary>
/// <remarks>
/// TASARIM: Renkler burada <c>#RRGGBB</c> METNİ olarak tutulur, System.Drawing.Color
/// olarak değil. Sebep: Core kütüphanesi UI'dan bağımsız kalmalı ve manifest.json
/// insan tarafından okunabilir/düzenlenebilir olmalı. Metinden renge çevirim
/// Engine tarafındaki WizardTheme sınıfında, hatalı değerler varsayılana düşerek yapılır.
///
/// Görseller arşivde <c>assets/</c> altında durur; burada yalnızca dosya adı tutulur.
/// </remarks>
public sealed class ThemeOptions
{
    // ================= Renkler =================

    /// <summary>İçerik alanının arka planı.</summary>
    public string WindowBackground { get; set; } = "#FFFFFF";

    /// <summary>Üst şeridin arka plan rengi (hero görseli yoksa görünen renk).</summary>
    public string HeaderBackground { get; set; } = "#0078D4";

    /// <summary>Üst şeritteki başlık rengi.</summary>
    public string HeaderTitleColor { get; set; } = "#FFFFFF";

    /// <summary>Üst şeritteki açıklama rengi.</summary>
    public string HeaderSubtitleColor { get; set; } = "#DCEBFA";

    /// <summary>Sayfa gövdesindeki metin rengi.</summary>
    public string BodyTextColor { get; set; } = "#202020";

    /// <summary>İkincil/ipucu metin rengi.</summary>
    public string MutedTextColor { get; set; } = "#6B6B6B";

    /// <summary>Alt düğme şeridinin arka planı.</summary>
    public string FooterBackground { get; set; } = "#F5F5F5";

    /// <summary>İnce ayırıcı çizgilerin rengi.</summary>
    public string SeparatorColor { get; set; } = "#E2E2E2";

    /// <summary>Vurgu rengi (ilerleme çubuğu, seçili öğeler).</summary>
    public string AccentColor { get; set; } = "#0078D4";

    /// <summary>Birincil düğme (İleri/Kur/Son) arka planı.</summary>
    public string PrimaryButtonBackground { get; set; } = "#0078D4";

    /// <summary>Birincil düğme yazı rengi.</summary>
    public string PrimaryButtonForeground { get; set; } = "#FFFFFF";

    /// <summary>İkincil düğme (Geri/İptal) arka planı.</summary>
    public string SecondaryButtonBackground { get; set; } = "#FFFFFF";

    /// <summary>İkincil düğme yazı rengi.</summary>
    public string SecondaryButtonForeground { get; set; } = "#303030";

    // ================= Görseller =================

    /// <summary>Üst şeridi kaplayan tam genişlik görsel; "assets/" altındaki ad.</summary>
    public string? HeaderImageAsset { get; set; }

    /// <summary>Üst görselin yerleşim biçimi.</summary>
    public ImageFit HeaderImageFit { get; set; } = ImageFit.Cover;

    /// <summary>
    /// Üst görselin üzerine metin okunurluğu için koyu bir perde çekilsin mi?
    /// Fotoğraf kullanıldığında başlık okunmaz hâle gelmesin diye.
    /// </summary>
    public bool HeaderImageOverlay { get; set; } = true;

    /// <summary>Perdenin koyuluğu (0 = yok, 100 = tamamen siyah).</summary>
    public int HeaderOverlayOpacity { get; set; } = 35;

    // ---- Tam ekran arka plan ----

    /// <summary>
    /// PENCERENİN TAMAMINI kaplayan arka plan görseli; "assets/" altındaki ad.
    /// </summary>
    /// <remarks>
    /// <see cref="BackgroundImageAsset"/> yalnızca içerik alanını kaplar.
    /// Bu ise üst şerit ve alt düğme şeridi dahil pencerenin tamamına yayılır:
    /// her yüzey, görselin kendi bölgesine düşen dilimini çizer, böylece
    /// tek parça bir görüntü elde edilir.
    /// </remarks>
    public string? FullBackgroundImageAsset { get; set; }

    /// <summary>Tam ekran arka planın yerleşim biçimi.</summary>
    public ImageFit FullBackgroundImageFit { get; set; } = ImageFit.Cover;

    /// <summary>
    /// Tam ekran arka planın üzerine çekilecek okunurluk perdesinin
    /// koyuluğu (0 = yok, 100 = tamamen siyah).
    /// </summary>
    public int FullBackgroundOverlayOpacity { get; set; } = 30;

    /// <summary>
    /// Üst şerit ve alt düğme şeridi kendi arka plan renkleri yerine
    /// tam ekran arka planı göstersin mi?
    /// </summary>
    /// <remarks>
    /// false ise görsel yalnızca içerik alanında görünür, şeritler düz renk kalır.
    /// true ise pencere kesintisiz tek bir görsel gibi görünür.
    /// </remarks>
    public bool TransparentChrome { get; set; } = true;

    /// <summary>İçerik alanının arka plan görseli; "assets/" altındaki ad.</summary>
    public string? BackgroundImageAsset { get; set; }

    /// <summary>Arka plan görselinin yerleşim biçimi.</summary>
    public ImageFit BackgroundImageFit { get; set; } = ImageFit.Cover;

    /// <summary>Sağ alt köşeye çizilecek filigran; "assets/" altındaki ad.</summary>
    public string? WatermarkAsset { get; set; }

    // ================= Yazı tipleri =================

    /// <summary>Başlık yazı tipi ailesi.</summary>
    public string TitleFontFamily { get; set; } = "Segoe UI Semibold";

    /// <summary>Başlık punto boyutu.</summary>
    public float TitleFontSize { get; set; } = 17f;

    /// <summary>Başlık kalın mı?</summary>
    public bool TitleBold { get; set; } = true;

    /// <summary>Gövde yazı tipi ailesi.</summary>
    public string BodyFontFamily { get; set; } = "Segoe UI";

    /// <summary>Gövde punto boyutu.</summary>
    public float BodyFontSize { get; set; } = 9.75f;

    // ================= Pencere ve düğmeler =================

    /// <summary>Pencere genişliği (istemci alanı, piksel).</summary>
    public int WindowWidth { get; set; } = 760;

    /// <summary>Pencere yüksekliği (istemci alanı, piksel).</summary>
    public int WindowHeight { get; set; } = 560;

    /// <summary>Üst şeridin yüksekliği.</summary>
    public int HeaderHeight { get; set; } = 150;

    /// <summary>Düğme çizim biçimi.</summary>
    public WizardButtonStyle ButtonStyle { get; set; } = WizardButtonStyle.Flat;

    /// <summary>Düğme köşe yuvarlaklığı (piksel). 0 = köşeli.</summary>
    public int ButtonCornerRadius { get; set; } = 4;

    /// <summary>Düğme yüksekliği.</summary>
    public int ButtonHeight { get; set; } = 34;

    /// <summary>Düğme genişliği.</summary>
    public int ButtonWidth { get; set; } = 112;

    /// <summary>Üst şeritte ürün ikonu gösterilsin mi?</summary>
    public bool ShowHeaderIcon { get; set; } = true;
}
