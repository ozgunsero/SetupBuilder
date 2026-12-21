namespace SetupBuilder.Core.Manifest;

/// <summary>
/// Kurulan uygulamanın otomatik güncellemesi. Kaynak olarak bir GitHub deposunun
/// Releases sayfası ya da basit bir JSON akışı kullanılır.
/// </summary>
/// <remarks>
/// Güncelleyici, kurulum dizinine bırakılan <c>Uninstall.exe</c>'nin kendisidir
/// (aynı motor): <c>Uninstall.exe --update</c> en son sürümü denetler, daha yeniyse
/// kullanıcıya sorar, yeni Setup.exe'yi indirip SHA-256 ile doğrular ve çalıştırır.
/// Uygulama kendi "Güncellemeleri denetle" menüsünden bu komutu çağırabilir.
/// <para>
/// JSON akışı biçimi:
/// <c>{ "version": "1.2.0", "url": "https://.../Setup.exe", "sha256": "...", "notes": "..." }</c>
/// </para>
/// </remarks>
public sealed class UpdateOptions
{
    /// <summary>GitHub deposu ("sahip/depo"). En son yayımlanan sürüm (latest release) kullanılır.</summary>
    public string? GitHubRepository { get; set; }

    /// <summary>GitHub yerine kullanılacak JSON akışının https adresi.</summary>
    public string? FeedUrl { get; set; }

    /// <summary>
    /// GitHub sürümündeki kurulum dosyasını seçen joker kalıp. Varsayılan "*Setup*.exe";
    /// adında "-Web" ya da "Portable" geçenler, kalıp açıkça istemedikçe atlanır.
    /// </summary>
    public string AssetPattern { get; set; } = "*Setup*.exe";

    /// <summary>Başlat Menüsüne "Güncelleştirmeleri denetle" kısayolu eklensin mi?</summary>
    public bool CreateCheckShortcut { get; set; } = true;

    /// <summary>
    /// Kullanıcı oturum açtığında arka planda sessizce denetlensin mi? Yeni sürüm
    /// yoksa hiçbir şey göstermez; varsa kullanıcıya sorar.
    /// </summary>
    public bool CheckAtLogon { get; set; }

    /// <summary>Kaynak tanımlı mı?</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsConfigured => !string.IsNullOrWhiteSpace(GitHubRepository) || !string.IsNullOrWhiteSpace(FeedUrl);
}
