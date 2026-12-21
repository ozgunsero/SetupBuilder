using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace SetupBuilder.Engine.Services;

/// <summary>Kurulumu engelleyen, çalışmakta olan bir süreç.</summary>
/// <param name="ProcessId">Süreç kimliği.</param>
/// <param name="Name">Gösterilecek ad (pencere başlığı veya exe adı).</param>
/// <param name="Path">Exe'nin tam yolu (alınamadıysa null).</param>
public sealed record RunningApp(int ProcessId, string Name, string? Path);

/// <summary>
/// Kurulum dizininden çalışan uygulamaları bulur ve kapatır.
/// </summary>
/// <remarks>
/// Çalışan bir exe veya yüklenmiş bir dll Windows tarafından kilitlenir; üzerine
/// yazmak "dosya kullanımda" hatasıyla kurulumu (ve rollback'i) tetikler.
///
/// Eşleştirme kuralları:
///   - Exe yolu kurulum dizininin ALTINDA olan her süreç (yol ile, ad ile değil:
///     aynı adlı başka bir uygulamayı yanlışlıkla kapatmayalım).
///   - Manifest'te açıkça listelenen ek süreç adları (ad ile).
///
/// Kapatma sırası: önce ana pencereye WM_CLOSE (uygulama verisini kaydedebilsin),
/// süre dolarsa süreç sonlandırılır.
/// </remarks>
public static class RunningAppService
{
    /// <summary>Düzgün kapanma için verilen toplam süre.</summary>
    public static readonly TimeSpan GracefulTimeout = TimeSpan.FromSeconds(8);

    /// <summary>Kurulumu engelleyen süreçleri listeler.</summary>
    public static IReadOnlyList<RunningApp> Find(string installDirectory, IEnumerable<string>? additionalNames = null)
    {
        var root = NormalizeDirectory(installDirectory);
        var extra = new HashSet<string>(
            (additionalNames ?? []).Where(n => !string.IsNullOrWhiteSpace(n)).Select(NormalizeName),
            StringComparer.OrdinalIgnoreCase);

        var selfId = Environment.ProcessId;
        var result = new List<RunningApp>();

        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    if (process.Id == selfId || process.Id <= 4) continue;   // kendimiz, Idle, System

                    var path = TryGetImagePath(process);
                    var underRoot = root is not null && path is not null &&
                                    path.StartsWith(root, StringComparison.OrdinalIgnoreCase);
                    var byName = extra.Contains(process.ProcessName);

                    if (!underRoot && !byName) continue;

                    // Uninstall'un %TEMP% kopyası gibi kendi motor kopyalarımızı atla.
                    if (path is not null && string.Equals(path, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
                        continue;

                    var title = SafeGet(() => process.MainWindowTitle);
                    var name = string.IsNullOrWhiteSpace(title)
                        ? process.ProcessName + ".exe"
                        : $"{title} ({process.ProcessName}.exe)";

                    result.Add(new RunningApp(process.Id, name, path));
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
                {
                    // Süreç bu arada kapandı ya da erişim yok; atla.
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Verilen süreçleri kapatır. Önce düzgünce (WM_CLOSE), süre dolunca zorla.
    /// </summary>
    /// <returns>Kapatılamayan süreçler (boşsa hepsi kapandı).</returns>
    public static IReadOnlyList<RunningApp> Close(IReadOnlyList<RunningApp> apps, TimeSpan? gracefulTimeout = null)
    {
        var processes = new List<(RunningApp App, Process Process)>();
        foreach (var app in apps)
        {
            try { processes.Add((app, Process.GetProcessById(app.ProcessId))); }
            catch (ArgumentException) { /* zaten kapanmış */ }
        }

        try
        {
            // --- 1) Düzgün kapatma isteği ------------------------------------
            foreach (var (_, p) in processes)
                SafeGet(() => !p.HasExited && p.CloseMainWindow());

            var deadline = DateTime.UtcNow + (gracefulTimeout ?? GracefulTimeout);
            foreach (var (_, p) in processes)
            {
                var remaining = deadline - DateTime.UtcNow;
                if (remaining > TimeSpan.Zero) SafeGet(() => p.WaitForExit(remaining));
            }

            // --- 2) Hâlâ açık olanları sonlandır -----------------------------
            var failed = new List<RunningApp>();
            foreach (var (app, p) in processes)
            {
                try
                {
                    if (p.HasExited) continue;
                    p.Kill(entireProcessTree: true);
                    if (!p.WaitForExit(5000)) failed.Add(app);
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
                {
                    // Erişim reddedildi (ör. başka kullanıcının / yükseltilmiş süreç).
                    if (!SafeGet(() => p.HasExited)) failed.Add(app);
                }
            }

            return failed;
        }
        finally
        {
            foreach (var (_, p) in processes) p.Dispose();
        }
    }

    /// <summary>
    /// Süreçlerin exe yolunu döner. <see cref="Process.MainModule"/> yerine
    /// QueryFullProcessImageName kullanılır: sınırlı sorgu hakkıyla da çalışır ve
    /// 32/64 bit karışıklığından etkilenmez.
    /// </summary>
    private static string? TryGetImagePath(Process process)
    {
        var handle = OpenProcess(ProcessQueryLimitedInformation, false, process.Id);
        if (handle == IntPtr.Zero) return null;

        try
        {
            var buffer = new StringBuilder(1024);
            var size = buffer.Capacity;
            return QueryFullProcessImageName(handle, 0, buffer, ref size) ? buffer.ToString(0, size) : null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    private static string? NormalizeDirectory(string? directory)
    {
        if (string.IsNullOrWhiteSpace(directory)) return null;
        try
        {
            var full = System.IO.Path.GetFullPath(directory);
            return full.EndsWith(System.IO.Path.DirectorySeparatorChar) ? full : full + System.IO.Path.DirectorySeparatorChar;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>"Acme.exe" ve "Acme" aynı süreci gösterir (ProcessName uzantısızdır).</summary>
    private static string NormalizeName(string name)
    {
        var n = System.IO.Path.GetFileName(name.Trim());
        return n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? n[..^4] : n;
    }

    private static T? SafeGet<T>(Func<T> getter)
    {
        try { return getter(); }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            return default;
        }
    }

    private const uint ProcessQueryLimitedInformation = 0x1000;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint access, bool inheritHandle, int processId);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "QueryFullProcessImageNameW")]
    private static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder exeName, ref int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);
}
