namespace SetupBuilder.Core.Payload;

/// <summary>
/// Bir akışın yalnızca belirli bir [offset, offset+length) aralığını temsil eden,
/// salt-okunur ve konumlanabilir (seekable) pencere.
/// </summary>
/// <remarks>
/// Engine, kendi exe dosyasının içindeki ZIP bloğunu bu sınıf sayesinde
/// diske kopyalamadan doğrudan <c>ZipArchive</c>'e verebilir.
/// Alttaki akış paylaşıldığı için bu sınıf thread-safe DEĞİLDİR.
/// </remarks>
internal sealed class SubStream : Stream
{
    private readonly Stream _inner;
    private readonly long _origin;
    private readonly long _length;
    private readonly bool _leaveOpen;
    private long _position;

    public SubStream(Stream inner, long origin, long length, bool leaveOpen = true)
    {
        ArgumentNullException.ThrowIfNull(inner);

        if (!inner.CanRead || !inner.CanSeek)
            throw new ArgumentException("Alttaki akış okunabilir ve konumlanabilir olmalıdır.", nameof(inner));
        if (origin < 0 || length < 0 || origin + length > inner.Length)
            throw new ArgumentOutOfRangeException(nameof(origin), "Pencere, alttaki akışın dışına taşıyor.");

        _inner = inner;
        _origin = origin;
        _length = length;
        _leaveOpen = leaveOpen;
    }

    public override bool CanRead => true;
    public override bool CanSeek => true;
    public override bool CanWrite => false;
    public override long Length => _length;

    public override long Position
    {
        get => _position;
        set => _position = value < 0
            ? throw new ArgumentOutOfRangeException(nameof(value))
            : value;
    }

    public override int Read(byte[] buffer, int offset, int count)
        => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        var remaining = _length - _position;
        if (remaining <= 0) return 0;

        if (buffer.Length > remaining)
            buffer = buffer[..(int)remaining];

        // Alttaki akış başkaları tarafından da hareket ettirilmiş olabilir;
        // her okumadan önce konumu yeniden kur.
        _inner.Position = _origin + _position;
        var read = _inner.Read(buffer);
        _position += read;
        return read;
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        _position = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => _position + offset,
            SeekOrigin.End => _length + offset,
            _ => throw new ArgumentOutOfRangeException(nameof(origin))
        };

        if (_position < 0) throw new IOException("Akış başlangıcının öncesine konumlanılamaz.");
        return _position;
    }

    public override void Flush() { }
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_leaveOpen) _inner.Dispose();
        base.Dispose(disposing);
    }
}
