using SetupBuilder.Core.Manifest;

namespace SetupBuilder.Core.Payload;

/// <summary>Arşive "assets/" altına eklenecek yardımcı dosya (ikon, lisans, banner).</summary>
/// <param name="AssetName">Arşivdeki dosya adı. Örn: "license.rtf".</param>
/// <param name="SourcePath">Builder makinesindeki kaynak dosyanın tam yolu.</param>
public sealed record PayloadAsset(string AssetName, string SourcePath);

/// <summary>Bir Setup.exe üretmek için gereken tüm girdiler.</summary>
public sealed class PayloadBuildRequest
{
    /// <summary>Pakete gömülecek manifest. Payload istatistikleri Writer tarafından doldurulur.</summary>
    public required InstallManifest Manifest { get; init; }

    /// <summary>Kurulacak uygulamanın çıktı klasörü (alt klasörler dahil kopyalanır).</summary>
    public required string SourceDirectory { get; init; }

    /// <summary>Derlenmiş InstallerEngine.exe şablonunun yolu.</summary>
    public required string EngineTemplatePath { get; init; }

    /// <summary>Üretilecek nihai Setup.exe yolu.</summary>
    public required string OutputSetupPath { get; init; }

    /// <summary>İkon / lisans / banner gibi ek dosyalar.</summary>
    public IReadOnlyList<PayloadAsset> Assets { get; init; } = [];

    /// <summary>
    /// Hariç tutulacak dosya kalıpları. Göreli yola karşı eşlenir; <c>*</c> ve <c>?</c> desteklenir.
    /// Örn: "*.pdb", "logs\*".
    /// </summary>
    public IReadOnlyList<string> ExcludePatterns { get; init; } = ["*.pdb"];

    /// <summary>
    /// Üretilecek Setup.exe'ye özel simge. Belirtilmezse şablonun kendi simgesi kalır.
    /// </summary>
    /// <remarks>
    /// Simge, motor şablonundaki karelerin <b>üzerine yerinde</b> yazılır; dosya boyutu
    /// değişmez, bu yüzden payload ofsetleri ve .NET tek-dosya paketi bozulmaz.
    /// Ayrıntı için <see cref="IconResourcePatcher"/>.
    /// <para>
    /// Görüntüyü çözmek çekirdek kitaplığın işi değildir (Core'un görüntü bağımlılığı yok);
    /// istenen ölçüde piksel üretmeyi çağıran taraf üstlenir.
    /// </para>
    /// </remarks>
    public IconResourcePatcher.Rasterizer? SetupIconRasterizer { get; init; }

    /// <summary>
    /// Web kurulum paketi üretimi: kaynak klasör taranmaz, pakete yalnızca manifest ve
    /// ekler (simge, lisans, görseller) girer. Manifest'teki dosya istatistikleri ve
    /// <see cref="Manifest.PayloadInfo.RemotePackageUrl"/> çağıran tarafından doldurulmuş olmalıdır.
    /// </summary>
    public bool MetadataOnly { get; init; }
}

/// <summary>Başarılı bir derlemenin özeti.</summary>
public sealed class PayloadBuildResult
{
    public required string SetupPath { get; init; }
    public required int FileCount { get; init; }
    public required long UncompressedBytes { get; init; }
    public required long CompressedBytes { get; init; }
    public required long TotalSetupBytes { get; init; }
    public required string Sha256Hex { get; init; }

    /// <summary>Simge yamasinin sonucu; simge secilmediyse null.</summary>
    public string? IconMessage { get; init; }

    /// <summary>Sıkıştırma oranı (0..1). Küçük olması iyidir.</summary>
    public double Ratio => UncompressedBytes <= 0 ? 0 : (double)CompressedBytes / UncompressedBytes;
}
