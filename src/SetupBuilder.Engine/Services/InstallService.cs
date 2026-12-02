using SetupBuilder.Core.Install;
using SetupBuilder.Core.Payload;
using SetupBuilder.Engine.Wizard;

namespace SetupBuilder.Engine.Services;

/// <summary>
/// Kurulumu yürüten sınıf. UI'dan tamamen bağımsızdır; yalnızca ilerleme bildirir.
/// </summary>
/// <remarks>
/// İşlem sırası (Adım 4'te kısayol/registry/uninstaller adımları eklenecek):
///   1. Hedef dizini doğrula ve oluştur
///   2. Dosyaları çıkar
///   3. [Adım 4] Uninstall.exe'yi yerleştir
///   4. [Adım 4] Kısayolları oluştur
///   5. [Adım 4] Registry kaydını yaz
///   6. Envanteri (install.log.json) diske yaz
///
/// Herhangi bir adım başarısız olursa <see cref="Rollback"/> ile o ana kadar
/// yapılan tüm değişiklikler geri alınır — yarım kurulum bırakılmaz.
/// </remarks>
public sealed class InstallService
{
    /// <summary>Kurulumu baştan sona yürütür.</summary>
    /// <exception cref="OperationCanceledException">Kullanıcı iptal ettiğinde (geri alma yapıldıktan sonra).</exception>
    public InstallationRecord Install(
        WizardContext context,
        IProgress<PayloadProgress>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var manifest = context.Manifest;
        var targetPath = Path.GetFullPath(context.InstallPath);

        var record = new InstallationRecord
        {
            ProductName = manifest.Product.Name,
            ProductVersion = manifest.Product.Version,
            ProductCode = manifest.Product.ProductCode.ToString("B"),
            InstallPath = targetPath,
            PerMachine = manifest.Install.Scope == Core.Manifest.InstallScope.PerMachine,
            InstalledAtUtc = DateTimeOffset.UtcNow
        };

        var rootCreated = !Directory.Exists(targetPath);

        try
        {
            // --- 1) Hedef dizin ------------------------------------------------
            Directory.CreateDirectory(targetPath);
            if (rootCreated) record.Directories.Add(targetPath);

            // --- 2) Dosyaları çıkar --------------------------------------------
            var extraction = context.Package.ExtractFiles(targetPath, progress, cancellationToken);
            record.Files.AddRange(extraction.Files);
            // Klasörler en derinden köke doğru; kök dizini en sona koy.
            record.Directories.InsertRange(0, extraction.Directories);

            cancellationToken.ThrowIfCancellationRequested();

            // --- 2b) Eksik ön-gereksinimleri sessiz kur --------------------------
            if (OperatingSystem.IsWindows() && context.MissingPrerequisites.Count > 0)
            {
                PrerequisiteService.InstallMissing(
                    context.MissingPrerequisites,
                    targetPath,
                    progress,
                    cancellationToken);
            }

            // --- 2c) Özel yapılandırma JSON'ı yaz (örn. API_ID / API_HASH DPAPI) -
            if (OperatingSystem.IsWindows() &&
                manifest.CustomConfig is not null &&
                !context.CustomConfigSkipped &&
                context.CustomConfigValues.Count > 0)
            {
                CustomConfigWriter.WriteConfig(
                    manifest.CustomConfig,
                    manifest,
                    targetPath,
                    context.CustomConfigValues);
            }

            // --- 3) Uninstall.exe'yi yerleştir ---------------------------------
            // Registry'deki UninstallString buna işaret edeceği için kısayol/registry
            // adımlarından ÖNCE yapılmalıdır.
            string? uninstallerPath = null;
            if (manifest.Install.CreateUninstaller)
            {
                uninstallerPath = UninstallerDeployer.Deploy(context.Package.Footer, targetPath);
                record.Files.Add(uninstallerPath);
            }

            // Kısayol ve registry ikonu için pakette ikon varsa diske çıkar.
            var iconPath = ExtractIcon(context, targetPath, record);

            cancellationToken.ThrowIfCancellationRequested();

            // --- 4) Kısayollar --------------------------------------------------
            if (OperatingSystem.IsWindows() &&
                (context.CreateDesktopShortcut || context.CreateStartMenuShortcut))
            {
                var shortcuts = ShortcutService.CreateAll(
                    manifest,
                    targetPath,
                    context.MainExecutablePath,
                    context.CreateDesktopShortcut && manifest.Shortcuts.OfferDesktopShortcut,
                    context.CreateStartMenuShortcut && manifest.Shortcuts.OfferStartMenuShortcut,
                    iconPath);

                record.Shortcuts.AddRange(shortcuts.Shortcuts);
                record.StartMenuFolder = shortcuts.CreatedStartMenuFolder;
            }

            cancellationToken.ThrowIfCancellationRequested();

            // --- 4b) "Kaldır" kısayolu -------------------------------------------
            // Uninstall.exe'nin kendi ikonu Setup.exe ile aynıdır (bayt dilimi
            // olduğu için). Ayırt edici ikon, hedeften bağımsız ikon taşıyabilen
            // bir .lnk kısayoluna uygulanır.
            if (OperatingSystem.IsWindows() && uninstallerPath is not null)
                UninstallShortcut.Create(context, record, uninstallerPath, targetPath);

            // --- 5) Registry (Program Ekle/Kaldır) -------------------------------
            if (OperatingSystem.IsWindows() &&
                manifest.Install.RegisterInAddRemovePrograms &&
                uninstallerPath is not null)
            {
                record.UninstallRegistryKey = RegistryService.WriteUninstallEntry(
                    manifest,
                    targetPath,
                    uninstallerPath,
                    iconPath,
                    manifest.Payload.UncompressedBytes);
            }

            // --- 5b) Windows ile başlat & Kaldırma öncesi kanca ---------------
            if (OperatingSystem.IsWindows() && context.CreateAutoStart && !string.IsNullOrWhiteSpace(context.MainExecutablePath))
            {
                var valueName = string.IsNullOrWhiteSpace(manifest.Install.AutoStartRegistryValueName)
                    ? manifest.Product.Name
                    : manifest.Install.AutoStartRegistryValueName!;
                record.AutoStartRegistryValueName = RegistryService.WriteAutoStartEntry(
                    valueName,
                    context.MainExecutablePath,
                    manifest.Install.AutoStartArguments);
            }

            if (!string.IsNullOrWhiteSpace(manifest.Install.PreUninstallArguments))
            {
                record.PreUninstallExecutable = context.MainExecutablePath;
                record.PreUninstallArguments = manifest.Install.PreUninstallArguments;
                record.PreUninstallProcessName = manifest.Install.PreUninstallProcessName;
                record.PreUninstallTimeoutSeconds = Math.Max(1, manifest.Install.PreUninstallTimeoutSeconds);
            }

            // --- 6) Envanteri yaz ----------------------------------------------
            WriteRecord(record, targetPath);

            return record;
        }
        catch
        {
            // Hata veya iptal: yapılan her şeyi geri al.
            Rollback(record);
            throw;
        }
    }

    /// <summary>
    /// Paketteki .ico dosyasını kurulum dizinine çıkarır; kısayol ve
    /// "Program Ekle/Kaldır" ikonu olarak kullanılır. İkon yoksa null döner.
    /// </summary>
    private static string? ExtractIcon(WizardContext context, string targetPath, InstallationRecord record)
    {
        var assetName = context.Manifest.Product.IconAssetName;
        if (string.IsNullOrWhiteSpace(assetName)) return null;

        try
        {
            using var stream = context.Package.OpenAsset(assetName);
            if (stream is null) return null;

            var iconPath = Path.Combine(targetPath, Path.GetFileName(assetName));
            using (var file = new FileStream(iconPath, FileMode.Create, FileAccess.Write, FileShare.None))
                stream.CopyTo(file);

            record.Files.Add(iconPath);
            return iconPath;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // İkon kritik değildir; kurulumu bunun için durdurmayız.
            return null;
        }
    }

    /// <summary>Envanteri kurulum dizinine yazar (kendisi de envantere dahildir).</summary>
    private static void WriteRecord(InstallationRecord record, string targetPath)
    {
        var recordPath = Path.Combine(targetPath, ManifestConstantsAlias.InstallLogFileName);

        // Kaldırıcı, envanteri okuduktan sonra en son bu dosyayı silecek;
        // bu yüzden dosya listesine EKLEMİYORUZ (kendi kendini silme sırası bozulmasın).
        File.WriteAllText(recordPath, Core.Json.ManifestSerializer.SerializeRecord(record));
    }

    /// <summary>
    /// Başarısız/iptal edilmiş bir kurulumun izlerini siler.
    /// Silme hataları yutulur — geri alma sırasında ikinci bir hata vermek anlamsızdır.
    /// </summary>
    public static void Rollback(InstallationRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        // Registry kaydı en önce silinmeli: yarım kurulum panelde görünmesin.
        if (OperatingSystem.IsWindows() && record.UninstallRegistryKey is not null)
            RegistryService.RemoveUninstallEntry(record.ProductCode, record.PerMachine);

        if (OperatingSystem.IsWindows() && record.AutoStartRegistryValueName is not null)
            RegistryService.RemoveAutoStartEntry(record.AutoStartRegistryValueName);

        foreach (var shortcut in record.Shortcuts)
            TryDeleteFile(shortcut);

        // Yalnızca BU kurulumun oluşturduğu Başlat Menüsü klasörünü sil.
        if (record.StartMenuFolder is not null)
        {
            try
            {
                if (Directory.Exists(record.StartMenuFolder) &&
                    !Directory.EnumerateFileSystemEntries(record.StartMenuFolder).Any())
                    Directory.Delete(record.StartMenuFolder);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }

        foreach (var file in record.Files)
            TryDeleteFile(file);

        // Envanter dosyası listede olmadığı için ayrıca sil.
        TryDeleteFile(Path.Combine(record.InstallPath, ManifestConstantsAlias.InstallLogFileName));

        // Klasörler en derinden köke doğru; yalnızca BOŞ olanları sil.
        foreach (var dir in record.Directories)
        {
            try
            {
                if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any())
                    Directory.Delete(dir);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Kullanıcının başka dosyası olabilir; zorlamıyoruz.
            }
        }
    }

    private static void TryDeleteFile(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}

/// <summary>Uzun ad çakışmasını önlemek için kısayol.</summary>
internal static class ManifestConstantsAlias
{
    public const string InstallLogFileName = Core.Manifest.ManifestConstants.InstallLogFileName;
}
