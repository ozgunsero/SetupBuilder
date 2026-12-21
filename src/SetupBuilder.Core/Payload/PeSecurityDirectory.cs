using System.Buffers.Binary;

namespace SetupBuilder.Core.Payload;

/// <summary>
/// PE dosyasının Authenticode imza tablosu (Security / Certificate Table veri dizini)
/// ile ilgili en küçük işlemler.
/// </summary>
/// <remarks>
/// Kod imzalama (signtool) dosyanın SONUNA, 8 bayta hizalanmış bir sertifika tablosu
/// ekler ve PE başlığındaki güvenlik dizini girdisini ona yöneltir. Paket düzenimiz
/// buna göre:
/// <code>
///   [ Engine PE ][ payload ][ footer ][ 0-7 bayt dolgu ][ sertifika tablosu ]
/// </code>
/// Footer artık dosyanın son 64 baytı değildir; okuyucu imza tablosunun başlangıcını
/// "mantıksal son" olarak kullanır. Authenticode özeti payload ve footer'ı kapsadığı
/// için imza, paketin herhangi bir baytı değişirse geçersizleşir.
/// </remarks>
public static class PeSecurityDirectory
{
    private const int SecurityDirectoryIndex = 4;

    /// <summary>İmza tablosunun dosya ofsetini ve boyutunu döner; imza yoksa null.</summary>
    public static (long Offset, long Size)? Read(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!TryLocate(stream, out var entryOffset, out _)) return null;

        Span<byte> entry = stackalloc byte[8];
        stream.Seek(entryOffset, SeekOrigin.Begin);
        stream.ReadExactly(entry);

        var offset = BinaryPrimitives.ReadUInt32LittleEndian(entry);
        var size = BinaryPrimitives.ReadUInt32LittleEndian(entry[4..]);
        if (offset == 0 || size == 0) return null;
        if (offset + (long)size > stream.Length) return null;
        return (offset, size);
    }

    /// <summary>
    /// Mantıksal dosya sonu: imza tablosu dosyanın sonundaysa onun başlangıcı,
    /// değilse dosya uzunluğu.
    /// </summary>
    public static long LogicalEnd(Stream stream)
    {
        var length = stream.Length;
        try
        {
            if (Read(stream) is { } sec && sec.Offset + sec.Size == length)
                return sec.Offset;
        }
        catch (Exception ex) when (ex is IOException or EndOfStreamException) { }
        return length;
    }

    /// <summary>
    /// Güvenlik dizini girdisini ve PE sağlama toplamını sıfırlar (yazılabilir akış).
    /// Dosyanın imzalı bir dosyadan KESİLEREK üretildiği durumlar için: başlık hâlâ
    /// artık var olmayan bir imza tablosunu gösterir ve Windows dosyayı bozuk sayabilir.
    /// </summary>
    /// <returns>Bir girdi temizlendiyse true.</returns>
    public static bool Clear(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!TryLocate(stream, out var entryOffset, out var checksumOffset)) return false;

        Span<byte> entry = stackalloc byte[8];
        stream.Seek(entryOffset, SeekOrigin.Begin);
        stream.ReadExactly(entry);
        if (BinaryPrimitives.ReadUInt64LittleEndian(entry) == 0) return false;

        stream.Seek(entryOffset, SeekOrigin.Begin);
        stream.Write(new byte[8]);
        stream.Seek(checksumOffset, SeekOrigin.Begin);
        stream.Write(new byte[4]);   // 0 = sağlama toplamı yok; EXE'ler için geçerlidir
        stream.Flush();
        return true;
    }

    private static bool TryLocate(Stream stream, out long securityEntryOffset, out long checksumOffset)
    {
        securityEntryOffset = checksumOffset = 0;
        if (stream.Length < 0x40) return false;

        Span<byte> buf = stackalloc byte[4];
        stream.Seek(0, SeekOrigin.Begin);
        stream.ReadExactly(buf[..2]);
        if (buf[0] != (byte)'M' || buf[1] != (byte)'Z') return false;

        stream.Seek(0x3C, SeekOrigin.Begin);
        stream.ReadExactly(buf);
        var peOffset = BinaryPrimitives.ReadInt32LittleEndian(buf);
        if (peOffset <= 0 || peOffset + 24 + 2 > stream.Length) return false;

        stream.Seek(peOffset, SeekOrigin.Begin);
        stream.ReadExactly(buf);
        if (buf[0] != (byte)'P' || buf[1] != (byte)'E' || buf[2] != 0 || buf[3] != 0) return false;

        var optionalHeader = peOffset + 24L;
        stream.Seek(optionalHeader, SeekOrigin.Begin);
        stream.ReadExactly(buf[..2]);
        var magic = BinaryPrimitives.ReadUInt16LittleEndian(buf);

        long dataDirectories = magic switch
        {
            0x10B => optionalHeader + 96,    // PE32
            0x20B => optionalHeader + 112,   // PE32+
            _ => -1
        };
        if (dataDirectories < 0) return false;

        securityEntryOffset = dataDirectories + SecurityDirectoryIndex * 8;
        checksumOffset = optionalHeader + 64;
        return securityEntryOffset + 8 <= stream.Length;
    }
}
