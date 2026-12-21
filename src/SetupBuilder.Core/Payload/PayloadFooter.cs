using System.Buffers.Binary;
using System.Security.Cryptography;
using SetupBuilder.Core.Manifest;

namespace SetupBuilder.Core.Payload;

/// <summary>
/// Setup.exe dosyasının EN SONUNA yazılan sabit boyutlu (64 bayt) etiket.
/// </summary>
/// <remarks>
/// Nihai Setup.exe'nin binary düzeni:
///
///   [ InstallerEngine.exe PE görüntüsü ][ ZIP payload ][ 64 baytlık footer ]
///   0                                   offset        length          EOF
///
/// Engine, kendi dosyasını açar, son 64 baytı okur, sihirli imzayı doğrular ve
/// <see cref="PayloadOffset"/>/<see cref="PayloadLength"/> ile arşivi bulur.
/// PE yükleyicisi dosyanın sonundaki fazlalığı yok saydığı için exe normal çalışmaya devam eder.
///
/// Kod imzalama payload eklendikten SONRA yapılır; signtool sertifika tablosunu
/// footer'ın arkasına ekler. Okuyucu bunu <see cref="PeSecurityDirectory"/> ile tanır.
/// </remarks>
public readonly struct PayloadFooter
{
    /// <summary>Footer'ın diskteki sabit boyutu (bayt).</summary>
    public const int Size = 64;

    /// <summary>Sihirli imza: "SBPAYL" + sürüm. ASCII, tam 8 bayt.</summary>
    public static ReadOnlySpan<byte> Magic => "SBPAYL01"u8;

    /// <summary>Footer biçim sürümü (Magic'ten bağımsız, ileri uyumluluk için).</summary>
    public const int CurrentFooterVersion = 1;

    /// <summary>Arşivin dosya başından itibaren bayt cinsinden konumu.</summary>
    public long PayloadOffset { get; init; }

    /// <summary>Arşivin bayt cinsinden uzunluğu.</summary>
    public long PayloadLength { get; init; }

    /// <summary>Arşivin SHA-256 özeti (32 bayt). Bütünlük doğrulaması için.</summary>
    public byte[] Sha256 { get; init; }

    /// <summary>Footer biçim sürümü.</summary>
    public int FooterVersion { get; init; }

    /// <summary>
    /// Payload bloğunun kapsayıcı biçimi.
    /// manifest.json arşivin İÇİNDE olduğu için, arşivi açabilmeden önce bu bilgiye
    /// ihtiyaç vardır; bu yüzden manifest'te değil, footer'da taşınır.
    /// </summary>
    public CompressionMethod Compression { get; init; }

    public PayloadFooter(long offset, long length, byte[] sha256,
                         CompressionMethod compression = CompressionMethod.Deflate,
                         int footerVersion = CurrentFooterVersion)
    {
        ArgumentNullException.ThrowIfNull(sha256);
        if (sha256.Length != 32)
            throw new ArgumentException("SHA-256 özeti 32 bayt olmalıdır.", nameof(sha256));

        PayloadOffset = offset;
        PayloadLength = length;
        Sha256 = sha256;
        Compression = compression;
        FooterVersion = footerVersion;
    }

    /// <summary>Footer'ı 64 baytlık little-endian gösterime yazar.</summary>
    public void WriteTo(Span<byte> destination)
    {
        if (destination.Length < Size)
            throw new ArgumentException($"Hedef en az {Size} bayt olmalıdır.", nameof(destination));

        destination[..Size].Clear();
        Magic.CopyTo(destination);                                            // 0..8
        BinaryPrimitives.WriteInt64LittleEndian(destination[8..], PayloadOffset);  // 8..16
        BinaryPrimitives.WriteInt64LittleEndian(destination[16..], PayloadLength); // 16..24
        Sha256.AsSpan().CopyTo(destination[24..]);                                     // 24..56
        BinaryPrimitives.WriteInt32LittleEndian(destination[56..], FooterVersion); // 56..60
        BinaryPrimitives.WriteInt32LittleEndian(destination[60..], (int)Compression); // 60..64
    }

    /// <summary>64 baytlık gösterimden footer'ı çözer. İmza uymuyorsa false döner.</summary>
    public static bool TryRead(ReadOnlySpan<byte> source, out PayloadFooter footer)
    {
        footer = default;
        if (source.Length < Size) return false;
        if (!source[..8].SequenceEqual(Magic)) return false;

        var offset = BinaryPrimitives.ReadInt64LittleEndian(source[8..]);
        var length = BinaryPrimitives.ReadInt64LittleEndian(source[16..]);
        var version = BinaryPrimitives.ReadInt32LittleEndian(source[56..]);
        var compression = BinaryPrimitives.ReadInt32LittleEndian(source[60..]);

        if (offset < 0 || length <= 0) return false;
        if (!Enum.IsDefined(typeof(CompressionMethod), compression)) return false;

        footer = new PayloadFooter(offset, length, source.Slice(24, 32).ToArray(),
                                   (CompressionMethod)compression, version);
        return true;
    }

    /// <summary>Verilen akıştaki payload'ın özetini hesaplar (doğrulama yardımcı metodu).</summary>
    public static byte[] ComputeSha256(Stream stream, long offset, long length)
    {
        ArgumentNullException.ThrowIfNull(stream);
        stream.Seek(offset, SeekOrigin.Begin);

        using var sha = SHA256.Create();
        var buffer = new byte[81920];
        long remaining = length;
        while (remaining > 0)
        {
            var toRead = (int)Math.Min(buffer.Length, remaining);
            var read = stream.Read(buffer, 0, toRead);
            if (read <= 0) throw new EndOfStreamException("Payload beklenenden kısa.");
            sha.TransformBlock(buffer, 0, read, null, 0);
            remaining -= read;
        }
        sha.TransformFinalBlock([], 0, 0);
        return sha.Hash!;
    }
}
