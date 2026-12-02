using System.Diagnostics;
using System.Runtime.Versioning;
using Microsoft.Win32;
using SetupBuilder.Core.Manifest;
using SetupBuilder.Core.Payload;

namespace SetupBuilder.Engine.Services;

/// <summary>
/// Registry üzerinden ön-gereksinimleri denetler ve eksikleri sessiz olarak kurar.
/// </summary>
[SupportedOSPlatform("windows")]
public static class PrerequisiteService
{
    public static bool IsInstalled(PrerequisiteItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (string.IsNullOrWhiteSpace(item.RegistryKeyPath))
            return false;

        var hive = string.Equals(item.RegistryHive, "HKCU", StringComparison.OrdinalIgnoreCase)
            ? RegistryHive.CurrentUser
            : RegistryHive.LocalMachine;

        if (CheckView(hive, RegistryView.Registry64, item))
            return true;

        if (item.CheckWow6432Node && CheckView(hive, RegistryView.Registry32, item))
            return true;

        return false;
    }

    public static List<PrerequisiteItem> GetMissing(IReadOnlyList<PrerequisiteItem> items)
    {
        var missing = new List<PrerequisiteItem>();
        foreach (var item in items)
        {
            if (!IsInstalled(item))
                missing.Add(item);
        }

        return missing;
    }

    public static void InstallMissing(
        IReadOnlyList<PrerequisiteItem> missingItems,
        string installRoot,
        IProgress<PayloadProgress>? progress,
        CancellationToken cancellationToken)
    {
        for (var i = 0; i < missingItems.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var item = missingItems[i];
            if (string.IsNullOrWhiteSpace(item.InstallerRelativePath))
                continue;

            var fullPath = Path.GetFullPath(Path.Combine(
                installRoot,
                item.InstallerRelativePath.Replace('/', Path.DirectorySeparatorChar)));

            if (!File.Exists(fullPath))
                throw new FileNotFoundException($"Ön-gereksinim kurulum dosyası bulunamadı: {item.DisplayName}", fullPath);

            progress?.Report(new(PayloadPhase.Extracting, $"{item.DisplayName} kuruluyor...", i, missingItems.Count));

            var args = item.SilentArguments ?? (item.IsMsi ? "/qn /norestart" : "/install /quiet /norestart");
            var startInfo = item.IsMsi
                ? new ProcessStartInfo
                {
                    FileName = "msiexec.exe",
                    Arguments = $"/i \"{fullPath}\" {args}",
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
                : new ProcessStartInfo
                {
                    FileName = fullPath,
                    Arguments = args,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

            using var proc = Process.Start(startInfo)
                ?? throw new InvalidOperationException($"Ön-gereksinim başlatılamadı: {item.DisplayName}");

            proc.WaitForExit();

            // 0 = başarı, 3010 = yeniden başlatma gerekli (başarılı sayılır).
            if (proc.ExitCode != 0 && proc.ExitCode != 3010)
            {
                throw new InvalidOperationException(
                    $"{item.DisplayName} kurulumu başarısız oldu (çıkış kodu: {proc.ExitCode}).");
            }
        }
    }

    private static bool CheckView(RegistryHive hive, RegistryView view, PrerequisiteItem item)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var subKey = baseKey.OpenSubKey(item.RegistryKeyPath, writable: false);
            if (subKey is null)
                return false;

            if (!string.IsNullOrWhiteSpace(item.RegistryValuePrefix))
            {
                foreach (var valueName in subKey.GetValueNames())
                {
                    if (valueName.StartsWith(item.RegistryValuePrefix, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                return false;
            }

            if (!string.IsNullOrWhiteSpace(item.RegistryValueName))
            {
                var val = subKey.GetValue(item.RegistryValueName);
                if (val is null)
                    return false;

                if (!string.IsNullOrWhiteSpace(item.RegistryExpectedValue))
                    return string.Equals(val.ToString(), item.RegistryExpectedValue, StringComparison.OrdinalIgnoreCase);

                return true;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }
}
