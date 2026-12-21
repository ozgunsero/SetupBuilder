using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using SetupBuilder.Core.Manifest;
using SetupBuilder.Engine.Interop;

namespace SetupBuilder.Engine.Services;

/// <summary>Masaüstü ve Başlat Menüsü .lnk kısayollarını oluşturur.</summary>
[SupportedOSPlatform("windows")]
public static class ShortcutService
{
    /// <summary>Tek bir .lnk dosyası üretir.</summary>
    /// <param name="shortcutPath">Oluşturulacak .lnk dosyasının tam yolu.</param>
    /// <param name="targetPath">Kısayolun işaret ettiği exe.</param>
    /// <param name="workingDirectory">Çalışma dizini.</param>
    /// <param name="description">Araç ipucu metni.</param>
    /// <param name="iconPath">İkon kaynağı (null ise hedef exe'nin ikonu kullanılır).</param>
    public static void Create(
        string shortcutPath,
        string targetPath,
        string workingDirectory,
        string? description = null,
        string? iconPath = null,
        string? arguments = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(shortcutPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetPath);

        var directory = Path.GetDirectoryName(shortcutPath);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        var link = (ShellLinkInterop.IShellLinkW)new ShellLinkInterop.ShellLink();
        try
        {
            link.SetPath(targetPath);
            link.SetWorkingDirectory(workingDirectory);
            if (!string.IsNullOrWhiteSpace(arguments)) link.SetArguments(arguments);

            // Açıklama 260 karakterle sınırlıdır; taşarsa COM hata döner.
            if (!string.IsNullOrWhiteSpace(description))
                link.SetDescription(Truncate(description, 250));

            // İkon belirtilmemişse hedef exe'nin ilk ikonu (index 0) kullanılır.
            link.SetIconLocation(string.IsNullOrWhiteSpace(iconPath) ? targetPath : iconPath, 0);

            var file = (ShellLinkInterop.IPersistFile)link;
            file.Save(shortcutPath, true);
        }
        finally
        {
            // COM nesnesinin referansını açıkça bırak; GC'yi bekleme.
            Marshal.FinalReleaseComObject(link);
        }
    }

    /// <summary>
    /// Manifest ayarlarına göre istenen tüm kısayolları oluşturur.
    /// </summary>
    /// <returns>Oluşturulan .lnk dosyalarının yolları.</returns>
    public static ShortcutCreationResult CreateAll(
        InstallManifest manifest,
        string installPath,
        string mainExecutablePath,
        bool desktop,
        bool startMenu,
        string? iconPath)
    {
        var created = new List<string>();
        string? startMenuFolder = null;

        var displayName = string.IsNullOrWhiteSpace(manifest.Shortcuts.ShortcutDisplayName)
            ? manifest.Product.Name
            : manifest.Shortcuts.ShortcutDisplayName!;

        var fileName = PathTokens.SanitizeFolderName(displayName) + ".lnk";
        var perMachine = manifest.Install.Scope == InstallScope.PerMachine;

        // --- Masaüstü ---
        if (desktop)
        {
            // Makine geneli kurulumda kısayol TÜM kullanıcıların masaüstüne konur.
            var desktopRoot = Environment.GetFolderPath(perMachine
                ? Environment.SpecialFolder.CommonDesktopDirectory
                : Environment.SpecialFolder.DesktopDirectory);

            var path = Path.Combine(desktopRoot, fileName);
            Create(path, mainExecutablePath, installPath, manifest.Product.Description, iconPath);
            created.Add(path);
        }

        // --- Başlat Menüsü ---
        if (startMenu)
        {
            var programsRoot = Environment.GetFolderPath(perMachine
                ? Environment.SpecialFolder.CommonPrograms
                : Environment.SpecialFolder.Programs);

            var targetDir = programsRoot;
            if (!string.IsNullOrWhiteSpace(manifest.Shortcuts.StartMenuFolderName))
            {
                targetDir = Path.Combine(programsRoot,
                    PathTokens.SanitizeFolderName(manifest.Shortcuts.StartMenuFolderName!));

                // Klasörü biz mi oluşturduk? Kaldırırken yalnızca kendi oluşturduğumuzu silmeliyiz.
                if (!Directory.Exists(targetDir))
                {
                    Directory.CreateDirectory(targetDir);
                    startMenuFolder = targetDir;
                }
            }

            var path = Path.Combine(targetDir, fileName);
            Create(path, mainExecutablePath, installPath, manifest.Product.Description, iconPath);
            created.Add(path);
        }

        return new ShortcutCreationResult(created, startMenuFolder);
    }

    private static string Truncate(string value, int max)
        => value.Length <= max ? value : value[..max];
}

/// <summary>Kısayol oluşturmanın sonucu.</summary>
/// <param name="Shortcuts">Oluşturulan .lnk yolları.</param>
/// <param name="CreatedStartMenuFolder">Bu kurulumun oluşturduğu Başlat Menüsü klasörü (yoksa null).</param>
public sealed record ShortcutCreationResult(IReadOnlyList<string> Shortcuts, string? CreatedStartMenuFolder);
