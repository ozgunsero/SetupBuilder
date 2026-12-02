using System.Reflection;

namespace SetupBuilder.App.Services;

/// <summary>
/// Tek-EXE taşınabilir sürümde gömülü varlıkları (<c>InstallerEngine.exe</c>,
/// <c>uninstall.ico</c>, <c>temalar/*</c>) ilk kullanımda yerel önbelleğe çıkarır.
/// </summary>
public static class EmbeddedBundleExtractor
{
    private const string ResourcePrefix = "SetupBuilder.Bundle.";
    private const string ThemesPrefix = ResourcePrefix + "temalar.";
    private static readonly object Sync = new();

    private static string CacheDirectory
    {
        get
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0";
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SetupBuilder",
                "bundle",
                version);
        }
    }

    /// <summary>Gömülü <c>InstallerEngine.exe</c> şablonunu çıkarıp yolunu döner; yoksa null.</summary>
    public static string? GetEnginePath()
    {
        const string resourceName = ResourcePrefix + "InstallerEngine.exe";
        var assembly = Assembly.GetExecutingAssembly();
        if (!HasResource(assembly, resourceName))
            return null;

        var dest = Path.Combine(CacheDirectory, "InstallerEngine.exe");
        ExtractIfNeeded(assembly, resourceName, dest);
        return dest;
    }

    /// <summary>Gömülü <c>uninstall.ico</c> dosyasını çıkarıp yolunu döner; yoksa null.</summary>
    public static string? GetUninstallIconPath()
    {
        const string resourceName = ResourcePrefix + "uninstall.ico";
        var assembly = Assembly.GetExecutingAssembly();
        if (!HasResource(assembly, resourceName))
            return null;

        var dest = Path.Combine(CacheDirectory, "uninstall.ico");
        ExtractIfNeeded(assembly, resourceName, dest);
        return dest;
    }

    /// <summary>Gömülü tema arka planlarını çıkarıp klasör yolunu döner; yoksa null.</summary>
    public static string? GetThemesDirectory()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var themeResources = assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(ThemesPrefix, StringComparison.Ordinal))
            .ToArray();

        if (themeResources.Length == 0)
            return null;

        var themesDir = Path.Combine(CacheDirectory, "temalar");
        foreach (var resourceName in themeResources)
        {
            var fileName = resourceName[ThemesPrefix.Length..];
            if (string.IsNullOrWhiteSpace(fileName))
                continue;

            ExtractIfNeeded(assembly, resourceName, Path.Combine(themesDir, fileName));
        }

        return Directory.Exists(themesDir) ? themesDir : null;
    }

    private static bool HasResource(Assembly assembly, string resourceName)
        => Array.IndexOf(assembly.GetManifestResourceNames(), resourceName) >= 0;

    private static void ExtractIfNeeded(Assembly assembly, string resourceName, string destinationPath)
    {
        lock (Sync)
        {
            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Gömülü kaynak okunamadı: {resourceName}");

            if (File.Exists(destinationPath) && new FileInfo(destinationPath).Length == stream.Length)
                return;

            var dir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var tempPath = destinationPath + ".tmp";
            using (var output = File.Create(tempPath))
                stream.CopyTo(output);

            File.Move(tempPath, destinationPath, overwrite: true);
        }
    }
}
