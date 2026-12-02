using System.Text.Json.Serialization;

namespace SetupBuilder.Core.Manifest;

/// <summary>Kurulumun kapsamı: tüm makine mi, yalnızca mevcut kullanıcı mı.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<InstallScope>))]
public enum InstallScope
{
    /// <summary>Program Files altına kurar, HKLM'e yazar, yönetici yetkisi ister.</summary>
    PerMachine = 0,

    /// <summary>%LocalAppData% altına kurar, HKCU'ya yazar, yönetici yetkisi gerekmez.</summary>
    PerUser = 1
}

/// <summary>Lisans metninin biçimi (Engine hangi kontrolde göstereceğini buna göre seçer).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LicenseFormat>))]
public enum LicenseFormat
{
    PlainText = 0,
    Rtf = 1
}

/// <summary>Payload arşivinin sıkıştırma yöntemi.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CompressionMethod>))]
public enum CompressionMethod
{
    /// <summary>
    /// Standart ZIP + Deflate. Arşiv herhangi bir zip aracıyla açılabilir (hata ayıklaması kolay),
    /// açma hızı en yüksektir. Varsayılan.
    /// </summary>
    Deflate = 0,

    /// <summary>
    /// ZIP girdileri sıkıştırılmadan (Stored) yazılır, ardından arşivin TAMAMI tek blok
    /// halinde Brotli ile sıkıştırılır. Dosyalar arası tekrarlardan faydalandığı için
    /// oran belirgin şekilde daha iyidir (özellikle çok sayıda benzer DLL'de).
    /// .NET içinde yerleşiktir; harici bağımlılık yoktur.
    /// </summary>
    Brotli = 1
}

/// <summary>Hedef mimari; disk alanı ve Program Files yolu seçimini etkiler.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TargetArchitecture>))]
public enum TargetArchitecture
{
    X64 = 0,
    X86 = 1,
    Arm64 = 2
}
