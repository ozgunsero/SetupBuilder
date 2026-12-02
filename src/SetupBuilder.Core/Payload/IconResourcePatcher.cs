using System.Buffers.Binary;

namespace SetupBuilder.Core.Payload;

/// <summary>
/// Üretilmiş bir Setup.exe'nin simgesini <b>yerinde</b> değiştirir.
/// </summary>
/// <remarks>
/// <para>
/// <b>Sorun.</b> Bir PE dosyasının simgesi, kaynak (resource) bölümünde durur.
/// Windows'un <c>UpdateResource</c> API'si simgeyi değiştirirken dosyayı
/// baştan yazar; bölümler kayar, dosya boyutu değişir. Bizim Setup.exe'miz için
/// bu ölümcüldür: (1) .NET tek-dosya paketi kendi iç ofsetlerini kaybeder,
/// (2) sonuna eklediğimiz payload'ın ofseti geçersizleşir. Sonuç: açılmayan exe.
/// </para>
/// <para>
/// <b>Çözüm.</b> Şablona gömülü <c>setup.ico</c>, tüm kareleri
/// <i>sıkıştırılmamış</i> 32bpp DIB olacak şekilde üretilmiştir. Böyle bir karenin
/// bayt uzunluğu yalnızca genişlik ve yüksekliğe bağlıdır; içeriğe değil. Dolayısıyla
/// aynı ölçüdeki başka bir görüntüyü <b>tıpatıp aynı uzunlukta</b> üretip mevcut
/// baytların üzerine yazabiliriz. Dosya boyutu değişmez, hiçbir ofset kaymaz.
/// </para>
/// <para>
/// Simge grubunu tanımlayan <c>RT_GROUP_ICON</c> kaydına dokunmaya gerek yoktur:
/// kare sayısı, ölçüler ve kare uzunlukları aynı kaldığı için içeriği hâlâ doğrudur.
/// </para>
/// <para>
/// Yama, payload eklenmeden <b>önce</b> uygulanmalıdır (footer'daki SHA-256
/// yalnızca payload'ı kapsar, ama sırayı sabit tutmak ileride sürprizleri önler).
/// </para>
/// </remarks>
public static class IconResourcePatcher
{
    /// <summary>Kaynak ağacındaki simge türü (RT_ICON).</summary>
    private const int ResourceTypeIcon = 3;

    /// <summary>PE isteğe bağlı başlığındaki kaynak veri dizini sırası.</summary>
    private const int DataDirectoryResource = 2;

    /// <summary>BITMAPINFOHEADER uzunluğu.</summary>
    private const int BitmapInfoHeaderSize = 40;

    /// <summary>Aklı başında bir kaynak bölümü için üst sınır; bozuk dosyada sonsuz döngüyü keser.</summary>
    private const int MaxResourceEntries = 4096;

    /// <summary>
    /// Belirtilen ölçüde 32bpp BGRA piksel üretir.
    /// </summary>
    /// <param name="width">Genişlik (piksel).</param>
    /// <param name="height">Yükseklik (piksel).</param>
    /// <returns>
    /// Uzunluğu <c>width * height * 4</c> olan, <b>üstten alta</b> sıralı BGRA dizisi.
    /// Bu sınıf onu DIB'in beklediği alttan üste sıraya kendisi çevirir.
    /// </returns>
    public delegate byte[] Rasterizer(int width, int height);

    /// <summary>Yamanın sonucu.</summary>
    /// <param name="Replaced">Üzerine yazılan kare sayısı.</param>
    /// <param name="Skipped">Biçimi uymadığı için atlanan kare sayısı.</param>
    /// <param name="Message">Kullanıcıya gösterilebilir özet.</param>
    public readonly record struct PatchResult(int Replaced, int Skipped, string Message)
    {
        /// <summary>En az bir kare değiştirildi mi?</summary>
        public bool Success => Replaced > 0;
    }

    /// <summary>
    /// Akıştaki PE dosyasının simge karelerini <paramref name="rasterizer"/> ile üretilen
    /// görüntüyle değiştirir. Dosya boyutu değişmez.
    /// </summary>
    /// <param name="stream">Okuma+yazma yapılabilen, konumlandırılabilir PE akışı.</param>
    /// <param name="rasterizer">İstenen ölçüde piksel üreten geri çağırım.</param>
    /// <exception cref="PayloadException">PE yapısı okunamadığında.</exception>
    public static PatchResult Patch(Stream stream, Rasterizer rasterizer)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(rasterizer);

        if (!stream.CanSeek || !stream.CanRead || !stream.CanWrite)
            throw new PayloadException("Simge yaması için okuma+yazma yapılabilen bir akış gerekir.");

        var sections = ReadSections(stream, out var resourceRva);
        if (resourceRva == 0)
            return new PatchResult(0, 0, "Şablonda kaynak bölümü yok; simge değiştirilemedi.");

        var resourceOffset = RvaToOffset(sections, resourceRva);
        if (resourceOffset < 0)
            return new PatchResult(0, 0, "Kaynak bölümü dosyada bulunamadı; simge değiştirilemedi.");

        // Simge türü altındaki tüm veri kayıtlarını topla.
        var icons = new List<(long Offset, int Size)>();
        CollectIconDataEntries(stream, resourceOffset, resourceOffset, sections, icons);

        if (icons.Count == 0)
            return new PatchResult(0, 0,
                "Şablonda gömülü simge yok. Engine yeniden derlenmeli (SETUP-IKON.bat).");

        int replaced = 0, skipped = 0;

        foreach (var (offset, size) in icons)
        {
            if (TryReplaceIcon(stream, offset, size, rasterizer)) replaced++;
            else skipped++;
        }

        var mesaj = skipped == 0
            ? $"{replaced} simge karesi değiştirildi."
            : $"{replaced} simge karesi değiştirildi, {skipped} kare atlandı " +
              "(şablondaki kare sıkıştırılmamış 32bpp değil).";

        return new PatchResult(replaced, skipped, mesaj);
    }

    // ===================================================================
    // PE başlıkları
    // ===================================================================

    /// <summary>Bölüm tablosunu okur ve kaynak dizininin RVA'sını döndürür.</summary>
    private static List<(uint Rva, uint VirtualSize, uint RawOffset, uint RawSize)> ReadSections(
        Stream stream, out uint resourceRva)
    {
        // --- DOS başlığı: 0x3C'de PE başlığının dosya konumu yazar ---
        var peHeaderOffset = ReadUInt32(stream, 0x3C);
        if (ReadUInt32(stream, peHeaderOffset) != 0x0000_4550) // "PE\0\0"
            throw new PayloadException("Şablon geçerli bir PE dosyası değil.");

        // --- COFF başlığı (PE imzasından hemen sonra, 20 bayt) ---
        var coff = peHeaderOffset + 4;
        int sectionCount = ReadUInt16(stream, coff + 2);
        int optionalHeaderSize = ReadUInt16(stream, coff + 16);

        var optional = coff + 20;
        var magic = ReadUInt16(stream, optional);

        // PE32 (0x10B) ile PE32+ (0x20B) yalnızca veri dizinlerinin nerede
        // basladigi konusunda ayrisir: PE32+ 64 bitlik alanlar tasir.
        var dataDirectoryOffset = magic == 0x20B ? optional + 112 : optional + 96;

        resourceRva = ReadUInt32(stream, dataDirectoryOffset + (DataDirectoryResource * 8));

        // --- Bölüm tablosu, isteğe bağlı başlıktan hemen sonra gelir ---
        var sectionTable = optional + optionalHeaderSize;
        var list = new List<(uint, uint, uint, uint)>(sectionCount);

        for (var i = 0; i < sectionCount; i++)
        {
            var s = sectionTable + (i * 40);
            list.Add((
                ReadUInt32(stream, s + 12),  // VirtualAddress
                ReadUInt32(stream, s + 8),   // VirtualSize
                ReadUInt32(stream, s + 20),  // PointerToRawData
                ReadUInt32(stream, s + 16))); // SizeOfRawData
        }

        return list;
    }

    /// <summary>Sanal adresi (RVA) dosya içindeki konuma çevirir; bulunamazsa -1.</summary>
    private static long RvaToOffset(
        List<(uint Rva, uint VirtualSize, uint RawOffset, uint RawSize)> sections, uint rva)
    {
        foreach (var s in sections)
        {
            // Sınır olarak ham boyutu da hesaba katıyoruz: sanal boyut ondan
            // büyük olabilir (sıfırla doldurulmuş kuyruk) ve o kısım dosyada yoktur.
            var span = Math.Max(s.VirtualSize, s.RawSize);
            if (rva >= s.Rva && rva < s.Rva + span)
                return s.RawOffset + (rva - s.Rva);
        }

        return -1;
    }

    // ===================================================================
    // Kaynak ağacı
    // ===================================================================

    /// <summary>
    /// Kaynak ağacını gezerek RT_ICON altındaki tüm veri kayıtlarını toplar.
    /// </summary>
    /// <remarks>
    /// Ağaç üç katmanlıdır: tür -> ad/kimlik -> dil. Kök düğümde yalnızca
    /// türü RT_ICON olan dala iniyoruz; altındaki her yaprak bir simge karesidir.
    /// </remarks>
    private static void CollectIconDataEntries(
        Stream stream, long resourceRoot, long dirOffset,
        List<(uint Rva, uint VirtualSize, uint RawOffset, uint RawSize)> sections,
        List<(long Offset, int Size)> icons,
        int depth = 0, bool insideIconType = false)
    {
        if (depth > 3) return;

        // IMAGE_RESOURCE_DIRECTORY: 12 bayt sabit + iki sayaç
        int namedCount = ReadUInt16(stream, dirOffset + 12);
        int idCount = ReadUInt16(stream, dirOffset + 14);
        var total = namedCount + idCount;

        if (total is <= 0 or > MaxResourceEntries) return;

        for (var i = 0; i < total; i++)
        {
            var entry = dirOffset + 16 + (i * 8);
            var nameField = ReadUInt32(stream, entry);
            var dataField = ReadUInt32(stream, entry + 4);

            // En üst bit 1 -> alt dizin, 0 -> veri kaydı
            var isDirectory = (dataField & 0x8000_0000) != 0;
            var child = resourceRoot + (dataField & 0x7FFF_FFFF);

            if (depth == 0)
            {
                // Tür katmanı: yalnızca sayısal kimlikler ilgilendiriyor.
                var isNamed = (nameField & 0x8000_0000) != 0;
                if (isNamed || nameField != ResourceTypeIcon) continue;

                if (isDirectory)
                    CollectIconDataEntries(stream, resourceRoot, child, sections, icons, depth + 1, true);

                continue;
            }

            if (!insideIconType) continue;

            if (isDirectory)
            {
                CollectIconDataEntries(stream, resourceRoot, child, sections, icons, depth + 1, true);
                continue;
            }

            // IMAGE_RESOURCE_DATA_ENTRY: RVA + uzunluk
            var dataRva = ReadUInt32(stream, child);
            var dataSize = ReadUInt32(stream, child + 4);

            var offset = RvaToOffset(sections, dataRva);
            if (offset >= 0 && dataSize > BitmapInfoHeaderSize)
                icons.Add((offset, (int)dataSize));
        }
    }

    // ===================================================================
    // Kare değiştirme
    // ===================================================================

    /// <summary>
    /// Tek bir simge karesini üzerine yazar. Kare sıkıştırılmamış 32bpp DIB
    /// değilse veya üretilen veri birebir aynı uzunlukta olmuyorsa dokunmaz.
    /// </summary>
    private static bool TryReplaceIcon(Stream stream, long offset, int size, Rasterizer rasterizer)
    {
        Span<byte> header = stackalloc byte[BitmapInfoHeaderSize];
        stream.Position = offset;
        stream.ReadExactly(header);

        var headerSize = BinaryPrimitives.ReadUInt32LittleEndian(header);
        var width = BinaryPrimitives.ReadInt32LittleEndian(header[4..]);
        var doubleHeight = BinaryPrimitives.ReadInt32LittleEndian(header[8..]);
        var bitCount = BinaryPrimitives.ReadUInt16LittleEndian(header[14..]);
        var compression = BinaryPrimitives.ReadUInt32LittleEndian(header[16..]);

        // PNG olarak saklanmış kare burada "‰PNG" ile başlar; headerSize 40 tutmaz.
        if (headerSize != BitmapInfoHeaderSize) return false;
        if (bitCount != 32 || compression != 0) return false;

        var height = doubleHeight / 2;
        if (width <= 0 || height <= 0 || width > 1024 || height > 1024) return false;

        var replacement = BuildDib(width, height, rasterizer);

        // Uzunluk birebir tutmuyorsa dosya boyutu değişirdi; vazgeç.
        if (replacement.Length != size) return false;

        stream.Position = offset;
        stream.Write(replacement, 0, replacement.Length);
        return true;
    }

    /// <summary>Verilen ölçüde, ICO içinde kullanılan 32bpp DIB baytlarını üretir.</summary>
    private static byte[] BuildDib(int width, int height, Rasterizer rasterizer)
    {
        var pixels = rasterizer(width, height);
        var expected = width * height * 4;

        if (pixels.Length != expected)
            throw new PayloadException(
                $"Simge dönüştürücü {expected} bayt beklerken {pixels.Length} bayt döndürdü.");

        // AND maskesi 32bpp'de kullanılmaz ama biçim gereği bulunmalıdır.
        // Her satır 4 bayta hizalanır.
        var maskStride = ((width + 31) / 32) * 4;
        var maskLength = maskStride * height;

        var buffer = new byte[BitmapInfoHeaderSize + expected + maskLength];
        var span = buffer.AsSpan();

        // --- BITMAPINFOHEADER ---
        BinaryPrimitives.WriteUInt32LittleEndian(span, BitmapInfoHeaderSize);
        BinaryPrimitives.WriteInt32LittleEndian(span[4..], width);
        BinaryPrimitives.WriteInt32LittleEndian(span[8..], height * 2); // XOR + AND
        BinaryPrimitives.WriteUInt16LittleEndian(span[12..], 1);        // düzlem sayısı
        BinaryPrimitives.WriteUInt16LittleEndian(span[14..], 32);       // bit/piksel
        // Kalan alanlar (sıkıştırma, boyut, çözünürlük, palet) sıfır kalır.

        // --- XOR verisi: DIB alttan üste saklanır ---
        var target = BitmapInfoHeaderSize;
        var rowBytes = width * 4;

        for (var y = height - 1; y >= 0; y--)
        {
            pixels.AsSpan(y * rowBytes, rowBytes).CopyTo(span[target..]);
            target += rowBytes;
        }

        // AND maskesi zaten sıfır (tamamı opak kabul edilir); alfa kanalı işi görür.
        return buffer;
    }

    // ===================================================================
    // Küçük okuma yardımcıları
    // ===================================================================

    private static uint ReadUInt32(Stream stream, long offset)
    {
        Span<byte> b = stackalloc byte[4];
        stream.Position = offset;
        stream.ReadExactly(b);
        return BinaryPrimitives.ReadUInt32LittleEndian(b);
    }

    private static ushort ReadUInt16(Stream stream, long offset)
    {
        Span<byte> b = stackalloc byte[2];
        stream.Position = offset;
        stream.ReadExactly(b);
        return BinaryPrimitives.ReadUInt16LittleEndian(b);
    }
}
