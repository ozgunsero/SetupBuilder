using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using SetupBuilder.Core.Json;
using SetupBuilder.Core.Manifest;

namespace SetupBuilder.Core.Payload;

/// <summary>
/// Kaynak klasörü + manifest'i tek bir arşive paketler ve bu arşivi
/// InstallerEngine.exe şablonunun sonuna ekleyerek nihai Setup.exe'yi üretir.
/// </summary>
/// <remarks>
/// Yalnızca Builder App tarafından kullanılır; Engine bu sınıfa ihtiyaç duymaz.
/// </remarks>
public static class PayloadWriter
{
    /// <summary>ZIP'in kabul ettiği en erken tarih. Daha eski damgalar bu değere kırpılır.</summary>
    private static readonly DateTime ZipMinDate = new(1980, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Paketi üretir.
    /// </summary>
    /// <exception cref="PayloadException">Girdi doğrulaması veya G/Ç hatası.</exception>
    public static PayloadBuildResult Build(
        PayloadBuildRequest request,
        IProgress<PayloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // ---------------------------------------------------------------
        // 1) Girdi doğrulaması
        // ---------------------------------------------------------------
        if (!request.MetadataOnly && !Directory.Exists(request.SourceDirectory))
            throw new PayloadException($"Kaynak klasör bulunamadı: {request.SourceDirectory}");
        if (request.MetadataOnly && !request.Manifest.Payload.IsWebInstaller)
            throw new PayloadException("Dosyasız paket yalnızca web kurulum paketi için üretilebilir.");
        if (!File.Exists(request.EngineTemplatePath))
            throw new PayloadException($"InstallerEngine.exe şablonu bulunamadı: {request.EngineTemplatePath}");

        // Çıktı şablonun kendisi olursa FileMode.Create şablonu okunmadan önce sıfırlar.
        var outputFull = Path.GetFullPath(request.OutputSetupPath);
        if (string.Equals(outputFull, Path.GetFullPath(request.EngineTemplatePath), StringComparison.OrdinalIgnoreCase))
            throw new PayloadException("Çıktı dosyası, InstallerEngine.exe şablonuyla aynı olamaz.");

        var manifestIssues = ManifestValidator.Validate(request.Manifest);
        if (manifestIssues.Count > 0)
            throw new PayloadException("Manifest geçersiz:" + Environment.NewLine +
                                       string.Join(Environment.NewLine, manifestIssues));

        // ---------------------------------------------------------------
        // 2) Kaynak klasörü tara
        // ---------------------------------------------------------------
        progress?.Report(new(PayloadPhase.Scanning, null, 0, 0));

        var files = new List<(string FullPath, string RelativePath, long Length)>();
        long uncompressedTotal = 0;
        var manifest = request.Manifest;

        if (request.MetadataOnly)
        {
            // Web paketi: dosya yok; istatistikler tam paketten gelir.
            manifest.BuiltAtUtc = DateTimeOffset.UtcNow;
            manifest.BuilderVersion = ManifestConstants.BuilderVersion;
            uncompressedTotal = manifest.Payload.UncompressedBytes;
        }
        else
        {
        var sourceRoot = Path.GetFullPath(request.SourceDirectory);
        var excludes = CompileExcludes(request.ExcludePatterns);

        foreach (var full in Directory.EnumerateFiles(sourceRoot, "*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Çıktı kaynak klasörün içindeyse önceki derlemenin Setup.exe'si pakete girmesin.
            if (string.Equals(full, outputFull, StringComparison.OrdinalIgnoreCase)) continue;

            var relative = Path.GetRelativePath(sourceRoot, full);
            if (excludes.Any(rx => rx.IsMatch(relative))) continue;

            var length = new FileInfo(full).Length;
            files.Add((full, relative, length));
            uncompressedTotal += length;
        }

        if (files.Count == 0)
            throw new PayloadException("Kaynak klasörde paketlenecek dosya yok.");

        // Ana çalıştırılabilir dosya gerçekten pakette mi?
        var mainRelative = request.Manifest.Install.MainExecutable
            .Replace('/', Path.DirectorySeparatorChar);
        if (!files.Any(f => string.Equals(f.RelativePath, mainRelative, StringComparison.OrdinalIgnoreCase)))
            throw new PayloadException(
                $"Ana çalıştırılabilir dosya kaynak klasörde bulunamadı: {request.Manifest.Install.MainExecutable}");

        // ---------------------------------------------------------------
        // 3) Manifest istatistiklerini doldur
        // ---------------------------------------------------------------
        manifest.Payload.FileCount = files.Count;
        manifest.Payload.UncompressedBytes = uncompressedTotal;
        manifest.BuiltAtUtc = DateTimeOffset.UtcNow;
        manifest.BuilderVersion = ManifestConstants.BuilderVersion;

        // Disk alanı belirtilmemişse, açılmış boyut + %10 pay ile tahmin et.
        if (manifest.Install.RequiredDiskBytes <= 0)
            manifest.Install.RequiredDiskBytes = (long)(uncompressedTotal * 1.10) + (5L * 1024 * 1024);
        }

        // ---------------------------------------------------------------
        // 4) Arşivi geçici dosyaya kur
        // ---------------------------------------------------------------
        var compression = manifest.Payload.Compression;
        var tempZip = Path.Combine(Path.GetTempPath(), $"sb_{Guid.NewGuid():N}.zip");
        var tempArchive = tempZip; // Brotli seçiliyse ikinci bir dosyaya sıkıştırılacak

        try
        {
            // Brotli modunda ZIP girdileri STORED yazılır; asıl kazanç, arşivin tamamının
            // tek blok halinde sıkıştırılmasından gelir (dosyalar arası tekrar paylaşılır).
            var entryLevel = compression == CompressionMethod.Brotli
                ? CompressionLevel.NoCompression
                : CompressionLevel.SmallestSize;

            WriteZip(tempZip, manifest, files, request.Assets, entryLevel, progress, cancellationToken);

            if (compression == CompressionMethod.Brotli)
            {
                tempArchive = Path.Combine(Path.GetTempPath(), $"sb_{Guid.NewGuid():N}.br");
                CompressBrotli(tempZip, tempArchive, progress, cancellationToken);
            }

            // -----------------------------------------------------------
            // 5) SHA-256 hesapla
            // -----------------------------------------------------------
            progress?.Report(new(PayloadPhase.Verifying, null, 0, 0));
            byte[] hash;
            using (var archiveStream = File.OpenRead(tempArchive))
                hash = SHA256.HashData(archiveStream);

            // -----------------------------------------------------------
            // 6) Engine + arşiv + footer -> Setup.exe
            // -----------------------------------------------------------
            var archiveLength = new FileInfo(tempArchive).Length;
            var outputDir = Path.GetDirectoryName(Path.GetFullPath(request.OutputSetupPath));
            if (!string.IsNullOrEmpty(outputDir)) Directory.CreateDirectory(outputDir);

            long payloadOffset;
            long totalBytes;
            string? iconMessage = null;

            progress?.Report(new(PayloadPhase.Appending, Path.GetFileName(request.OutputSetupPath), 0, archiveLength));

            // Simge yamasi kaynak bolumunu OKUMAYI da gerektirdigi icin akis
            // ReadWrite acilir. Yalnizca yazma modunda IconResourcePatcher calisamaz.
            using (var output = new FileStream(request.OutputSetupPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
            {
                // 6a) Engine şablonunu olduğu gibi kopyala
                using (var template = File.OpenRead(request.EngineTemplatePath))
                    template.CopyTo(output);

                // 6a-2) Pakete özel simge istendiyse, şablonun simge karelerini
                //       YERİNDE değiştir. Dosya boyutu değişmediği için bir sonraki
                //       adımda hesaplanacak payload ofseti bundan etkilenmez.
                if (request.SetupIconRasterizer is { } rasterizer)
                    iconMessage = PatchIcon(output, rasterizer);

                payloadOffset = output.Position;

                // 6b) Arşivi ekle
                using (var archiveStream = File.OpenRead(tempArchive))
                    CopyWithProgress(archiveStream, output, archiveLength,
                                     PayloadPhase.Appending, null, progress, cancellationToken);

                // 6c) Footer'ı yaz
                var footer = new PayloadFooter(payloadOffset, archiveLength, hash, compression);
                Span<byte> footerBytes = stackalloc byte[PayloadFooter.Size];
                footer.WriteTo(footerBytes);
                output.Write(footerBytes);

                totalBytes = output.Position;
            }

            progress?.Report(new(PayloadPhase.Completed, null, archiveLength, archiveLength));

            return new PayloadBuildResult
            {
                SetupPath = Path.GetFullPath(request.OutputSetupPath),
                FileCount = files.Count,
                UncompressedBytes = uncompressedTotal,
                CompressedBytes = archiveLength,
                TotalSetupBytes = totalBytes,
                Sha256Hex = Convert.ToHexString(hash),
                IconMessage = iconMessage
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new PayloadException("Paket yazılırken dosya hatası oluştu: " + ex.Message, ex);
        }
        finally
        {
            TryDelete(tempZip);
            if (!string.Equals(tempArchive, tempZip, StringComparison.Ordinal)) TryDelete(tempArchive);
        }
    }

    // ===================================================================
    // Yardımcılar
    // ===================================================================

    /// <summary>
    /// Kopyalanmış şablonun simgesini değiştirir. Simge, paketin çalışmasını
    /// etkilemeyen bir süstür; bu yüzden hata paket üretimini durdurmaz,
    /// yalnızca kullanıcıya bildirilir.
    /// </summary>
    private static string? PatchIcon(FileStream output, IconResourcePatcher.Rasterizer rasterizer)
    {
        // Yama akışın konumunu oynatır; çağıran taraf tam olarak şablonun
        // bittiği yerde kaldığını varsaydığı için konumu geri koyuyoruz.
        var kaydedilenKonum = output.Position;

        try
        {
            return IconResourcePatcher.Patch(output, rasterizer).Message;
        }
        catch (Exception ex) when (ex is PayloadException or IOException or NotSupportedException)
        {
            return "Simge uygulanamadı: " + ex.Message;
        }
        finally
        {
            output.Position = kaydedilenKonum;
        }
    }

    /// <summary>manifest.json + files/ + assets/ içeriğini ZIP olarak yazar.</summary>
    private static void WriteZip(
        string zipPath,
        InstallManifest manifest,
        List<(string FullPath, string RelativePath, long Length)> files,
        IReadOnlyList<PayloadAsset> assets,
        CompressionLevel level,
        IProgress<PayloadProgress>? progress,
        CancellationToken ct)
    {
        var total = files.Sum(f => f.Length);
        long done = 0;

        using var zipStream = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None);
        using var zip = new ZipArchive(zipStream, ZipArchiveMode.Create);

        // --- manifest.json (her zaman ilk girdi: Engine onu hızlıca bulsun) ---
        var manifestEntry = zip.CreateEntry(ManifestConstants.ManifestEntryName, CompressionLevel.SmallestSize);
        using (var writer = new StreamWriter(manifestEntry.Open(), new UTF8Encoding(false)))
            writer.Write(ManifestSerializer.Serialize(manifest));

        // --- assets/ ---
        // Aynı ad iki kez yazılırsa Engine yalnızca ilkini görür. Aynı dosya iki
        // yerde kullanıldıysa (ör. üst şerit ve arka plan) bir kez yazmak yeterli;
        // farklı dosyalar aynı adı taşıyorsa sessizce yanlış görsel gösterilmesin.
        var writtenAssets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var asset in assets)
        {
            ct.ThrowIfCancellationRequested();
            if (!File.Exists(asset.SourcePath))
                throw new PayloadException($"Ek dosya bulunamadı: {asset.SourcePath}");

            var sourceFull = Path.GetFullPath(asset.SourcePath);
            if (writtenAssets.TryGetValue(asset.AssetName, out var previous))
            {
                if (string.Equals(previous, sourceFull, StringComparison.OrdinalIgnoreCase)) continue;
                throw new PayloadException(
                    $"Aynı adı taşıyan iki farklı ek dosya var: \"{asset.AssetName}\"" + Environment.NewLine +
                    $"  {previous}" + Environment.NewLine + $"  {sourceFull}" + Environment.NewLine +
                    "Dosyalardan birini yeniden adlandırın.");
            }
            writtenAssets.Add(asset.AssetName, sourceFull);

            var entry = zip.CreateEntry(ManifestConstants.AssetsPrefix + asset.AssetName, CompressionLevel.SmallestSize);
            using var src = File.OpenRead(asset.SourcePath);
            using var dst = entry.Open();
            src.CopyTo(dst);
        }

        // --- files/ ---
        foreach (var (fullPath, relativePath, length) in files)
        {
            ct.ThrowIfCancellationRequested();
            progress?.Report(new(PayloadPhase.Compressing, relativePath, done, total));

            var entryName = ManifestConstants.FilesPrefix + relativePath.Replace(Path.DirectorySeparatorChar, '/');
            var entry = zip.CreateEntry(entryName, level);

            // ZIP zaman damgası 1980 öncesini kabul etmez.
            var lastWrite = File.GetLastWriteTimeUtc(fullPath);
            entry.LastWriteTime = lastWrite < ZipMinDate ? ZipMinDate : lastWrite;

            using (var src = File.OpenRead(fullPath))
            using (var dst = entry.Open())
                src.CopyTo(dst);

            done += length;
        }

        progress?.Report(new(PayloadPhase.Compressing, null, done, total));
    }

    /// <summary>Hazır ZIP dosyasının tamamını Brotli ile tek blok halinde sıkıştırır.</summary>
    private static void CompressBrotli(string sourcePath, string targetPath,
                                       IProgress<PayloadProgress>? progress, CancellationToken ct)
    {
        var total = new FileInfo(sourcePath).Length;

        using var src = File.OpenRead(sourcePath);
        using var target = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None);
        // SmallestSize = Brotli kalite 11. Belirgin şekilde yavaştır ama çıktı en küçüktür;
        // kurulum paketi bir kez üretilip binlerce kez indirileceği için doğru denge budur.
        using var brotli = new BrotliStream(target, CompressionLevel.SmallestSize, leaveOpen: true);

        CopyWithProgress(src, brotli, total, PayloadPhase.Compressing, "Brotli", progress, ct);
    }

    /// <summary>İlerleme bildirerek akış kopyalar.</summary>
    private static void CopyWithProgress(Stream source, Stream destination, long total,
                                         PayloadPhase phase, string? item,
                                         IProgress<PayloadProgress>? progress, CancellationToken ct)
    {
        var buffer = new byte[1024 * 256];
        long done = 0;
        int read;
        var lastReport = 0L;

        while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
        {
            ct.ThrowIfCancellationRequested();
            destination.Write(buffer, 0, read);
            done += read;

            // UI'yı boğmamak için ~1 MB'de bir bildir.
            if (done - lastReport >= 1024 * 1024)
            {
                progress?.Report(new(phase, item, done, total));
                lastReport = done;
            }
        }
        progress?.Report(new(phase, item, done, total));
    }

    /// <summary>Joker karakterli hariç tutma kalıplarını Regex'e çevirir.</summary>
    private static List<Regex> CompileExcludes(IReadOnlyList<string> patterns)
    {
        var list = new List<Regex>(patterns.Count);
        foreach (var pattern in patterns)
        {
            if (string.IsNullOrWhiteSpace(pattern)) continue;
            var escaped = Regex.Escape(pattern.Replace('/', '\\'))
                               .Replace("\\*", ".*")
                               .Replace("\\?", ".");
            list.Add(new Regex($"^{escaped}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
        }
        return list;
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch { /* geçici dosya; silinemezse görmezden gel */ }
    }
}
