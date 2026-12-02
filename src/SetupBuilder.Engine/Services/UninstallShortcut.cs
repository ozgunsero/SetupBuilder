using System.Runtime.Versioning;
using SetupBuilder.Core.Install;
using SetupBuilder.Core.Manifest;
using SetupBuilder.Engine.Wizard;

namespace SetupBuilder.Engine.Services;

/// <summary>
/// Başlat Menüsüne, kendine ait ikonu olan bir "Kaldır" kısayolu bırakır.
/// </summary>
/// <remarks>
/// NEDEN KISAYOL, NEDEN EXE İKONU DEĞİL:
///
/// Uninstall.exe, Setup.exe'nin payload'dan önceki bayt dilimidir; dolayısıyla
/// ikonunu Engine şablonundan miras alır. Üretilmiş bir exe'nin PE kaynak
/// bölümünü sonradan değiştirmek dosyayı yeniden yazar ve hem .NET single-file
/// paketinin hem de bizim payload'ımızın ofsetlerini kaydırır — exe hiç açılmaz.
///
/// .lnk dosyaları ise hedefinden BAĞIMSIZ bir ikon taşıyabilir. Kullanıcı da
/// kaldırma işlemine zaten Başlat Menüsü veya "Program Ekle/Kaldır" üzerinden
/// gider; ayırt edici ikonun görüneceği yer tam olarak burasıdır.
/// </remarks>
[SupportedOSPlatform("windows")]
internal static class UninstallShortcut
{
    /// <summary>Kaldırma kısayolunu oluşturur. Kapalıysa hiçbir şey yapmaz.</summary>
    public static void Create(
        WizardContext context,
        InstallationRecord record,
        string uninstallerPath,
        string installPath)
    {
        var manifest = context.Manifest;
        if (!manifest.Install.CreateUninstallShortcut) return;

        try
        {
            var iconPath = IkonuCikar(context, record, installPath);
            var klasor = BaslatMenusuKlasoru(manifest, record);

            var ad = string.Format(context.S.UninstallShortcutNameFormat, manifest.Product.Name);
            var lnk = Path.Combine(klasor, PathTokens.SanitizeFolderName(ad) + ".lnk");

            ShortcutService.Create(
                lnk,
                uninstallerPath,
                installPath,
                string.Format(context.S.UninstallShortcutDescriptionFormat, manifest.Product.Name),
                iconPath);

            record.Shortcuts.Add(lnk);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Kaldırma kısayolu kolaylıktır; oluşmadı diye kurulumu düşürmeyiz.
            // Kaldırma yolu zaten registry ve Uninstall.exe üzerinden çalışıyor.
        }
    }

    /// <summary>Kaldırma ikonunu kurulum dizinine çıkarır. Yoksa null döner.</summary>
    private static string? IkonuCikar(WizardContext context, InstallationRecord record, string installPath)
    {
        var asset = context.Manifest.Product.UninstallIconAssetName;
        if (string.IsNullOrWhiteSpace(asset)) return null;

        try
        {
            using var stream = context.Package.OpenAsset(asset);
            if (stream is null) return null;

            var hedef = Path.Combine(installPath, Path.GetFileName(asset));
            using (var dosya = new FileStream(hedef, FileMode.Create, FileAccess.Write, FileShare.None))
                stream.CopyTo(dosya);

            record.Files.Add(hedef);
            return hedef;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// Kısayolun konacağı Başlat Menüsü klasörü.
    /// Uygulama kısayollarıyla AYNI klasör kullanılır ki ikisi bir arada dursun.
    /// </summary>
    private static string BaslatMenusuKlasoru(InstallManifest manifest, InstallationRecord record)
    {
        var perMachine = manifest.Install.Scope == InstallScope.PerMachine;

        var programs = Environment.GetFolderPath(perMachine
            ? Environment.SpecialFolder.CommonPrograms
            : Environment.SpecialFolder.Programs);

        var ad = manifest.Shortcuts.StartMenuFolderName;
        if (string.IsNullOrWhiteSpace(ad)) return programs;

        var klasor = Path.Combine(programs, PathTokens.SanitizeFolderName(ad));

        if (!Directory.Exists(klasor))
        {
            Directory.CreateDirectory(klasor);

            // Klasörü BİZ oluşturduysak kaldırırken silinebilmesi için kaydet.
            record.StartMenuFolder ??= klasor;
        }

        return klasor;
    }
}
