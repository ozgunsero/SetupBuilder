using System.Text.Json;
using System.Text.RegularExpressions;
using SetupBuilder.Core.Manifest;

namespace SetupBuilder.Engine.Services;

/// <summary>Güncelleme kaynağında bulunan en son sürüm.</summary>
public sealed record UpdateInfo(
    string Version,
    string DownloadUrl,
    string FileName,
    string? Sha256,
    string? Notes,
    long Size);

/// <summary>
/// En son sürümü GitHub Releases ya da bir JSON akışından okur.
/// </summary>
public static class UpdateService
{
    /// <summary>Kaynaktaki en son sürümü döner (kurulu sürümle karşılaştırmayı çağıran yapar).</summary>
    /// <exception cref="InvalidOperationException">Kaynak okunamadı ya da uygun dosya yok.</exception>
    public static UpdateInfo GetLatest(UpdateOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!options.IsConfigured)
            throw new InvalidOperationException("Güncelleme kaynağı tanımlanmamış.");

        using var http = FileDownloader.CreateClient();
        http.Timeout = TimeSpan.FromSeconds(60);

        return !string.IsNullOrWhiteSpace(options.FeedUrl)
            ? FromFeed(http, options.FeedUrl!, cancellationToken)
            : FromGitHub(http, options.GitHubRepository!.Trim(), options.AssetPattern, cancellationToken);
    }

    // ------------------------------------------------------------------
    // JSON akışı: { "version", "url", "sha256", "notes" }
    // ------------------------------------------------------------------
    private static UpdateInfo FromFeed(HttpClient http, string feedUrl, CancellationToken ct)
    {
        RequireHttps(feedUrl);
        var json = GetString(http, feedUrl, null, ct);

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var version = Str(root, "version") ?? throw new InvalidOperationException("Güncelleme akışında \"version\" yok.");
        var url = Str(root, "url") ?? throw new InvalidOperationException("Güncelleme akışında \"url\" yok.");
        RequireHttps(url);

        var fileName = Uri.UnescapeDataString(Path.GetFileName(new Uri(url).LocalPath));
        if (string.IsNullOrWhiteSpace(fileName)) fileName = "Setup.exe";

        return new UpdateInfo(ProductVersion.Normalize(version), url, fileName,
            NormalizeSha(Str(root, "sha256")), Str(root, "notes"),
            root.TryGetProperty("size", out var s) && s.TryGetInt64(out var size) ? size : 0);
    }

    // ------------------------------------------------------------------
    // GitHub: /repos/{owner}/{repo}/releases/latest
    // ------------------------------------------------------------------
    private static UpdateInfo FromGitHub(HttpClient http, string repository, string? assetPattern, CancellationToken ct)
    {
        var api = $"https://api.github.com/repos/{repository}/releases/latest";
        var json = GetString(http, api, "application/vnd.github+json", ct);

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var tag = Str(root, "tag_name") ?? throw new InvalidOperationException("GitHub sürümünde etiket yok.");
        var notes = Str(root, "body");

        var assets = root.TryGetProperty("assets", out var a) && a.ValueKind == JsonValueKind.Array
            ? a.EnumerateArray().ToList()
            : [];

        var pattern = string.IsNullOrWhiteSpace(assetPattern) ? "*Setup*.exe" : assetPattern.Trim();
        var regex = WildcardToRegex(pattern);

        // Web ve taşınabilir paketler, kalıp açıkça istemedikçe güncelleme için seçilmez.
        bool Excluded(string name) =>
            (name.Contains("-Web", StringComparison.OrdinalIgnoreCase) && !pattern.Contains("Web", StringComparison.OrdinalIgnoreCase)) ||
            (name.Contains("Portable", StringComparison.OrdinalIgnoreCase) && !pattern.Contains("Portable", StringComparison.OrdinalIgnoreCase));

        var asset = assets
            .Select(x => (Element: x, Name: Str(x, "name") ?? string.Empty))
            .Where(x => regex.IsMatch(x.Name) && !Excluded(x.Name))
            .Select(x => x.Element)
            .DefaultIfEmpty().First();
        if (asset.ValueKind != JsonValueKind.Object) throw new InvalidOperationException(
                $"\"{tag}\" sürümünde \"{pattern}\" kalıbına uyan bir kurulum dosyası bulunamadı.");

        var name = Str(asset, "name")!;
        var url = Str(asset, "browser_download_url")
                  ?? throw new InvalidOperationException("GitHub dosya adresi okunamadı.");
        var size = asset.TryGetProperty("size", out var sz) && sz.TryGetInt64(out var n) ? n : 0;

        // GitHub her dosya için "sha256:..." özeti verir; yoksa SHA256SUMS dosyasına bak.
        var sha = Str(asset, "digest") is { } digest && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)
            ? NormalizeSha(digest["sha256:".Length..])
            : null;

        if (sha is null)
        {
            var sums = assets.FirstOrDefault(x => (Str(x, "name") ?? string.Empty)
                .StartsWith("SHA256SUMS", StringComparison.OrdinalIgnoreCase));
            if (sums.ValueKind == JsonValueKind.Object && Str(sums, "browser_download_url") is { } sumsUrl)
            {
                try { sha = FindInSums(GetString(http, sumsUrl, null, ct), name); }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { }
            }
        }

        return new UpdateInfo(ProductVersion.Normalize(tag), url, name, sha, notes, size);
    }

    /// <summary>"özet  dosya" satırlarından dosyanın özetini bulur.</summary>
    internal static string? FindInSums(string sums, string fileName)
    {
        foreach (var raw in sums.Split('\n'))
        {
            var line = raw.Trim();
            var space = line.IndexOfAny([' ', '\t']);
            if (space <= 0) continue;
            var file = line[(space + 1)..].Trim().TrimStart('*');
            if (string.Equals(file, fileName, StringComparison.OrdinalIgnoreCase))
                return NormalizeSha(line[..space]);
        }
        return null;
    }

    private static string GetString(HttpClient http, string url, string? accept, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (accept is not null) request.Headers.Accept.ParseAdd(accept);
        using var response = http.Send(request, ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"{url} → HTTP {(int)response.StatusCode} {response.ReasonPhrase}");
        using var reader = new StreamReader(response.Content.ReadAsStream(ct));
        return reader.ReadToEnd();
    }

    private static string? Str(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;

    private static string? NormalizeSha(string? text)
    {
        var s = text?.Trim();
        return s is { Length: 64 } && s.All(Uri.IsHexDigit) ? s.ToUpperInvariant() : null;
    }

    private static void RequireHttps(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException($"Güncelleme adresi https olmalıdır: {url}");
    }

    private static Regex WildcardToRegex(string pattern) => new(
        "^" + Regex.Escape(pattern).Replace("\\*", ".*").Replace("\\?", ".") + "$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
