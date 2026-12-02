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

    // NOT: Sıkıştırılmış boyut burada TUTULMAZ. manifest.json arşivin İÇİNDE olduğu için
    // yazılırken arşivin nihai boyutu henüz bilinemez (tavuk-yumurta). Otorite değer
    // footer'daki PayloadFooter.PayloadLength alanıdır.
}
