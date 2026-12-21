using System.Runtime.Versioning;
using SetupBuilder.Core.Install;
using SetupBuilder.Core.Manifest;
using SetupBuilder.Engine.Localization;
using SetupBuilder.Engine.Wizard;

namespace SetupBuilder.Engine.Services;

/// <summary>
/// Başlat Menüsüne, uygulamayı kaldırmak için ayrı bir kısayol koyar.
/// </summary>
/// <remarks>
/// <para>
/// <b>Neden kısayol, neden Uninstall.exe'nin kendi ikonu değil?</b>
/// Kurulum dizinine bıraktığımız <c>Uninstall.exe</c>, Setup.exe'nin ilk
/// <c>PayloadOffset</c> baytlık dilimidir — yani motor şablonunun aynısı. Dolayısıyla
/// ikonu da Setup.exe ile zorunlu olarak aynıdır. Ona ayrı bir ikon vermek, pakete
/// ikinci bir motor şablonu gömmeyi gerektirirdi (Setup.exe başına +25-30 MB).
/// </para>
/// <para>
/// Oysa bir <c>.lnk</c> kısayolunun ikonu hedefinden tamamen bağımsızdır. Kullanıcının
/// gerçekte gördüğü yer de Başlat Menüsü olduğu için, ayırt edici kaldırma simgesini
/// kısayola uygulamak bedelsiz ve yeterlidir.
/// </para>
/// <para>
/// Oluşturulan her şey (ikon dosyası ve .lnk) envantere yazılır; kaldırıcı asla
/// tahmin etmez, yalnızca kayıtlı olanları siler.
/// </para>
/// </remarks>
[SupportedOSPlatform("windows")]
public static class UninstallShortcut
{
    /// <summary>Kaldırma kısayolunu (ve gerekiyorsa ikonunu) oluşturur.</summary>
    /// <param name="context">Sihirbaz bağlamı; manifest ve paket buradan gelir.</param>
    /// <param name="record">Kurulum envanteri; oluşturulanlar buraya eklenir.</param>
    /// <param name="uninstallerPath">Kurulum dizinindeki Uninstall.exe'nin tam yolu.</param>
    /// <param name="installPath">Kurulum dizini.</param>
    public static void Create(
        WizardContext context,
        InstallationRecord record,
        string uninstallerPath,
        string installPath)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(record);

        var manifest = context.Manifest;
        if (!manifest.Install.CreateUninstallShortcut) return;

        try
        {
            var iconPath = ExtractIcon(context, installPath, record);

            var perMachine = manifest.Install.Scope == InstallScope.PerMachine;
            var programsRoot = Environment.GetFolderPath(perMachine
                ? Environment.SpecialFolder.CommonPrograms
                : Environment.SpecialFolder.Programs);

            var targetDir = programsRoot;

            if (!string.IsNullOrWhiteSpace(manifest.Shortcuts.StartMenuFolderName))
            {
                targetDir = Path.Combine(programsRoot,
                    PathTokens.SanitizeFolderName(manifest.Shortcuts.StartMenuFolderName!));

                // Klasörü ShortcutService zaten oluşturmuş olabilir. Burada ilk kez
                // oluşuyorsa, kaldırırken silebilmek için envantere not ediyoruz.
                if (!Directory.Exists(targetDir))
                {
                    Directory.CreateDirectory(targetDir);
                    record.StartMenuFolder ??= targetDir;
                }
            }

            var displayName = string.IsNullOrWhiteSpace(manifest.Shortcuts.ShortcutDisplayName)
                ? manifest.Product.Name
                : manifest.Shortcuts.ShortcutDisplayName!;

            var fileName = PathTokens.SanitizeFolderName(
                string.Format(Strings.Current.UninstallShortcutFormat, displayName)) + ".lnk";
            var shortcutPath = Path.Combine(targetDir, fileName);

            ShortcutService.Create(
                shortcutPath,
                uninstallerPath,
                installPath,
                string.Format(Strings.Current.UninstallShortcutDescriptionFormat, displayName),
                iconPath);

            record.Shortcuts.Add(shortcutPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                       or System.Runtime.InteropServices.COMException)
        {
            // Kaldırma kısayolu bir kolaylıktır: Program Ekle/Kaldır girdisi ve
            // Uninstall.exe zaten yerinde. Bu yüzden kurulumu durdurmuyoruz.
        }
    }

    /// <summary>
    /// Başlat Menüsüne "Güncelleştirmeleri denetle" kısayolu koyar
    /// (hedef: <c>Uninstall.exe --update</c>, simge: uygulamanın kendisi).
    /// </summary>
    public static void CreateUpdateShortcut(
        WizardContext context, InstallationRecord record, string uninstallerPath, string installPath)
    {
        var manifest = context.Manifest;
        try
        {
            var perMachine = manifest.Install.Scope == InstallScope.PerMachine;
            var targetDir = Environment.GetFolderPath(perMachine
                ? Environment.SpecialFolder.CommonPrograms
                : Environment.SpecialFolder.Programs);

            if (!string.IsNullOrWhiteSpace(manifest.Shortcuts.StartMenuFolderName))
            {
                targetDir = Path.Combine(targetDir, PathTokens.SanitizeFolderName(manifest.Shortcuts.StartMenuFolderName!));
                if (!Directory.Exists(targetDir))
                {
                    Directory.CreateDirectory(targetDir);
                    record.StartMenuFolder ??= targetDir;
                }
            }

            var displayName = string.IsNullOrWhiteSpace(manifest.Shortcuts.ShortcutDisplayName)
                ? manifest.Product.Name
                : manifest.Shortcuts.ShortcutDisplayName!;
            var shortcutPath = Path.Combine(targetDir, PathTokens.SanitizeFolderName(
                string.Format(Strings.Current.UpdateCheckShortcutFormat, displayName)) + ".lnk");

            var icon = File.Exists(context.MainExecutablePath) ? context.MainExecutablePath : null;
            ShortcutService.Create(shortcutPath, uninstallerPath, installPath,
                string.Format(Strings.Current.UpdateCheckShortcutFormat, displayName), icon,
                Uninstall.UpdateRunner.UpdateSwitch);

            record.Shortcuts.Add(shortcutPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                       or System.Runtime.InteropServices.COMException)
        {
            // Kolaylık kısayolu; kurulumu durdurmaz.
        }
    }

    /// <summary>
    /// Paketteki kaldırma ikonunu kurulum dizinine çıkarır.
    /// </summary>
    /// <remarks>
    /// İkon, kısayolun yanında kalıcı olarak durmalıdır: <c>.lnk</c> ikonu dosya
    /// yoluyla saklar, kopyalanmış bir görüntü olarak değil. İkon silinirse kısayol
    /// varsayılan simgeye düşer.
    /// </remarks>
    private static string? ExtractIcon(WizardContext context, string installPath, InstallationRecord record)
    {
        var assetName = context.Manifest.Product.UninstallIconAssetName;
        if (string.IsNullOrWhiteSpace(assetName)) return null;

        try
        {
            using var stream = context.Package.OpenAsset(assetName);
            if (stream is null) return null;

            var iconPath = Path.Combine(installPath, Path.GetFileName(assetName));

            using (var file = new FileStream(iconPath, FileMode.Create, FileAccess.Write, FileShare.None))
                stream.CopyTo(file);

            record.Files.Add(iconPath);
            return iconPath;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
