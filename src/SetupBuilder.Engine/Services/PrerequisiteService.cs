using System.ComponentModel;
using System.Diagnostics;
using System.Net.Http;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using Microsoft.Win32;
using SetupBuilder.Core.Manifest;
using SetupBuilder.Core.Payload;

namespace SetupBuilder.Engine.Services;

/// <summary>
/// Ön koşulları (çalışma zamanları, yeniden dağıtılabilirler) denetler; eksik
/// olanları paketteki kurulum dosyasıyla ya da internetten arka planda indirerek
/// sessizce kurar.
/// </summary>
[SupportedOSPlatform("windows")]
public static class PrerequisiteService
{
    /// <summary>Kurulum çıkış kodları: 0 başarı, 3010/1641 yeniden başlatma gerekli, 1638 daha yeni sürüm zaten kurulu.</summary>
    private static readonly int[] SuccessExitCodes = [0, 3010, 1641, 1638];

    public static bool IsInstalled(PrerequisiteItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var hasPathCheck = !string.IsNullOrWhiteSpace(item.DetectPath);
        var hasRegistryCheck = !string.IsNullOrWhiteSpace(item.RegistryKeyPath);
        if (!hasPathCheck && !hasRegistryCheck)
            return false;

        if (hasPathCheck && CheckPath(item))
            return true;

        if (hasRegistryCheck)
        {
            foreach (var hive in Hives(item.RegistryHive))
            {
                if (CheckView(hive, RegistryView.Registry64, item)) return true;
                if (item.CheckWow6432Node && CheckView(hive, RegistryView.Registry32, item)) return true;
            }
        }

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

    /// <summary>Bileşen kurulum sırasında internetten indirilecek mi?</summary>
    public static bool WillDownload(PrerequisiteItem item, string? installRoot = null)
    {
        if (string.IsNullOrWhiteSpace(item.DownloadUrl)) return false;
        if (string.IsNullOrWhiteSpace(item.InstallerRelativePath)) return true;
        return installRoot is not null && !File.Exists(LocalInstallerPath(item, installRoot));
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
            var name = string.IsNullOrWhiteSpace(item.DisplayName) ? item.Id : item.DisplayName;

            string? installer = null;
            string? downloaded = null;

            if (!string.IsNullOrWhiteSpace(item.InstallerRelativePath))
            {
                var local = LocalInstallerPath(item, installRoot);
                if (File.Exists(local)) installer = local;
            }

            if (installer is null && !string.IsNullOrWhiteSpace(item.DownloadUrl))
            {
                downloaded = Download(item, name, progress, cancellationToken);
                installer = downloaded;
            }

            if (installer is null)
            {
                if (string.IsNullOrWhiteSpace(item.InstallerRelativePath) && string.IsNullOrWhiteSpace(item.DownloadUrl))
                    continue;   // Yalnızca denetim amaçlı tanım; kuracak bir şey yok.

                throw new FileNotFoundException(
                    $"Ön-gereksinim kurulum dosyası bulunamadı: {name}",
                    LocalInstallerPath(item, installRoot));
            }

            try
            {
                progress?.Report(new(PayloadPhase.InstallingPrerequisites, $"{name} kuruluyor...", i, missingItems.Count));
                RunInstaller(item, name, installer, cancellationToken);
            }
            finally
            {
                if (downloaded is not null) TryDeleteDownload(downloaded);
            }

            // Kurucu "başarılı" dese de gerçekten kuruldu mu? Algılama tanımlıysa denetle;
            // değilse sessizce yarım kalan bir bileşen uygulamanın açılmamasına yol açar.
            if (!IsInstalled(item) && (item.DetectPath is not null || item.RegistryKeyPath is { Length: > 0 }))
                throw new InvalidOperationException($"{name} kuruldu ancak sistemde algılanamadı.");
        }
    }

    // ===================================================================
    // İndirme
    // ===================================================================

    private static string Download(
        PrerequisiteItem item, string name, IProgress<PayloadProgress>? progress, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(item.DownloadUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException($"{name}: indirme adresi geçersiz ya da https değil: {item.DownloadUrl}");

        var folder = Path.Combine(Path.GetTempPath(), "SetupBuilder-prereq", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);

        using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("SetupBuilder-InstallerEngine/1.0");

        // Bağlantı kurulamazsa birkaç kez daha dene: kısa kesintiler kurulumu bozmasın.
        const int attempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return DownloadOnce(http, uri, folder, item, name, progress, cancellationToken);
            }
            catch (Exception ex) when (attempt < attempts && ex is HttpRequestException or IOException or TaskCanceledException
                                       && !cancellationToken.IsCancellationRequested)
            {
                progress?.Report(new(PayloadPhase.InstallingPrerequisites, $"{name}: bağlantı hatası, yeniden deneniyor ({attempt + 1}/{attempts})...", 0, 0));
                Thread.Sleep(TimeSpan.FromSeconds(2 * attempt));
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or TaskCanceledException
                                       && !cancellationToken.IsCancellationRequested)
            {
                throw new InvalidOperationException(
                    $"{name} indirilemedi. İnternet bağlantınızı denetleyip kurulumu yeniden başlatın.\n\n{ex.Message}", ex);
            }
        }
    }

    private static string DownloadOnce(
        HttpClient http, Uri uri, string folder, PrerequisiteItem item, string name,
        IProgress<PayloadProgress>? progress, CancellationToken cancellationToken)
    {
        // Bağlantı kurma ve başlıklar için makul bir süre; gövde için süre sınırı yok
        // (yavaş bağlantıda 60 MB'lık bir kurucu dakikalar sürebilir).
        using var headerCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        headerCts.CancelAfter(TimeSpan.FromSeconds(60));

        using var response = http.Send(new HttpRequestMessage(HttpMethod.Get, uri),
            HttpCompletionOption.ResponseHeadersRead, headerCts.Token);
        response.EnsureSuccessStatusCode();

        // Yönlendirme sonrası gerçek dosya adı (aka.ms → ...-10.0.16-win-x64.exe).
        var finalUri = response.RequestMessage?.RequestUri ?? uri;
        var fileName = Path.GetFileName(finalUri.LocalPath);
        if (string.IsNullOrWhiteSpace(fileName) || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            fileName = (string.IsNullOrWhiteSpace(item.Id) ? "prereq" : item.Id) + (item.IsMsi ? ".msi" : ".exe");

        var target = Path.Combine(folder, fileName);
        var total = response.Content.Headers.ContentLength ?? 0;

        using (var source = response.Content.ReadAsStream(cancellationToken))
        using (var output = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None, 81920))
        {
            var buffer = new byte[81920];
            long done = 0;
            var lastReport = Environment.TickCount64 - 1000;
            int read;
            while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                output.Write(buffer, 0, read);
                done += read;

                if (Environment.TickCount64 - lastReport >= 200)
                {
                    lastReport = Environment.TickCount64;
                    var sizeText = total > 0 ? $"{done / 1048576d:0.0} / {total / 1048576d:0.0} MB" : $"{done / 1048576d:0.0} MB";
                    progress?.Report(new(PayloadPhase.InstallingPrerequisites, $"{name} indiriliyor... {sizeText}", done, total));
                }
            }

            if (total > 0 && done != total)
                throw new IOException($"İndirme yarım kaldı ({done}/{total} bayt).");
        }

        if (!string.IsNullOrWhiteSpace(item.DownloadSha256))
        {
            using var stream = File.OpenRead(target);
            var actual = Convert.ToHexString(SHA256.HashData(stream));
            if (!actual.Equals(item.DownloadSha256.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                stream.Dispose();
                TryDeleteDownload(target);
                throw new InvalidOperationException($"{name}: indirilen dosyanın SHA-256 özeti beklenenle eşleşmiyor.");
            }
        }

        return target;
    }

    // ===================================================================
    // Kurulum
    // ===================================================================

    private static void RunInstaller(PrerequisiteItem item, string name, string installer, CancellationToken cancellationToken)
    {
        var args = item.SilentArguments ?? (item.IsMsi ? "/qn /norestart" : "/install /quiet /norestart");
        var isMsi = item.IsMsi || installer.EndsWith(".msi", StringComparison.OrdinalIgnoreCase);

        var startInfo = isMsi
            ? new ProcessStartInfo("msiexec.exe", $"/i \"{installer}\" {args}")
            : new ProcessStartInfo(installer, args);
        startInfo.WorkingDirectory = Path.GetDirectoryName(installer) ?? string.Empty;

        // Motor yönetici değilse (kullanıcıya özel kurulum) ve bileşen yönetici
        // istiyorsa yalnızca bu kurucu için UAC onayı iste.
        if (item.RequiresAdmin && !Elevation.IsElevated())
        {
            startInfo.UseShellExecute = true;
            startInfo.Verb = "runas";
            startInfo.WindowStyle = ProcessWindowStyle.Hidden;
        }
        else
        {
            startInfo.UseShellExecute = false;
            startInfo.CreateNoWindow = true;
        }

        Process proc;
        try
        {
            proc = Process.Start(startInfo)
                ?? throw new InvalidOperationException($"Ön-gereksinim başlatılamadı: {name}");
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            throw new OperationCanceledException($"{name} için yönetici izni verilmedi.", ex);
        }

        using (proc)
        {
            // Kurucuyu yarıda kesmek sistemi tutarsız bırakabilir; iptal edilse de
            // bitmesini bekleriz, ardından iptali uygularız.
            proc.WaitForExit();

            if (Array.IndexOf(SuccessExitCodes, proc.ExitCode) < 0)
            {
                throw new InvalidOperationException(
                    $"{name} kurulumu başarısız oldu (çıkış kodu: {proc.ExitCode}).");
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    // ===================================================================
    // Algılama
    // ===================================================================

    private static string LocalInstallerPath(PrerequisiteItem item, string installRoot) =>
        Path.GetFullPath(Path.Combine(installRoot,
            (item.InstallerRelativePath ?? string.Empty).Replace('/', Path.DirectorySeparatorChar)));

    private static IEnumerable<RegistryHive> Hives(string? hive) => hive?.Trim().ToUpperInvariant() switch
    {
        "HKCU" => [RegistryHive.CurrentUser],
        "ANY" => [RegistryHive.LocalMachine, RegistryHive.CurrentUser],
        _ => [RegistryHive.LocalMachine]
    };

    private static bool CheckPath(PrerequisiteItem item)
    {
        try
        {
            var path = Environment.ExpandEnvironmentVariables(item.DetectPath!.Trim());

            if (string.IsNullOrWhiteSpace(item.DetectSubdirectoryPrefix))
                return File.Exists(path) || Directory.Exists(path);

            if (!Directory.Exists(path)) return false;
            return Directory.EnumerateDirectories(path)
                .Any(d => Path.GetFileName(d).StartsWith(item.DetectSubdirectoryPrefix, StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return false;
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
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }

    private static void TryDeleteDownload(string path)
    {
        try
        {
            File.Delete(path);
            var dir = Path.GetDirectoryName(path);
            if (dir is not null && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
