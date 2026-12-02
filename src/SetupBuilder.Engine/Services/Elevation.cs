using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;

namespace SetupBuilder.Engine.Services;

/// <summary>Yönetici yetkisi tespiti ve UAC ile yeniden başlatma.</summary>
public static class Elevation
{
    /// <summary>Süreç şu anda yükseltilmiş (elevated) çalışıyor mu?</summary>
    public static bool IsElevated()
    {
        // Windows dışı platformlarda bu motor zaten çalışmaz; yine de güvenli davran.
        if (!OperatingSystem.IsWindows()) return false;

        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    /// <summary>
    /// Aynı exe'yi "runas" fiiliyle yeniden başlatır (UAC istemi çıkar).
    /// </summary>
    /// <param name="arguments">Yeni sürece aktarılacak komut satırı.</param>
    /// <returns>
    /// Yeni süreç başlatıldıysa true (çağıran hemen çıkmalıdır).
    /// Kullanıcı UAC istemini reddettiyse false.
    /// </returns>
    public static bool RelaunchElevated(string? arguments = null)
    {
        var exePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exePath)) return false;

        var psi = new ProcessStartInfo
        {
            FileName = exePath,
            Arguments = arguments ?? string.Empty,
            // UseShellExecute + Verb="runas" -> UAC yükseltme istemi
            UseShellExecute = true,
            Verb = "runas",
            WorkingDirectory = Environment.CurrentDirectory
        };

        try
        {
            Process.Start(psi);
            return true;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
        {
            // Kullanıcı UAC istemini reddetti.
            return false;
        }
    }

    /// <summary>ERROR_CANCELLED — kullanıcı UAC istemini kapattı/reddetti.</summary>
    private const int ErrorCancelled = 1223;
}
