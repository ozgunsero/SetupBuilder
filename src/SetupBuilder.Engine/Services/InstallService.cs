using SetupBuilder.Core.Install;
using SetupBuilder.Core.Payload;
using SetupBuilder.Engine.Wizard;

namespace SetupBuilder.Engine.Services;

/// <summary>
/// Kurulumu yürüten sınıf. UI'dan tamamen bağımsızdır; yalnızca ilerleme bildirir.
/// </summary>
/// <remarks>
/// İşlem sırası:
///   1. Hedef dizini doğrula ve oluştur
///   2. Dosyaları çıkar
///   3. Uninstall.exe'yi yerleştir
///   4. Kısayolları oluştur
///   5. Registry kaydını yaz
///   6. Envanteri (install.log.json) diske yaz
///
/// Taşınabilir modda yalnızca 1. ve 2. adımlar yürütülür.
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
            InstalledAtUtc = DateTimeOffset.UtcNow,
            Language = manifest.Ui.Language,
            Update = manifest.Update is { IsConfigured: true } ? manifest.Update : null
        };

        var rootCreated = !Directory.Exists(targetPath);
        string? downloadedPackage = null;

        try
        {
            // --- 1) Hedef dizin ------------------------------------------------
            Directory.CreateDirectory(targetPath);
            if (rootCreated) record.Directories.Add(targetPath);

            // --- 1b) Eksik ön-gereksinimleri sessiz kur --------------------------
            // Dosyalardan ÖNCE: bileşen kurulamazsa (ör. UAC reddi) yükseltmede eski
            // sürümün dosyalarına hiç dokunulmamış olur.
            // Denetim burada yeniden yapılır: sessiz kurulumda sayfa hiç gösterilmez,
            // sihirbazda ise sayfa ile bu an arasında kullanıcı bileşeni kurmuş olabilir.
            if (!context.PortableMode && OperatingSystem.IsWindows() &&
                PrerequisiteService.GetMissing(manifest.Prerequisites ?? []) is { Count: > 0 } missing)
            {
                PrerequisiteService.InstallMissing(
                    missing,
                    targetPath,
                    progress,
                    cancellationToken);
            }

            // --- 1c) Web kurulum paketi: dosyaları içeren tam paketi indir ---------
            if (manifest.Payload.IsWebInstaller && context.RemotePackage is null)
                downloadedPackage = DownloadFullPackage(context, progress, cancellationToken);

            // --- 2) Dosyaları çıkar --------------------------------------------
            var extraction = context.FilesPackage.ExtractFiles(targetPath, progress, cancellationToken);
            record.Files.AddRange(extraction.Files);
            // Klasörler en derinden köke doğru; kök dizini en sona koy.
            record.Directories.InsertRange(0, extraction.Directories);

            cancellationToken.ThrowIfCancellationRequested();

            // Taşınabilir kurulum: yalnızca dosyalar. Sistemde iz bırakılmaz,
            // bu yüzden envanter de yazılmaz (kaldırmak = klasörü silmek).
            if (context.PortableMode)
                return record;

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

            // --- 4b) "Kaldır" kısayolu ------------------------------------------
            // Uninstall.exe'nin kendi simgesi Setup.exe ile aynıdır (bayt dilimi
            // olduğu için). Ayırt edici simge, hedefinden bağımsız simge taşıyabilen
            // bir .lnk kısayoluna uygulanır.
            if (OperatingSystem.IsWindows() && uninstallerPath is not null)
                UninstallShortcut.Create(context, record, uninstallerPath, targetPath);

            // --- 4c) Otomatik güncelleme: "denetle" kısayolu ve oturum açılışı ----
            // Güncelleyici Uninstall.exe'nin kendisidir (--update).
            if (OperatingSystem.IsWindows() && uninstallerPath is not null && record.Update is { } update)
            {
                if (update.CreateCheckShortcut)
                    UninstallShortcut.CreateUpdateShortcut(context, record, uninstallerPath, targetPath);

                if (update.CheckAtLogon)
                    record.UpdateCheckRegistryValueName = RegistryService.WriteAutoStartEntry(
                        manifest.Product.Name + " Update", uninstallerPath,
                        $"{Uninstall.UpdateRunner.UpdateSwitch} {Uninstall.UpdateRunner.BackgroundSwitch}");
            }

            cancellationToken.ThrowIfCancellationRequested();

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

            // --- 5b) Windows ile başlat & eski kapatma kancası --------------------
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
            // Kaldırma komutları envantere kopyalanır: kaldırıcı manifest'i görmez.
            // Kurulum sonrası komutlardan ÖNCE yazılır; böylece bir komut yarıda
            // kalsa bile envanter tutarlı olur ve geri alma onları çalıştırabilir.
            // Yükseltme: Başlat Menüsü klasörünü önceki sürüm oluşturduysa bu sürüm onu
            // "var" bulur ve kaydetmez; kaldırırken boş klasör kalmasın diye devral.
            if (context.Existing?.Record is { StartMenuFolder: { } previousFolder } &&
                record.StartMenuFolder is null && Directory.Exists(previousFolder))
                record.StartMenuFolder = previousFolder;

            record.UninstallCommands = [.. manifest.Install.PreUninstallCommands ?? []];
            WriteRecord(record, targetPath);

            // --- 7) Kurulum sonrası komutlar -------------------------------------
            if (manifest.Install.PostInstallCommands is { Count: > 0 } postCommands)
            {
                record.PostInstallCommandsStarted = true;
                CommandRunner.RunAll(postCommands, manifest, targetPath, cancellationToken: cancellationToken);
            }

            // --- 8) Yükseltme: eski sürümün artık kullanılmayan izlerini temizle -
            if (OperatingSystem.IsWindows() && context.Existing?.Record is { } previous)
                ExistingInstallService.RemoveLeftovers(previous, record);

            return record;
        }
        catch
        {
            // Hata veya iptal: yapılan her şeyi geri al.
            Rollback(record);
            throw;
        }
        finally
        {
            // İndirilen tam paket artık gerekmez (Uninstall.exe web paketinin kendi motorundan üretilir).
            if (downloadedPackage is not null)
            {
                context.RemotePackage?.Dispose();
                context.RemotePackage = null;
                FileDownloader.TryDelete(downloadedPackage);
            }
        }
    }

    /// <summary>
    /// Web kurulum paketi: manifest'teki adresten tam Setup.exe'yi indirir, SHA-256
    /// ile doğrular, açar ve aynı ürünün aynı sürümü olduğunu denetler.
    /// </summary>
    /// <returns>İndirilen dosyanın yolu (iş bitince silinir).</returns>
    private static string DownloadFullPackage(
        WizardContext context, IProgress<PayloadProgress>? progress, CancellationToken cancellationToken)
    {
        var info = context.Manifest.Payload;
        var s = context.S;
        var folder = Path.Combine(Path.GetTempPath(), "SetupBuilder-web", Guid.NewGuid().ToString("N"));

        var path = FileDownloader.Download(info.RemotePackageUrl, folder, s.DownloadingPackageName, "Setup.exe",
            info.RemotePackageSha256,
            (done, total, text) => progress?.Report(new(PayloadPhase.DownloadingPackage, text, done,
                total > 0 ? total : info.RemotePackageBytes)),
            cancellationToken);

        try
        {
            progress?.Report(new(PayloadPhase.DownloadingPackage, s.DownloadingPackageName, 0, 0));
            var package = PayloadPackage.Open(path, verifyIntegrity: true);

            var expected = context.Manifest.Product;
            var actual = package.Manifest.Product;
            if (actual.ProductCode != expected.ProductCode ||
                Core.Manifest.ProductVersion.Compare(actual.Version, expected.Version) != 0 ||
                package.Manifest.Payload.IsWebInstaller)
            {
                package.Dispose();
                throw new InvalidOperationException(s.WebPackageMismatch);
            }

            context.RemotePackage = package;
            return path;
        }
        catch
        {
            FileDownloader.TryDelete(path);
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

        // Kurulum sonrası komutlar çalışmaya başladıysa yaptıklarını kaldırma
        // komutlarıyla geri al (ör. COM kaydı). Hatalar yok sayılır.
        if (record.PostInstallCommandsStarted)
        {
            try { CommandRunner.RunAll(record.UninstallCommands, null, record.InstallPath, bestEffort: true); }
            catch (Exception ex) when (ex is not OutOfMemoryException) { }
        }

        // Registry kaydı en önce silinmeli: yarım kurulum panelde görünmesin.
        if (OperatingSystem.IsWindows() && record.UninstallRegistryKey is not null)
            RegistryService.RemoveUninstallEntry(record.ProductCode, record.PerMachine);

        if (OperatingSystem.IsWindows() && record.AutoStartRegistryValueName is not null)
            RegistryService.RemoveAutoStartEntry(record.AutoStartRegistryValueName);

        if (OperatingSystem.IsWindows() && record.UpdateCheckRegistryValueName is not null)
            RegistryService.RemoveAutoStartEntry(record.UpdateCheckRegistryValueName);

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
