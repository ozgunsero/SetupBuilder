namespace SetupBuilder.Core.Payload;

/// <summary>İşlemin hangi aşamada olduğunu belirtir.</summary>
public enum PayloadPhase
{
    /// <summary>Kaynak klasör taranıyor, dosya listesi ve boyut hesaplanıyor.</summary>
    Scanning,
    /// <summary>Arşiv oluşturuluyor / sıkıştırılıyor.</summary>
    Compressing,
    /// <summary>Arşiv, Engine şablonunun sonuna ekleniyor.</summary>
    Appending,
    /// <summary>SHA-256 bütünlük doğrulaması yapılıyor.</summary>
    Verifying,
    /// <summary>Dosyalar hedef dizine çıkarılıyor.</summary>
    Extracting,
    /// <summary>Eksik ön koşullar indiriliyor / kuruluyor.</summary>
    InstallingPrerequisites,
    /// <summary>Web kurulum paketi: tam paket indiriliyor.</summary>
    DownloadingPackage,
    /// <summary>İşlem tamamlandı.</summary>
    Completed
}

/// <summary>
/// Uzun süren payload işlemleri için ilerleme bildirimi.
/// Hem Builder'ın derleme ekranı hem de Engine'in ilerleme çubuğu bunu tüketir.
/// </summary>
/// <param name="Phase">Geçerli aşama.</param>
/// <param name="CurrentItem">İşlenmekte olan dosyanın göreli yolu (varsa).</param>
/// <param name="BytesProcessed">Şu ana kadar işlenen bayt.</param>
/// <param name="BytesTotal">Toplam işlenecek bayt. 0 ise bilinmiyor demektir.</param>
public readonly record struct PayloadProgress(
    PayloadPhase Phase,
    string? CurrentItem,
    long BytesProcessed,
    long BytesTotal)
{
    /// <summary>0..100 arası yüzde. Toplam bilinmiyorsa 0 döner.</summary>
    public double Percent => BytesTotal <= 0
        ? 0
        : Math.Clamp(BytesProcessed * 100d / BytesTotal, 0, 100);
}
