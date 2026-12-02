namespace SetupBuilder.Core.Manifest;

/// <summary>
/// Kurulumdan önce hedef sistemde kontrol edilen ve eksikse sessizce kurulan ön-gereksinim tanımı.
/// </summary>
public sealed class PrerequisiteItem
{
    public string Id { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    /// <summary>"HKLM" veya "HKCU".</summary>
    public string RegistryHive { get; set; } = "HKLM";

    /// <summary>Kontrol edilecek registry alt anahtarı yolu.</summary>
    public string RegistryKeyPath { get; set; } = string.Empty;

    /// <summary>Belirli bir değer adı (null ise anahtar varlığı veya <see cref="RegistryValuePrefix"/> kontrol edilir).</summary>
    public string? RegistryValueName { get; set; }

    /// <summary>Değer isimlerinden herhangi biri bu ön ek ile başlıyorsa kurulu sayılır (ör. "10.").</summary>
    public string? RegistryValuePrefix { get; set; }

    /// <summary>Belirli bir sayısal/metin eşitliği bekleniyorsa (ör. "1").</summary>
    public string? RegistryExpectedValue { get; set; }

    /// <summary>64-bit yanında 32-bit (WOW6432Node) registry görünümü de kontrol edilsin mi?</summary>
    public bool CheckWow6432Node { get; set; } = true;

    /// <summary>Payload içindeki göreli kurulum dosyası yolu (ör. "prereqs\\winfsp-x64.msi").</summary>
    public string? InstallerRelativePath { get; set; }

    /// <summary>Sessiz kurulum argümanları (ör. "/install /quiet /norestart").</summary>
    public string? SilentArguments { get; set; }

    /// <summary>MSI paketi ise msiexec.exe /i ile kurulur.</summary>
    public bool IsMsi { get; set; }
}
