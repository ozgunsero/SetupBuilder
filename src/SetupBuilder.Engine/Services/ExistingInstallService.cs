using System.Runtime.Versioning;
using Microsoft.Win32;
using SetupBuilder.Core.Install;
using SetupBuilder.Core.Manifest;

namespace SetupBuilder.Engine.Services;

/// <summary>Kurulum paketinin, sistemde kurulu sürüme göre ne yapacağı.</summary>
public enum UpgradeKind
{
    /// <summary>Ürün kurulu değil: ilk kurulum.</summary>
    None,
    /// <summary>Daha eski bir sürüm kurulu: yükseltme.</summary>
    Upgrade,
    /// <summary>Aynı sürüm kurulu: onarım / yeniden kurulum.</summary>
    Reinstall,
    /// <summary>Daha yeni bir sürüm kurulu: sürüm düşürme.</summary>
    Downgrade
}

/// <summary>Sistemde bulunan önceki kurulum.</summary>
public sealed record ExistingInstallation(
    string Version,
    string? InstallLocation,
    bool PerMachine,
    UpgradeKind Kind)
{
    /// <summary>Önceki kurulumun envanteri (kurulum klasöründe bulunursa).</summary>
    public InstallationRecord? Record { get; init; }
}

/// <summary>
/// Aynı ProductCode ile yapılmış önceki kurulumu "Program Ekle/Kaldır"
/// kaydından bulur ve sürümleri karşılaştırır.
/// </summary>
[SupportedOSPlatform("windows")]
public static class ExistingInstallService
{
    public static ExistingInstallation? Find(InstallManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        var subKey = $@"{ManifestConstants.UninstallRegistryRoot}\{manifest.Product.ProductCode:B}";

        // Önce paketin kendi kapsamına bak; kapsam değiştiyse diğerine de.
        var perMachineFirst = manifest.Install.Scope == InstallScope.PerMachine;
        foreach (var perMachine in new[] { perMachineFirst, !perMachineFirst })
        {
            try
            {
                using var root = RegistryKey.OpenBaseKey(
                    perMachine ? RegistryHive.LocalMachine : RegistryHive.CurrentUser, RegistryView.Registry64);
                using var key = root.OpenSubKey(subKey, writable: false);
                if (key is null) continue;

                var version = key.GetValue("DisplayVersion") as string ?? string.Empty;
                var location = key.GetValue("InstallLocation") as string;
                if (string.IsNullOrWhiteSpace(location) || !Directory.Exists(location)) location = null;

                var cmp = ProductVersion.Compare(manifest.Product.Version, version);
                var kind = cmp > 0 ? UpgradeKind.Upgrade : cmp == 0 ? UpgradeKind.Reinstall : UpgradeKind.Downgrade;

                return new ExistingInstallation(version, location, perMachine, kind)
                {
                    Record = location is null ? null : TryLoadRecord(location)
                };
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
            {
            }
        }

        return null;
    }

    private static InstallationRecord? TryLoadRecord(string installPath)
    {
        try
        {
            var path = Path.Combine(installPath, ManifestConstants.InstallLogFileName);
            return File.Exists(path) ? Core.Json.ManifestSerializer.DeserializeRecord(File.ReadAllText(path)) : null;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return null;
        }
    }

    /// <summary>
    /// Yükseltmeden sonra eski sürümün yeni sürümde artık bulunmayan dosyalarını,
    /// kısayollarını ve kayıtlarını temizler. Hatalar yutulur: yeni kurulum
    /// zaten tamamlanmıştır, artıklar kurulumu başarısız saymaya değmez.
    /// </summary>
    public static void RemoveLeftovers(InstallationRecord old, InstallationRecord current)
    {
        var keepFiles = new HashSet<string>(current.Files, StringComparer.OrdinalIgnoreCase)
        {
            Path.Combine(current.InstallPath, ManifestConstants.InstallLogFileName)
        };

        foreach (var file in old.Files.Where(f => !keepFiles.Contains(f)))
        {
            // Yalnızca eski kurulum klasörünün içindekiler: başka yeri silme.
            if (!IsUnder(file, old.InstallPath)) continue;
            try { if (File.Exists(file)) File.Delete(file); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }

        var keepShortcuts = new HashSet<string>(current.Shortcuts, StringComparer.OrdinalIgnoreCase);
        foreach (var lnk in old.Shortcuts.Where(s => !keepShortcuts.Contains(s)))
        {
            try { if (File.Exists(lnk)) File.Delete(lnk); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }

        if (old.StartMenuFolder is { } folder &&
            !string.Equals(folder, current.StartMenuFolder, StringComparison.OrdinalIgnoreCase))
            TryDeleteEmptyDirectory(folder);

        foreach (var dir in old.Directories.Where(d => IsUnder(d, old.InstallPath) || PathEquals(d, old.InstallPath)))
            TryDeleteEmptyDirectory(dir);

        if (old.AutoStartRegistryValueName is { } run &&
            !string.Equals(run, current.AutoStartRegistryValueName, StringComparison.Ordinal))
            RegistryService.RemoveAutoStartEntry(run);

        if (old.UpdateCheckRegistryValueName is { } upd &&
            !string.Equals(upd, current.UpdateCheckRegistryValueName, StringComparison.Ordinal))
            RegistryService.RemoveAutoStartEntry(upd);

        // Kapsam değiştiyse (kullanıcıya özel → tüm kullanıcılar) eski panel kaydı kalmasın.
        if (old.PerMachine != current.PerMachine && old.UninstallRegistryKey is not null)
            RegistryService.RemoveUninstallEntry(old.ProductCode, old.PerMachine);
    }

    private static bool IsUnder(string path, string root) =>
        Path.GetFullPath(path).StartsWith(Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)) + Path.DirectorySeparatorChar,
                                          StringComparison.OrdinalIgnoreCase);

    private static bool PathEquals(string a, string b) =>
        string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)),
                      Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)), StringComparison.OrdinalIgnoreCase);

    private static void TryDeleteEmptyDirectory(string dir)
    {
        try
        {
            if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any())
                Directory.Delete(dir);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
