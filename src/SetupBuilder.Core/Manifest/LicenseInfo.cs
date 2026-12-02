namespace SetupBuilder.Core.Manifest;

/// <summary>EULA / lisans anlaşması ayarları. Null ise lisans adımı atlanır.</summary>
public sealed class LicenseInfo
{
    /// <summary>Arşivde "assets/" altındaki lisans dosyasının adı. Örn: "license.rtf".</summary>
    public string AssetName { get; set; } = string.Empty;

    /// <summary>Metin biçimi; Engine RichTextBox'ı buna göre doldurur.</summary>
    public LicenseFormat Format { get; set; } = LicenseFormat.PlainText;

    /// <summary>
    /// Kullanıcının "Kabul ediyorum" seçmesi zorunlu olsun mu?
    /// false ise metin yalnızca bilgilendirme amaçlı gösterilir.
    /// </summary>
    public bool RequireAcceptance { get; set; } = true;
}
