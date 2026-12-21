namespace SetupBuilder.Core.Manifest;

/// <summary>
/// Payload arşivinin kökündeki <c>manifest.json</c> dosyasının kök modeli.
/// Builder App bu nesneyi üretip serileştirir, Installer Engine okuyup davranışını buna göre kurar.
/// </summary>
/// <remarks>
/// ŞEMA UYUMLULUK KURALI:
/// - Yeni alan eklemek geriye dönük uyumludur (eski Engine bilmediği alanı yok sayar).
/// - Alan silmek / yeniden adlandırmak / anlamını değiştirmek
///   <see cref="ManifestConstants.CurrentSchemaVersion"/> artışı gerektirir.
/// - Engine, okuduğu <see cref="SchemaVersion"/> kendi desteklediğinden büyükse
///   kullanıcıya "bu kurulum paketi daha yeni bir sürümle üretilmiş" hatası vermelidir.
/// </remarks>
public sealed class InstallManifest
{
    /// <summary>Bu manifest'i üreten şemanın sürümü.</summary>
    public int SchemaVersion { get; set; } = ManifestConstants.CurrentSchemaVersion;

    /// <summary>Ürün kimlik bilgileri.</summary>
    public ProductInfo Product { get; set; } = new();

    /// <summary>Kurulum hedefi ve davranış ayarları.</summary>
    public InstallOptions Install { get; set; } = new();

    /// <summary>Kısayol ayarları.</summary>
    public ShortcutOptions Shortcuts { get; set; } = new();

    /// <summary>Lisans anlaşması ayarları. Null ise lisans adımı gösterilmez.</summary>
    public LicenseInfo? License { get; set; }

    /// <summary>Sihirbaz görünüm ayarları.</summary>
    public UiOptions Ui { get; set; } = new();

    /// <summary>Arşiv üstverisi.</summary>
    public PayloadInfo Payload { get; set; } = new();

    /// <summary>Kurulum öncesi denetlenen ve eksikse sessiz kurulan ön-gereksinimler.</summary>
    public List<PrerequisiteItem> Prerequisites { get; set; } = [];

    /// <summary>Otomatik güncelleme (null ise kapalı).</summary>
    public UpdateOptions? Update { get; set; }

    /// <summary>İsteğe bağlı özel yapılandırma sayfası (null ise gösterilmez).</summary>
    public CustomConfigPageOptions? CustomConfig { get; set; }

    /// <summary>Paketin üretildiği an (UTC). Teşhis amaçlı.</summary>
    public DateTimeOffset BuiltAtUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Paketi üreten Builder App sürümü. Teşhis amaçlı.</summary>
    public string BuilderVersion { get; set; } = ManifestConstants.BuilderVersion;
}
