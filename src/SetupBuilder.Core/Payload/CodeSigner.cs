using System.Diagnostics;
using System.Text;

namespace SetupBuilder.Core.Payload;

/// <summary>Kod imzalama ayarları.</summary>
public sealed class CodeSigningOptions
{
    /// <summary>
    /// .pfx sertifika dosyası. Boşsa <see cref="CertificateThumbprint"/> ile Windows
    /// sertifika deposundan seçilir; ikisi de boşsa signtool uygun sertifikayı kendisi seçer (/a).
    /// </summary>
    public string? CertificatePath { get; init; }

    /// <summary>.pfx parolası. Proje dosyasına yazılmaz.</summary>
    public string? CertificatePassword { get; init; }

    /// <summary>Depodaki sertifikanın SHA-1 parmak izi (ör. donanım anahtarındaki EV sertifika).</summary>
    public string? CertificateThumbprint { get; init; }

    /// <summary>RFC 3161 zaman damgası sunucusu. Boşsa damga eklenmez (önerilmez).</summary>
    public string? TimestampUrl { get; init; } = DefaultTimestampUrl;

    /// <summary>İmza açıklaması (UAC penceresinde program adı olarak görünür).</summary>
    public string? Description { get; init; }

    /// <summary>signtool.exe yolu. Boşsa Windows SDK klasörlerinde ve PATH'te aranır.</summary>
    public string? SignToolPath { get; init; }

    public const string DefaultTimestampUrl = "http://timestamp.digicert.com";

    /// <summary>Parolanın okunacağı ortam değişkeni (betikler ve CI için).</summary>
    public const string PasswordEnvironmentVariable = "SETUPBUILDER_SIGN_PASSWORD";
}

/// <summary>
/// Üretilen exe dosyalarını Authenticode ile imzalar (Windows SDK'daki signtool.exe).
/// </summary>
/// <remarks>
/// İmzasız kurulum dosyaları internetten indirildiğinde SmartScreen "tanınmayan
/// uygulama" uyarısı verir; imzalı dosyada yayıncı adı görünür ve itibar sertifikaya
/// bağlanır. Payload eklendikten SONRA imzalanır: sertifika tablosu footer'ın arkasına
/// eklenir ve <see cref="PayloadPackage"/> bunu tanır.
/// </remarks>
public static class CodeSigner
{
    /// <summary>Dosyayı imzalar; başarısızlıkta signtool çıktısıyla birlikte hata fırlatır.</summary>
    /// <returns>signtool'un özet çıktısı.</returns>
    public static string Sign(string filePath, CodeSigningOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!File.Exists(filePath))
            throw new PayloadException($"İmzalanacak dosya bulunamadı: {filePath}");

        var signTool = LocateSignTool(options.SignToolPath)
            ?? throw new PayloadException(
                "signtool.exe bulunamadı. Windows SDK'yı kurun (\"Windows SDK Signing Tools\") " +
                "ya da Derleme sekmesinde signtool yolunu belirtin.");

        var args = new List<string> { "sign", "/fd", "SHA256" };

        if (!string.IsNullOrWhiteSpace(options.CertificatePath))
        {
            if (!File.Exists(options.CertificatePath))
                throw new PayloadException($"Sertifika dosyası bulunamadı: {options.CertificatePath}");
            args.AddRange(["/f", options.CertificatePath]);

            var password = string.IsNullOrEmpty(options.CertificatePassword)
                ? Environment.GetEnvironmentVariable(CodeSigningOptions.PasswordEnvironmentVariable)
                : options.CertificatePassword;
            if (!string.IsNullOrEmpty(password)) args.AddRange(["/p", password]);
        }
        else if (!string.IsNullOrWhiteSpace(options.CertificateThumbprint))
        {
            args.AddRange(["/sha1", options.CertificateThumbprint.Replace(" ", string.Empty)]);
        }
        else
        {
            args.Add("/a");
        }

        if (!string.IsNullOrWhiteSpace(options.TimestampUrl))
            args.AddRange(["/tr", options.TimestampUrl, "/td", "SHA256"]);

        if (!string.IsNullOrWhiteSpace(options.Description))
            args.AddRange(["/d", options.Description]);

        args.Add(filePath);

        var psi = new ProcessStartInfo(signTool)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var a in args) psi.ArgumentList.Add(a);

        using var proc = Process.Start(psi) ?? throw new PayloadException("signtool başlatılamadı.");
        var stdout = proc.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = proc.StandardError.ReadToEndAsync(cancellationToken);
        proc.WaitForExit();
        var output = (stdout.Result + Environment.NewLine + stderr.Result).Trim();

        if (proc.ExitCode != 0)
            throw new PayloadException($"İmzalama başarısız (signtool çıkış kodu {proc.ExitCode}):{Environment.NewLine}{output}");

        return output;
    }

    /// <summary>signtool.exe'yi bulur: verilen yol → Windows SDK (en yeni sürüm, x64) → PATH.</summary>
    public static string? LocateSignTool(string? explicitPath = null)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath))
            return File.Exists(explicitPath) ? Path.GetFullPath(explicitPath) : null;

        foreach (var root in new[]
                 {
                     Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                     Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
                 })
        {
            if (string.IsNullOrEmpty(root)) continue;
            var bin = Path.Combine(root, "Windows Kits", "10", "bin");
            if (!Directory.Exists(bin)) continue;

            var candidate = Directory.EnumerateDirectories(bin)
                .Select(d => (Dir: d, Ok: Version.TryParse(Path.GetFileName(d), out var v), Version: v))
                .Where(x => x.Ok)
                .OrderByDescending(x => x.Version)
                .Select(x => Path.Combine(x.Dir, "x64", "signtool.exe"))
                .FirstOrDefault(File.Exists);
            if (candidate is not null) return candidate;

            var flat = Path.Combine(bin, "x64", "signtool.exe");
            if (File.Exists(flat)) return flat;
        }

        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator))
        {
            try
            {
                var p = Path.Combine(dir.Trim(), "signtool.exe");
                if (File.Exists(p)) return p;
            }
            catch (ArgumentException) { }
        }

        return null;
    }
}
