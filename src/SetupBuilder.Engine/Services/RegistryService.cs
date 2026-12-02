using System.Runtime.Versioning;
using Microsoft.Win32;
using SetupBuilder.Core.Manifest;

namespace SetupBuilder.Engine.Services;

/// <summary>
/// "Program Ekle/Kaldır" (Ayarlar > Uygulamalar) kaydını yazar ve siler.
/// </summary>
[SupportedOSPlatform("windows")]
public static class RegistryService
{
    /// <summary>
    /// Uninstall kaydını oluşturur.
    /// </summary>
    /// <returns>Yazılan anahtarın tam yolu (envantere kaydedilir).</returns>
    public static string WriteUninstallEntry(
        InstallManifest manifest,
        string installPath,
        string uninstallerPath,
        string? iconPath,
        long estimatedSizeBytes)
    {
        var perMachine = manifest.Install.Scope == InstallScope.PerMachine;
        var subKeyName = $@"{ManifestConstants.UninstallRegistryRoot}\{manifest.Product.ProductCode:B}";

        using var baseKey = OpenBaseKey(perMachine, writable: true);
        using var key = baseKey.CreateSubKey(subKeyName, writable: true)
            ?? throw new InvalidOperationException("Uninstall registry anahtarı oluşturulamadı.");

        key.SetValue("DisplayName", manifest.Product.Name, RegistryValueKind.String);
        key.SetValue("DisplayVersion", manifest.Product.Version, RegistryValueKind.String);
        key.SetValue("Publisher", manifest.Product.Publisher, RegistryValueKind.String);
        key.SetValue("InstallLocation", installPath, RegistryValueKind.String);

        // Tırnaklar şart: yol boşluk içerdiğinde Windows komutu bölmesin.
        key.SetValue("UninstallString", $"\"{uninstallerPath}\" {ManifestConstants.UninstallSwitch}",
                     RegistryValueKind.String);
        key.SetValue("QuietUninstallString", $"\"{uninstallerPath}\" {ManifestConstants.UninstallSwitch} /silent",
                     RegistryValueKind.String);

        key.SetValue("DisplayIcon", string.IsNullOrWhiteSpace(iconPath) ? uninstallerPath : iconPath,
                     RegistryValueKind.String);

        // EstimatedSize KİLOBAYT cinsinden DWORD'dür; bayt yazılırsa panel saçmalar.
        var sizeKb = (int)Math.Clamp(estimatedSizeBytes / 1024, 0, int.MaxValue);
        key.SetValue("EstimatedSize", sizeKb, RegistryValueKind.DWord);

        // Bu kurulum motoru onarma/değiştirme desteklemiyor; düğmeler gizlensin.
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);

        // Panel yyyyMMdd biçimi bekler.
        key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"), RegistryValueKind.String);

        if (!string.IsNullOrWhiteSpace(manifest.Product.HelpLink))
            key.SetValue("URLInfoAbout", manifest.Product.HelpLink!, RegistryValueKind.String);

        // Sürümün sayısal bileşenleri (bazı envanter araçları bunları okur).
        if (Version.TryParse(manifest.Product.Version, out var version))
        {
            key.SetValue("VersionMajor", version.Major, RegistryValueKind.DWord);
            key.SetValue("VersionMinor", Math.Max(version.Minor, 0), RegistryValueKind.DWord);
        }

        var hive = perMachine ? "HKEY_LOCAL_MACHINE" : "HKEY_CURRENT_USER";
        return $@"{hive}\{subKeyName}";
    }

    /// <summary>Uninstall kaydını siler. Anahtar yoksa sessizce geçer.</summary>
    public static void RemoveUninstallEntry(string productCode, bool perMachine)
    {
        var subKeyName = $@"{ManifestConstants.UninstallRegistryRoot}\{productCode}";

        try
        {
            using var baseKey = OpenBaseKey(perMachine, writable: true);
            baseKey.DeleteSubKeyTree(subKeyName, throwOnMissingSubKey: false);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException)
        {
            // Yetki yoksa kaldırma yine de devam etmeli; kullanıcıya üst katman bildirir.
        }
    }

    /// <summary>
    /// Doğru registry görünümünü açar.
    /// </summary>
    /// <remarks>
    /// 64-bit Windows'ta 32-bit süreçler HKLM\Software'i otomatik olarak
    /// <c>Wow6432Node</c>'a yönlendirir. Motorumuz win-x64 olarak yayınlandığı için
    /// bu sorun oluşmaz; yine de görünümü AÇIKÇA belirtmek, ileride x86 hedefi
    /// eklenirse kaydın yanlış yere düşmesini engeller.
    /// </remarks>
    /// <summary>HKCU\...\Run altına otomatik başlatma kaydı yazar.</summary>
    public static string WriteAutoStartEntry(string valueName, string exePath, string? arguments)
    {
        const string runKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        using var key = Registry.CurrentUser.CreateSubKey(runKeyPath, writable: true)
            ?? throw new InvalidOperationException("Otomatik başlatma registry anahtarı açılamadı.");

        var command = string.IsNullOrWhiteSpace(arguments)
            ? $"\"{exePath}\""
            : $"\"{exePath}\" {arguments}";
        key.SetValue(valueName, command, RegistryValueKind.String);
        return valueName;
    }

    /// <summary>HKCU\...\Run altındaki otomatik başlatma kaydını siler.</summary>
    public static void RemoveAutoStartEntry(string? valueName)
    {
        if (string.IsNullOrWhiteSpace(valueName))
            return;

        try
        {
            const string runKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
            using var key = Registry.CurrentUser.OpenSubKey(runKeyPath, writable: true);
            key?.DeleteValue(valueName, throwOnMissingValue: false);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException)
        {
        }
    }

    private static RegistryKey OpenBaseKey(bool perMachine, bool writable)
    {
        var hive = perMachine ? RegistryHive.LocalMachine : RegistryHive.CurrentUser;
        return RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
    }
}
