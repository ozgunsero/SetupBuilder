namespace SetupBuilder.Core.Manifest;

/// <summary>
/// Kurulumdan önce hedef sistemde kontrol edilen ve eksikse sessizce kurulan ön-gereksinim tanımı.
/// </summary>
public sealed class PrerequisiteItem
{
    /// <summary>
    /// Kimlik. Builder'daki hazır bileşenler için sabittir (ör. "dotnet-desktop-10");
    /// Builder bu kimlikle hazır seçimi tanır.
    /// </summary>
    public string Id { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    /// <summary>"HKLM", "HKCU" ya da ikisinden birinde olması yeterliyse "Any".</summary>
    public string RegistryHive { get; set; } = "HKLM";

    /// <summary>Kontrol edilecek registry alt anahtarı yolu.</summary>
    public string RegistryKeyPath { get; set; } = string.Empty;

    /// <summary>Belirli bir değer adı (null ise anahtar varlığı veya <see cref="RegistryValuePrefix"/> kontrol edilir).</summary>
    public string? RegistryValueName { get; set; }

    /// <summary>Değer isimlerinden herhangi biri bu ön ek ile başlıyorsa kurulu sayılır (ör. "10.").</summary>
    public string? RegistryValuePrefix { get; set; }

    /// <summary>Belirli bir sayısal/metin eşitliği bekleniyorsa (ör. "1").</summary>
    public string? RegistryExpectedValue { get; set; }

    /// <summary>
    /// Değer en az bu sürüm/sayı olmalı (ör. .NET Framework "Release" ≥ 528040 ya da
    /// WebView2 "pv" ≥ "100.0"). Sayılar ve noktalı sürümler karşılaştırılır.
    /// </summary>
    public string? RegistryMinimumValue { get; set; }

    /// <summary>64-bit yanında 32-bit (WOW6432Node) registry görünümü de kontrol edilsin mi?</summary>
    public bool CheckWow6432Node { get; set; } = true;

    /// <summary>Payload içindeki göreli kurulum dosyası yolu (ör. "prereqs\\winfsp-x64.msi").</summary>
    public string? InstallerRelativePath { get; set; }

    /// <summary>Sessiz kurulum argümanları (ör. "/install /quiet /norestart").</summary>
    public string? SilentArguments { get; set; }

    /// <summary>MSI paketi ise msiexec.exe /i ile kurulur.</summary>
    public bool IsMsi { get; set; }

    // ---- Klasör/dosya ile algılama ----------------------------------------

    /// <summary>
    /// Kurulu olduğunu gösteren klasör ya da dosya. Ortam değişkenleri içerebilir
    /// (ör. <c>%ProgramFiles%\dotnet\shared\Microsoft.WindowsDesktop.App</c>).
    /// Kayıt defteri denetimiyle birlikte verilirse ikisinden biri yeterlidir.
    /// </summary>
    public string? DetectPath { get; set; }

    /// <summary>
    /// Verilirse <see cref="DetectPath"/> altında adı bu önekle başlayan bir alt
    /// klasör aranır (ör. "10." → .NET 10'un herhangi bir yaması).
    /// </summary>
    public string? DetectSubdirectoryPrefix { get; set; }

    // ---- İnternetten indirme -----------------------------------------------

    /// <summary>
    /// Kurulum dosyası pakette yoksa kurulum sırasında arka planda buradan
    /// indirilir (https). Paket küçük kalır; yalnızca eksikse indirilir.
    /// </summary>
    public string? DownloadUrl { get; set; }

    /// <summary>İndirilen dosyanın beklenen SHA-256 özeti (onaltılık). Boşsa denetlenmez.</summary>
    public string? DownloadSha256 { get; set; }

    /// <summary>
    /// Kurulum yönetici izni gerektiriyor mu? Kurulum motoru yönetici değilse
    /// bu bileşen için ayrıca UAC onayı istenir.
    /// </summary>
    public bool RequiresAdmin { get; set; } = true;
}
