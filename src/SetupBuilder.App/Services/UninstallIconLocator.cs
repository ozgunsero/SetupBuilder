namespace SetupBuilder.App.Services;

/// <summary>
/// Builder ile birlikte gelen hazır kaldırma simgesini (<c>uninstall.ico</c>) bulur.
/// </summary>
/// <remarks>
/// <see cref="EngineLocator"/> ile aynı mantık: Builder hem yayınlanmış exe olarak
/// hem de kaynaktan çalıştırılabildiği için dosya iki farklı yerde olabilir.
/// Aday listesi sırayla denenir, ilk bulunan kazanır.
/// </remarks>
public static class UninstallIconLocator
{
    private const string FileName = "uninstall.ico";

    /// <summary>Hazır simgeyi bulur; bulamazsa null döner.</summary>
    public static string? Locate()
    {
        foreach (var candidate in EnumerateCandidates())
            if (File.Exists(candidate)) return Path.GetFullPath(candidate);

        // --- 3) Tek EXE taşınabilir sürüm: exe'ye gömülü simge ---
        return EmbeddedBundleExtractor.GetUninstallIconPath();
    }

    private static IEnumerable<string> EnumerateCandidates()
    {
        var appDir = AppContext.BaseDirectory;

        // --- 1) Builder exe'sinin yanında (taşınabilir paket) ---
        yield return Path.Combine(appDir, FileName);
        yield return Path.Combine(appDir, "assets", FileName);

        // --- 2) Solution kökünü yukarı doğru arayarak bul ---
        var directory = new DirectoryInfo(appDir);

        for (var depth = 0; depth < 8 && directory is not null; depth++, directory = directory.Parent)
        {
            if (!File.Exists(Path.Combine(directory.FullName, "SetupBuilder.sln"))) continue;

            yield return Path.Combine(directory.FullName, "assets", FileName);
            break;
        }
    }
}
