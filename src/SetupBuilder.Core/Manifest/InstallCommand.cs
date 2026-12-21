namespace SetupBuilder.Core.Manifest;

/// <summary>
/// Kurulumdan sonra ya da kaldırmadan önce çalıştırılacak bir komut.
/// </summary>
/// <remarks>
/// Uygulamanın kendi kaydını yapması için kullanılır: bağlam menüsü / COM kaydı,
/// dosya ilişkilendirmesi, hizmet kurulumu gibi. Komut kurulumla aynı yetkiyle
/// (makine geneli pakette yönetici olarak) ve pencere açmadan çalışır.
/// <para>
/// <see cref="FileName"/> ve <see cref="Arguments"/> içinde <see cref="PathTokens"/>
/// jetonları ve <c>{InstallDir}</c> (gerçek kurulum dizini) kullanılabilir.
/// Göreli <see cref="FileName"/> kurulum dizinine göre çözülür.
/// </para>
/// </remarks>
public sealed class InstallCommand
{
    /// <summary>Çalıştırılacak dosya. Örn: "MyApp.exe" veya "{InstallDir}\tools\reg.exe".</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>Komut satırı bağımsız değişkenleri (isteğe bağlı).</summary>
    public string? Arguments { get; set; }

    /// <summary>En uzun bekleme süresi (saniye). Aşılırsa süreç sonlandırılır.</summary>
    public int TimeoutSeconds { get; set; } = 120;

    /// <summary>
    /// true ise sıfırdan farklı çıkış kodu, zaman aşımı ya da başlatma hatası işlemi
    /// durdurmaz. false ise kurulum geri alınır, kaldırma iptal edilir.
    /// </summary>
    public bool IgnoreFailure { get; set; }

    /// <summary>Günlük ve hata iletileri için okunur biçim.</summary>
    public override string ToString()
        => string.IsNullOrWhiteSpace(Arguments) ? FileName : $"{FileName} {Arguments}";
}
