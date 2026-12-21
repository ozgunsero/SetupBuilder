using System.Runtime.Versioning;
using SetupBuilder.Core.Install;
using SetupBuilder.Core.Json;
using SetupBuilder.Core.Manifest;
using SetupBuilder.Engine.Services;

namespace SetupBuilder.Engine.Uninstall;

/// <summary>Kaldırma sırasındaki ilerleme bildirimi.</summary>
/// <param name="Message">Kullanıcıya gösterilecek durum metni.</param>
/// <param name="Percent">0..100.</param>
public readonly record struct UninstallProgress(string Message, double Percent);

/// <summary>
/// Kurulumun bıraktığı envanteri okuyarak tüm izleri temizler.
/// </summary>
/// <remarks>
/// TASARIM: Kaldırıcı hiçbir şeyi TAHMİN ETMEZ. Yalnızca install.log.json'da
/// listelenen dosya/kısayol/registry kaydını siler. Böylece kullanıcının kurulum
/// dizinine sonradan eklediği dosyalar (ayarlar, kayıtlar, eklentiler) korunur.
///
/// Silme sırası ÖNEMLİDİR:
///   1. Registry  — panelde "yarım kaldırılmış" kayıt kalmasın
///   2. Kısayollar
///   3. Dosyalar
///   4. Klasörler (en derinden köke; yalnızca boş olanlar)
/// </remarks>
[SupportedOSPlatform("windows")]
public static class UninstallService
{
    /// <summary>Belirtilen dizindeki install.log.json dosyasını okur.</summary>
    /// <exception cref="FileNotFoundException">Envanter dosyası yoksa.</exception>
    public static InstallationRecord LoadRecord(string installDirectory)
    {
        var path = Path.Combine(installDirectory, ManifestConstants.InstallLogFileName);

        if (!File.Exists(path))
            throw new FileNotFoundException(
                "Kurulum envanteri bulunamadı. Bu kurulum zaten kaldırılmış olabilir.", path);

        return ManifestSerializer.DeserializeRecord(File.ReadAllText(path));
    }

    /// <summary>Kaldırma işlemini yürütür.</summary>
    /// <returns>Silinemeyen öğelerin listesi (boşsa tam temizlik yapıldı).</returns>
    public static IReadOnlyList<string> Execute(
        InstallationRecord record,
        IProgress<UninstallProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);

        var failures = new List<string>();

        // --- 0) Kaldırma öncesi komutlar -------------------------------------
        // Uygulamanın kendi kaydını (COM, bağlam menüsü vb.) dosyalar hâlâ
        // yerindeyken temizlemesi için. IgnoreFailure=false olan bir komut
        // başarısız olursa kaldırma hiçbir şey silinmeden durur.
        if (record.UninstallCommands is { Count: > 0 })
        {
            progress?.Report(new("Uygulama kaydı kaldırılıyor...", 2));
            failures.AddRange(CommandRunner.RunAll(
                record.UninstallCommands, null, record.InstallPath, cancellationToken: cancellationToken));
        }

        // --- 1) Registry -----------------------------------------------------
        progress?.Report(new("Kayıt defteri girdisi siliniyor...", 5));
        if (record.UninstallRegistryKey is not null)
            RegistryService.RemoveUninstallEntry(record.ProductCode, record.PerMachine);
        if (record.AutoStartRegistryValueName is not null)
            RegistryService.RemoveAutoStartEntry(record.AutoStartRegistryValueName);
        if (record.UpdateCheckRegistryValueName is not null)
            RegistryService.RemoveAutoStartEntry(record.UpdateCheckRegistryValueName);

        cancellationToken.ThrowIfCancellationRequested();

        // --- 2) Kısayollar ---------------------------------------------------
        progress?.Report(new("Kısayollar kaldırılıyor...", 15));
        foreach (var shortcut in record.Shortcuts)
            if (!TryDeleteFile(shortcut)) failures.Add(shortcut);

        if (record.StartMenuFolder is not null)
            TryDeleteEmptyDirectory(record.StartMenuFolder);

        cancellationToken.ThrowIfCancellationRequested();

        // --- 3) Dosyalar -----------------------------------------------------
        var total = Math.Max(record.Files.Count, 1);
        var index = 0;
        var selfPath = Environment.ProcessPath;

        foreach (var file in record.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            index++;

            progress?.Report(new(
                $"Dosyalar kaldırılıyor... ({index}/{record.Files.Count})",
                20 + (index * 65d / total)));

            // Çalışmakta olan exe'nin kendisini silemeyiz; bunu Program sonda halleder.
            if (string.Equals(file, selfPath, StringComparison.OrdinalIgnoreCase)) continue;

            if (!TryDeleteFile(file)) failures.Add(file);
        }

        // Envanter dosyası listede değildir; ayrıca sil.
        TryDeleteFile(Path.Combine(record.InstallPath, ManifestConstants.InstallLogFileName));

        // --- 4) Klasörler ----------------------------------------------------
        progress?.Report(new("Klasörler temizleniyor...", 90));
        foreach (var directory in record.Directories)
            TryDeleteEmptyDirectory(directory);

        // Kök dizin de boşaldıysa sil (kullanıcının kendi dosyaları varsa dokunma).
        TryDeleteEmptyDirectory(record.InstallPath);

        progress?.Report(new("Tamamlandı.", 100));
        return failures;
    }

    private static bool TryDeleteFile(string path)
    {
        try
        {
            if (!File.Exists(path)) return true;

            // Salt-okunur öznitelik silmeyi engeller; önce temizle.
            var attributes = File.GetAttributes(path);
            if (attributes.HasFlag(FileAttributes.ReadOnly))
                File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);

            File.Delete(path);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Dosya kullanımda olabilir (uygulama hâlâ çalışıyor).
            return false;
        }
    }

    private static void TryDeleteEmptyDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any())
                Directory.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>
    /// Eski kapatma kancası (manifest'te <c>PreUninstallArguments</c>): uygulama
    /// çalışıyorsa ona kapatma argümanlarını gönderir, kapanmasını bekler,
    /// süre dolarsa sonlandırır. Kanca tanımlı değilse hiçbir şey yapmaz.
    /// </summary>
    public static void RunPreUninstallHook(InstallationRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (string.IsNullOrWhiteSpace(record.PreUninstallProcessName) ||
            string.IsNullOrWhiteSpace(record.PreUninstallExecutable))
            return;

        var procName = Path.GetFileNameWithoutExtension(record.PreUninstallProcessName!);
        var running = System.Diagnostics.Process.GetProcessesByName(procName);
        if (running.Length == 0)
            return;

        try
        {
            if (File.Exists(record.PreUninstallExecutable))
            {
                using var helper = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = record.PreUninstallExecutable!,
                    Arguments = record.PreUninstallArguments ?? string.Empty,
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                helper?.WaitForExit(3000);
            }

            var deadline = DateTime.UtcNow.AddSeconds(Math.Clamp(record.PreUninstallTimeoutSeconds, 1, 30));
            while (DateTime.UtcNow < deadline)
            {
                var remaining = System.Diagnostics.Process.GetProcessesByName(procName);
                foreach (var p in remaining) p.Dispose();
                if (remaining.Length == 0)
                    return;
                Thread.Sleep(250);
            }

            foreach (var p in System.Diagnostics.Process.GetProcessesByName(procName))
            {
                try { p.Kill(entireProcessTree: true); }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
                finally { p.Dispose(); }
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Kanca en iyi çaba ile çalışır; ardından RunningAppService kalanları ele alır.
        }
        finally
        {
            foreach (var p in running) p.Dispose();
        }
    }
}
