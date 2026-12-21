using System.IO.Compression;
using System.Security.Cryptography;
using SetupBuilder.Core.Json;
using SetupBuilder.Core.Manifest;

namespace SetupBuilder.Core.Payload;

/// <summary>Dosya çıkarma işleminin sonucu (kaldırma envanteri bunun üzerine kurulur).</summary>
/// <param name="Files">Oluşturulan dosyaların mutlak yolları.</param>
/// <param name="Directories">Oluşturulan klasörlerin mutlak yolları (en derinden köke doğru sıralı).</param>
/// <param name="TotalBytes">Diske yazılan toplam bayt.</param>
public sealed record ExtractionResult(
    IReadOnlyList<string> Files,
    IReadOnlyList<string> Directories,
    long TotalBytes);

/// <summary>
/// Setup.exe'nin sonuna eklenmiş payload'ı okur: manifest'i çözer ve dosyaları çıkarır.
/// </summary>
/// <remarks>
/// Installer Engine'in ana giriş noktasıdır. Kullanım:
/// <code>
/// using var package = PayloadPackage.OpenSelf();
/// var manifest = package.Manifest;
/// var result = package.ExtractFiles(targetDir, progress, ct);
/// </code>
/// </remarks>
public sealed class PayloadPackage : IDisposable
{
    private readonly FileStream _hostStream;
    private readonly ZipArchive _archive;
    private readonly string? _tempDecompressedPath;
    private bool _disposed;

    /// <summary>Payload etiketinden okunan üstveri.</summary>
    public PayloadFooter Footer { get; }

    /// <summary>Arşivin kökündeki manifest.json'dan çözülen kurulum tanımı.</summary>
    public InstallManifest Manifest { get; }

    private PayloadPackage(FileStream hostStream, ZipArchive archive,
                           PayloadFooter footer, InstallManifest manifest,
                           string? tempDecompressedPath)
    {
        _hostStream = hostStream;
        _archive = archive;
        _tempDecompressedPath = tempDecompressedPath;
        Footer = footer;
        Manifest = manifest;
    }

    /// <summary>Çalışmakta olan sürecin kendi exe dosyasındaki payload'ı açar.</summary>
    public static PayloadPackage OpenSelf(bool verifyIntegrity = true)
    {
        var path = Environment.ProcessPath
                   ?? throw new PayloadException("Çalışan sürecin dosya yolu belirlenemedi.");
        return Open(path, verifyIntegrity);
    }

    /// <summary>Belirtilen Setup.exe içindeki payload'ı açar.</summary>
    /// <param name="hostExePath">Payload eklenmiş exe dosyası.</param>
    /// <param name="verifyIntegrity">SHA-256 doğrulaması yapılsın mı (büyük paketlerde maliyetli).</param>
    /// <exception cref="PayloadException">Payload yok, bozuk veya şema desteklenmiyor.</exception>
    public static PayloadPackage Open(string hostExePath, bool verifyIntegrity = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hostExePath);

        FileStream? host = null;
        string? tempPath = null;
        try
        {
            host = new FileStream(hostExePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

            // --- 1) Footer'ı oku -------------------------------------------------
            if (host.Length < PayloadFooter.Size)
                throw new PayloadException("Dosya, payload etiketi içeremeyecek kadar küçük.");

            if (!TryReadFooter(host, out var footer, out var footerPosition))
                throw new PayloadException(
                    "Bu dosyada geçerli bir kurulum paketi bulunamadı. " +
                    "Setup.exe eksik indirilmiş veya bozulmuş olabilir.");

            var payloadEnd = footer.PayloadOffset + footer.PayloadLength;
            if (payloadEnd > footerPosition)
                throw new PayloadException("Payload etiketi dosya boyutuyla tutarsız; paket bozuk.");

            // --- 2) Bütünlük doğrulaması ----------------------------------------
            if (verifyIntegrity)
            {
                var actual = PayloadFooter.ComputeSha256(host, footer.PayloadOffset, footer.PayloadLength);
                if (!CryptographicOperations.FixedTimeEquals(actual, footer.Sha256))
                    throw new PayloadException(
                        "Kurulum paketinin bütünlük doğrulaması başarısız. Dosya bozulmuş olabilir; " +
                        "lütfen yeniden indirin.");
            }

            // --- 3) Arşivi seekable bir akış olarak elde et ----------------------
            Stream archiveStream;
            if (footer.Compression == CompressionMethod.Brotli)
            {
                // Brotli akışı konumlanamaz; ZipArchive ise konumlanabilir akış ister.
                // Bu yüzden geçici dosyaya açıyoruz. (Deflate yolunda bu maliyet yoktur.)
                tempPath = Path.Combine(Path.GetTempPath(), $"sbx_{Guid.NewGuid():N}.zip");
                using (var window = new SubStream(host, footer.PayloadOffset, footer.PayloadLength))
                using (var brotli = new BrotliStream(window, CompressionMode.Decompress))
                using (var temp = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    brotli.CopyTo(temp);

                archiveStream = new FileStream(tempPath, FileMode.Open, FileAccess.Read,
                                               FileShare.Read, 4096, FileOptions.DeleteOnClose);
            }
            else
            {
                archiveStream = new SubStream(host, footer.PayloadOffset, footer.PayloadLength);
            }

            var archive = new ZipArchive(archiveStream, ZipArchiveMode.Read, leaveOpen: false);

            // --- 4) manifest.json'ı çöz -----------------------------------------
            var manifestEntry = archive.GetEntry(ManifestConstants.ManifestEntryName)
                ?? throw new PayloadException("Pakette manifest.json bulunamadı.");

            InstallManifest manifest;
            using (var ms = manifestEntry.Open())
                manifest = ManifestSerializer.Deserialize(ms);

            if (manifest.SchemaVersion > ManifestConstants.CurrentSchemaVersion)
                throw new PayloadException(
                    $"Bu kurulum paketi daha yeni bir sürümle üretilmiş (şema {manifest.SchemaVersion}). " +
                    "Güncel bir kurulum dosyası edinin.");

            return new PayloadPackage(host, archive, footer, manifest, tempPath);
        }
        catch (PayloadException)
        {
            host?.Dispose();
            TryDeleteTemp(tempPath);
            throw;
        }
        catch (Exception ex)
        {
            host?.Dispose();
            TryDeleteTemp(tempPath);
            throw new PayloadException("Kurulum paketi açılamadı: " + ex.Message, ex);
        }
    }

    /// <summary>
    /// Footer'ı bulur. İmzasız pakette son 64 bayttır; Authenticode ile imzalanmış
    /// pakette sertifika tablosundan hemen önce, signtool'un 8 bayt hizalaması için
    /// eklediği 0-7 baytlık dolgunun öncesindedir.
    /// </summary>
    public static bool TryReadFooter(Stream host, out PayloadFooter footer, out long footerPosition)
    {
        footer = default;
        footerPosition = 0;

        var end = PeSecurityDirectory.LogicalEnd(host);
        var maxPadding = end == host.Length ? 0 : 7;
        var buffer = new byte[PayloadFooter.Size];

        for (var padding = 0; padding <= maxPadding; padding++)
        {
            var position = end - padding - PayloadFooter.Size;
            if (position < 0) break;

            host.Seek(position, SeekOrigin.Begin);
            host.ReadExactly(buffer);
            if (PayloadFooter.TryRead(buffer, out footer))
            {
                footerPosition = position;
                return true;
            }
        }

        return false;
    }

    /// <summary>Açılamayan paketin Brotli geçici dosyasını %TEMP%'te bırakmaz.</summary>
    private static void TryDeleteTemp(string? path)
    {
        if (path is null) return;
        try { if (File.Exists(path)) File.Delete(path); }
        catch { /* DeleteOnClose akışı hâlâ açıksa kapanınca silinir */ }
    }

    /// <summary>"assets/" altındaki bir dosyayı okumak için akış açar. Yoksa null döner.</summary>
    public Stream? OpenAsset(string? assetName)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (string.IsNullOrWhiteSpace(assetName)) return null;
        return _archive.GetEntry(ManifestConstants.AssetsPrefix + assetName)?.Open();
    }

    /// <summary>"files/" altındaki tüm dosyaları hedef dizine çıkarır.</summary>
    /// <param name="targetDirectory">Kurulum dizini (yoksa oluşturulur).</param>
    /// <returns>Kaldırma envanteri için oluşturulan dosya ve klasör listesi.</returns>
    public ExtractionResult ExtractFiles(
        string targetDirectory,
        IProgress<PayloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetDirectory);

        var root = Path.GetFullPath(targetDirectory);
        Directory.CreateDirectory(root);

        var entries = _archive.Entries
            .Where(e => e.FullName.StartsWith(ManifestConstants.FilesPrefix, StringComparison.Ordinal))
            .Where(e => !e.FullName.EndsWith('/'))   // klasör girdilerini atla
            .ToList();

        var total = entries.Sum(e => e.Length);
        long done = 0;

        var createdFiles = new List<string>(entries.Count);
        var createdDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var relative = entry.FullName[ManifestConstants.FilesPrefix.Length..]
                                .Replace('/', Path.DirectorySeparatorChar);

            var destination = Path.GetFullPath(Path.Combine(root, relative));

            // ZIP-slip koruması: arşivdeki "..\..\windows\system32\x.dll" gibi
            // yollar hedef dizinin dışına yazamamalı.
            if (!destination.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(destination, root, StringComparison.OrdinalIgnoreCase))
                throw new PayloadException($"Paket, kurulum dizininin dışına yazmaya çalışıyor: {entry.FullName}");

            var dir = Path.GetDirectoryName(destination)!;
            if (createdDirs.Add(dir)) Directory.CreateDirectory(dir);

            progress?.Report(new(PayloadPhase.Extracting, relative, done, total));

            using (var src = entry.Open())
            using (var dst = OpenForOverwrite(destination, createdFiles))
                src.CopyTo(dst);

            // Orijinal zaman damgasını koru (yedekleme/karşılaştırma araçları için yararlı).
            try { File.SetLastWriteTime(destination, entry.LastWriteTime.LocalDateTime); }
            catch (IOException) { /* kritik değil */ }

            createdFiles.Add(destination);
            done += entry.Length;
        }

        progress?.Report(new(PayloadPhase.Completed, null, done, total));

        // Kaldırma sırasında klasörler en derinden başlayarak silinmeli.
        var orderedDirs = createdDirs
            .Where(d => !string.Equals(d, root, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(d => d.Length)
            .ToList();

        return new ExtractionResult(createdFiles, orderedDirs, done);
    }

    /// <summary>Yeniden adlandırılarak kenara alınan kilitli dosyaların ek soneki.</summary>
    public const string MovedAsideMarker = ".sbold-";

    /// <summary>
    /// Hedef dosyayı yazmak için açar. Dosya kullanımdaysa (ör. Explorer'ın yüklediği
    /// bir kabuk eklentisi DLL'i) üzerine yazılamaz, ama yeniden adlandırılabilir:
    /// eski dosya <c>ad.sbold-&lt;zaman&gt;</c> olarak kenara alınır ve yenisi yazılır.
    /// Kenara alınan dosya envantere eklenir; kaldırıcı onu da siler.
    /// </summary>
    private static FileStream OpenForOverwrite(string destination, List<string> createdFiles)
    {
        try
        {
            return new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None);
        }
        catch (IOException) when (File.Exists(destination))
        {
            var aside = destination + MovedAsideMarker + DateTime.UtcNow.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture);
            File.Move(destination, aside);   // başarısız olursa özgün hata yerine bu yükselir
            createdFiles.Add(aside);
            return new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _archive.Dispose();   // içteki akışı da kapatır (Brotli temp dosyası DeleteOnClose ile silinir)
        _hostStream.Dispose();

        // DeleteOnClose çalışmadıysa son bir deneme.
        if (_tempDecompressedPath is not null)
        {
            try { if (File.Exists(_tempDecompressedPath)) File.Delete(_tempDecompressedPath); }
            catch { /* yok sayılır */ }
        }
    }
}
