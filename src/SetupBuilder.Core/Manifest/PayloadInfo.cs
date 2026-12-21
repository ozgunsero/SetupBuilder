namespace SetupBuilder.Core.Manifest;

/// <summary>
/// Arşivin kendisiyle ilgili üstveri. Engine bunu ilerleme çubuğunu
/// doğru ölçeklemek ve bütünlük kontrolü yapmak için kullanır.
/// </summary>
public sealed class PayloadInfo
{
    /// <summary>Kullanılan sıkıştırma yöntemi.</summary>
    public CompressionMethod Compression { get; set; } = CompressionMethod.Deflate;

    /// <summary>"files/" altındaki dosya sayısı.</summary>
    public int FileCount { get; set; }

    /// <summary>Açılmış (sıkıştırılmamış) toplam boyut, bayt.</summary>
    public long UncompressedBytes { get; set; }

    /// <summary>
    /// Web kurulum paketi: dosyalar bu pakette DEĞİL, bu adresteki tam Setup.exe'nin
    /// içindedir. Motor kurulum sırasında onu indirip doğrular ve dosyaları oradan çıkarır.
    /// Boşsa paket tam (çevrimdışı) pakettir.
    /// </summary>
    public string? RemotePackageUrl { get; set; }

    /// <summary>Uzaktaki tam paketin beklenen SHA-256 özeti (onaltılık). Zorunlu.</summary>
    public string? RemotePackageSha256 { get; set; }

    /// <summary>Uzaktaki tam paketin bayt cinsinden boyutu (ilerleme ve bilgi için).</summary>
    public long RemotePackageBytes { get; set; }

    /// <summary>Bu paket dosyaları içermeyen bir web kurulum paketi mi?</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsWebInstaller => !string.IsNullOrWhiteSpace(RemotePackageUrl);

    // NOT: Sıkıştırılmış boyut burada TUTULMAZ. manifest.json arşivin İÇİNDE olduğu için
    // yazılırken arşivin nihai boyutu henüz bilinemez (tavuk-yumurta). Otorite değer
    // footer'daki PayloadFooter.PayloadLength alanıdır.
}
