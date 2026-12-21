using System.Text;

namespace SetupBuilder.Core.Manifest;

/// <summary>
/// Kurulum yollarında kullanılabilen jetonlar ve bunların çözümlenmesi.
/// Builder tarafında yol makineye özel sabitlenmez; jeton olarak saklanır ve
/// hedef makinede Engine tarafından çözümlenir. Böylece paket taşınabilir olur.
/// </summary>
public static class PathTokens
{
    public const string ProgramFiles = "{ProgramFiles}";       // C:\Program Files
    public const string ProgramFilesX86 = "{ProgramFilesX86}"; // C:\Program Files (x86)
    public const string LocalAppData = "{LocalAppData}";       // C:\Users\X\AppData\Local
    public const string AppData = "{AppData}";                 // C:\Users\X\AppData\Roaming
    public const string ProgramData = "{ProgramData}";         // C:\ProgramData
    public const string SystemDrive = "{SystemDrive}";         // C:
    public const string ProductName = "{ProductName}";         // Manifest'teki ürün adı
    public const string Publisher = "{Publisher}";             // Manifest'teki yayıncı adı
    public const string InstallDir = "{InstallDir}";           // Gerçek kurulum dizini (yalnızca komutlarda)

    /// <summary>
    /// Bir komut metnindeki jetonları ve <c>{InstallDir}</c> jetonunu çözer.
    /// </summary>
    public static string ExpandCommandText(string? text, InstallManifest manifest, string installDirectory)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        return Expand(text.Replace(InstallDir, installDirectory, StringComparison.OrdinalIgnoreCase), manifest);
    }

    /// <summary>
    /// Jeton içeren bir yolu hedef makinedeki gerçek mutlak yola çevirir.
    /// </summary>
    /// <param name="path">Örn: "{ProgramFiles}\{Publisher}\{ProductName}".</param>
    /// <param name="manifest">Ürün adı/yayıncı jetonlarını doldurmak için manifest.</param>
    public static string Expand(string path, InstallManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        if (string.IsNullOrWhiteSpace(path)) return string.Empty;

        // 32-bit hedefte Program Files (x86) doğru varsayılandır.
        var programFiles = manifest.Install.Architecture == TargetArchitecture.X86
            ? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            : Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

        var sb = new StringBuilder(path);
        sb.Replace(ProgramFiles, programFiles);
        sb.Replace(ProgramFilesX86, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));
        sb.Replace(LocalAppData, Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        sb.Replace(AppData, Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
        sb.Replace(ProgramData, Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData));
        sb.Replace(SystemDrive, Path.GetPathRoot(Environment.SystemDirectory)?.TrimEnd('\\') ?? "C:");
        sb.Replace(ProductName, SanitizeFolderName(manifest.Product.Name));
        sb.Replace(Publisher, SanitizeFolderName(manifest.Product.Publisher));

        return sb.ToString();
    }

    /// <summary>Klasör adında kullanılamayan karakterleri temizler.</summary>
    public static string SanitizeFolderName(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "App";
        var invalid = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder(value.Length);
        foreach (var ch in value)
            sb.Append(Array.IndexOf(invalid, ch) >= 0 ? '_' : ch);
        return sb.ToString().Trim().TrimEnd('.');
    }
}
