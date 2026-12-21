using System.Diagnostics;
using SetupBuilder.Core.Manifest;

namespace SetupBuilder.Engine.Services;

/// <summary>Bir kurulum/kaldırma komutu başarısız olduğunda fırlatılır.</summary>
public sealed class InstallCommandException(string message, Exception? inner = null)
    : Exception(message, inner);

/// <summary>
/// Kurulum sonrası ve kaldırma öncesi komutlarını çalıştırır.
/// </summary>
/// <remarks>
/// Komutlar pencere açmadan, kurulum dizininde ve kurulumla aynı yetkiyle çalışır.
/// Kabuk (cmd) kullanılmaz: dosya ve bağımsız değişkenler doğrudan
/// <see cref="Process"/>'e verilir.
/// </remarks>
public static class CommandRunner
{
    /// <summary>Komutları sırayla çalıştırır. <paramref name="bestEffort"/> ise hiçbir hata yükseltilmez.</summary>
    /// <returns>Başarısız olan (ve yok sayılan) komutların açıklamaları.</returns>
    public static IReadOnlyList<string> RunAll(
        IEnumerable<InstallCommand>? commands,
        InstallManifest? manifest,
        string installDirectory,
        bool bestEffort = false,
        CancellationToken cancellationToken = default)
    {
        var failures = new List<string>();
        if (commands is null) return failures;

        foreach (var command in commands)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                Run(command, manifest, installDirectory);
            }
            catch (InstallCommandException ex) when (bestEffort || command.IgnoreFailure)
            {
                failures.Add(ex.Message);
            }
        }

        return failures;
    }

    /// <summary>Tek bir komutu çalıştırır ve bitmesini bekler.</summary>
    /// <exception cref="InstallCommandException">Başlatılamazsa, zaman aşımına uğrarsa ya da sıfırdan farklı kodla çıkarsa.</exception>
    public static void Run(InstallCommand command, InstallManifest? manifest, string installDirectory)
    {
        ArgumentNullException.ThrowIfNull(command);

        var fileName = Expand(command.FileName, manifest, installDirectory).Trim().Trim('"');
        var arguments = Expand(command.Arguments, manifest, installDirectory);

        if (string.IsNullOrWhiteSpace(fileName))
            throw new InstallCommandException("Komutun çalıştırılacak dosyası boş.");

        // Göreli yol kurulum dizinine göre; yalnızca ad verilmişse (ör. "powershell.exe")
        // ve kurulum dizininde yoksa PATH'te aranır.
        if (!Path.IsPathRooted(fileName))
        {
            var local = Path.GetFullPath(Path.Combine(installDirectory, fileName));
            if (File.Exists(local) || fileName.Contains(Path.DirectorySeparatorChar) || fileName.Contains('/'))
                fileName = local;
        }

        var display = string.IsNullOrWhiteSpace(arguments) ? fileName : $"{fileName} {arguments}";
        var timeout = TimeSpan.FromSeconds(Math.Clamp(command.TimeoutSeconds, 1, 3600));

        Process process;
        try
        {
            process = Process.Start(new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                WorkingDirectory = Directory.Exists(installDirectory) ? installDirectory : Environment.CurrentDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            }) ?? throw new InstallCommandException($"Komut başlatılamadı: {display}");
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            throw new InstallCommandException($"Komut başlatılamadı: {display}\r\n{ex.Message}", ex);
        }

        using (process)
        {
            if (!process.WaitForExit(timeout))
            {
                try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
                throw new InstallCommandException(
                    $"Komut {timeout.TotalSeconds:0} saniyede tamamlanmadı ve sonlandırıldı: {display}");
            }

            if (process.ExitCode != 0)
                throw new InstallCommandException($"Komut {process.ExitCode} koduyla başarısız oldu: {display}");
        }
    }

    private static string Expand(string? text, InstallManifest? manifest, string installDirectory)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        return manifest is null
            ? text.Replace(PathTokens.InstallDir, installDirectory, StringComparison.OrdinalIgnoreCase)
            : PathTokens.ExpandCommandText(text, manifest, installDirectory);
    }
}
