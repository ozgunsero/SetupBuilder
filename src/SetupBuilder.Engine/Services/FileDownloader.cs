using System.Security.Cryptography;

namespace SetupBuilder.Engine.Services;

/// <summary>
/// https üzerinden dosya indirir: ilerleme bildirir, kısa kesintilerde yeniden
/// dener, isteğe bağlı SHA-256 doğrular. Ön koşullar, web kurulum paketi ve
/// güncelleyici aynı kodu kullanır.
/// </summary>
public static class FileDownloader
{
    public const string UserAgent = "SetupBuilder-InstallerEngine/1.2";

    /// <summary>İlerleme bildirimi: indirilen bayt, toplam bayt (bilinmiyorsa 0), hazır metin.</summary>
    public delegate void ProgressCallback(long done, long total, string text);

    /// <summary>
    /// Dosyayı <paramref name="folder"/> içine indirir ve tam yolunu döner.
    /// </summary>
    /// <param name="label">İletilerde görünen ad (ör. ".NET Desktop Runtime 10").</param>
    /// <param name="fallbackFileName">Adres bir dosya adı içermiyorsa kullanılacak ad.</param>
    /// <param name="expectedSha256">Onaltılık SHA-256; boşsa doğrulama yapılmaz.</param>
    /// <exception cref="InvalidOperationException">Adres geçersiz, indirme başarısız ya da özet uyuşmuyor.</exception>
    public static string Download(
        string? url, string folder, string label, string fallbackFileName,
        string? expectedSha256, ProgressCallback? onProgress, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException($"{label}: indirme adresi geçersiz ya da https değil: {url}");

        Directory.CreateDirectory(folder);

        using var http = CreateClient();

        // Bağlantı kurulamazsa birkaç kez daha dene: kısa kesintiler kurulumu bozmasın.
        const int attempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return DownloadOnce(http, uri, folder, label, fallbackFileName, expectedSha256, onProgress, cancellationToken);
            }
            catch (Exception ex) when (attempt < attempts && ex is HttpRequestException or IOException or TaskCanceledException
                                       && !cancellationToken.IsCancellationRequested)
            {
                onProgress?.Invoke(0, 0, $"{label}: bağlantı hatası, yeniden deneniyor ({attempt + 1}/{attempts})...");
                Thread.Sleep(TimeSpan.FromSeconds(2 * attempt));
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or TaskCanceledException
                                       && !cancellationToken.IsCancellationRequested)
            {
                throw new InvalidOperationException(
                    $"{label} indirilemedi. İnternet bağlantınızı denetleyip yeniden deneyin.\n\n{ex.Message}", ex);
            }
        }
    }

    /// <summary>Gövde için süre sınırı olmayan, tanıtıcı başlıklı bir HttpClient.</summary>
    public static HttpClient CreateClient()
    {
        var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        http.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        return http;
    }

    private static string DownloadOnce(
        HttpClient http, Uri uri, string folder, string label, string fallbackFileName, string? expectedSha256,
        ProgressCallback? onProgress, CancellationToken cancellationToken)
    {
        // Bağlantı kurma ve başlıklar için makul bir süre; gövde için süre sınırı yok
        // (yavaş bağlantıda büyük bir dosya dakikalar sürebilir).
        using var headerCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        headerCts.CancelAfter(TimeSpan.FromSeconds(60));

        using var response = http.Send(new HttpRequestMessage(HttpMethod.Get, uri),
            HttpCompletionOption.ResponseHeadersRead, headerCts.Token);
        response.EnsureSuccessStatusCode();

        // Yönlendirme sonrası gerçek dosya adı (aka.ms → ...-10.0.16-win-x64.exe).
        var finalUri = response.RequestMessage?.RequestUri ?? uri;
        // Sunucu adı Content-Disposition ile veriyorsa onu kullan (ör. GitHub/Adoptium
        // blob adresleri uzantısız bir kimlikle biter).
        var disposition = response.Content.Headers.ContentDisposition;
        var fileName = (disposition?.FileNameStar ?? disposition?.FileName)?.Trim('"', ' ');
        if (string.IsNullOrWhiteSpace(fileName))
            fileName = Uri.UnescapeDataString(Path.GetFileName(finalUri.LocalPath));
        if (string.IsNullOrWhiteSpace(fileName) || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            !Path.HasExtension(fileName))
            fileName = fallbackFileName;

        var target = Path.Combine(folder, fileName);
        var total = response.Content.Headers.ContentLength ?? 0;

        using (var source = response.Content.ReadAsStream(cancellationToken))
        using (var output = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None, 81920))
        {
            var buffer = new byte[81920];
            long done = 0;
            var lastReport = Environment.TickCount64 - 1000;
            int read;
            while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                output.Write(buffer, 0, read);
                done += read;

                if (Environment.TickCount64 - lastReport >= 200)
                {
                    lastReport = Environment.TickCount64;
                    var sizeText = total > 0 ? $"{done / 1048576d:0.0} / {total / 1048576d:0.0} MB" : $"{done / 1048576d:0.0} MB";
                    onProgress?.Invoke(done, total, $"{label} indiriliyor... {sizeText}");
                }
            }

            if (total > 0 && done != total)
                throw new IOException($"İndirme yarım kaldı ({done}/{total} bayt).");
            onProgress?.Invoke(done, total > 0 ? total : done, $"{label} indirildi.");
        }

        if (!string.IsNullOrWhiteSpace(expectedSha256))
        {
            string actual;
            using (var stream = File.OpenRead(target))
                actual = Convert.ToHexString(SHA256.HashData(stream));

            if (!actual.Equals(expectedSha256.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                TryDelete(target);
                throw new InvalidOperationException($"{label}: indirilen dosyanın SHA-256 özeti beklenenle eşleşmiyor.");
            }
        }

        return target;
    }

    /// <summary>İndirilen dosyayı ve (boşaldıysa) geçici klasörünü siler.</summary>
    public static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
            var dir = Path.GetDirectoryName(path);
            if (dir is not null && Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any())
                Directory.Delete(dir);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
