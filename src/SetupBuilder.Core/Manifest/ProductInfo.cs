namespace SetupBuilder.Core.Manifest;

/// <summary>
/// Kurulacak ürünün kimlik bilgileri. Büyük kısmı hem sihirbaz ekranlarında
/// hem de "Program Ekle/Kaldır" registry kaydında kullanılır.
/// </summary>
public sealed class ProductInfo
{
    /// <summary>Uygulama adı. Örn: "Acme Notes".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Yayıncı/şirket adı. Registry'de "Publisher" alanına yazılır.</summary>
    public string Publisher { get; set; } = string.Empty;

    /// <summary>Sürüm. "1.0.0" veya "1.0.0.0" biçiminde olmalı.</summary>
    public string Version { get; set; } = "1.0.0";

    /// <summary>
    /// Ürünün kalıcı kimliği. Registry Uninstall alt anahtar adı olarak kullanılır
    /// ve yükseltmelerde aynı kalmalıdır (aksi halde eski kayıt silinmez).
    /// </summary>
    public Guid ProductCode { get; set; } = Guid.NewGuid();

    /// <summary>Kısa açıklama (opsiyonel, hoş geldiniz ekranında gösterilir).</summary>
    public string? Description { get; set; }

    /// <summary>Destek/ürün web adresi. Registry "URLInfoAbout" alanı.</summary>
    public string? HelpLink { get; set; }

    /// <summary>Ürün ikonu; arşivde "assets/" altındaki dosya adı. Örn: "app.ico".</summary>
    public string? IconAssetName { get; set; }

    /// <summary>
    /// Kaldırma kısayolunun ikonu; arşivde "assets/" altındaki dosya adı.
    /// </summary>
    /// <remarks>
    /// NEDEN AYRI BİR KISAYOL: Uninstall.exe, Setup.exe'nin bayt dilimidir ve
    /// ikonunu ondan miras alır. Üretilmiş bir exe'nin PE kaynaklarını sonradan
    /// değiştirmek .NET single-file paketinin ve payload'ın ofsetlerini bozar.
    /// Bu yüzden ayırt edici kaldırma ikonu, hedeften bağımsız ikon taşıyabilen
    /// bir .lnk kısayoluna uygulanır.
    /// </remarks>
    public string? UninstallIconAssetName { get; set; }
}
