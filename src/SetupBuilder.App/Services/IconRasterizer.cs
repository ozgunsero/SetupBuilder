using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SetupBuilder.Core.Payload;

namespace SetupBuilder.App.Services;

/// <summary>
/// Kullanıcının seçtiği simge dosyasını, <see cref="IconResourcePatcher"/>'ın
/// istediği ham BGRA piksellere çevirir.
/// </summary>
/// <remarks>
/// Bu iş bilerek Builder tarafında duruyor: Core kitaplığının hiçbir görüntü
/// bağımlılığı yok ve Engine ile paylaşıldığı için öyle kalması gerekiyor.
/// Çözme ve ölçekleme WPF'in kendi görüntü altyapısıyla yapılır; ek paket yok.
/// </remarks>
public static class IconRasterizer
{
    /// <summary>
    /// Verilen dosya için, istenen ölçüde piksel üreten bir geri çağırım hazırlar.
    /// </summary>
    /// <param name="path">.ico, .png, .jpg veya .bmp dosyası.</param>
    /// <returns>Dosya okunamazsa <c>null</c>.</returns>
    public static IconResourcePatcher.Rasterizer? Create(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;

        IReadOnlyList<BitmapFrame> frames;

        try
        {
            // Dosyayı belleğe alıp kapatıyoruz: kullanıcı derleme sırasında
            // dosyayı silebilir ya da başka bir program kilitleyebilir.
            var bytes = File.ReadAllBytes(path);

            using var stream = new MemoryStream(bytes, writable: false);
            var decoder = BitmapDecoder.Create(
                stream,
                BitmapCreateOptions.PreservePixelFormat,
                BitmapCacheOption.OnLoad);

            frames = [.. decoder.Frames];
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or ArgumentException)
        {
            return null;
        }

        if (frames.Count == 0) return null;

        return (width, height) => Rasterize(frames, width, height);
    }

    /// <summary>Seçilen kaynağı hedef ölçüye çizip BGRA baytlarını döndürür.</summary>
    private static byte[] Rasterize(IReadOnlyList<BitmapFrame> frames, int width, int height)
    {
        var source = PickFrame(frames, width);

        // Hedef ölçüde yeniden çiziyoruz. RenderTargetBitmap yerine doğrudan
        // ölçekli çizim, HighQuality (Fant) filtresini kullanmamızı sağlıyor;
        // 256 -> 16 gibi sert küçültmelerde fark belirgin.
        var visual = new DrawingVisual();

        using (var dc = visual.RenderOpen())
        {
            RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
            dc.DrawImage(source, new Rect(0, 0, width, height));
        }

        var target = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);

        // RenderTargetBitmap alfayı önceden çarpar (Pbgra32). ICO biçimi
        // çarpılmamış alfa bekler, bu yüzden dönüştürüyoruz.
        var converted = new FormatConvertedBitmap(target, PixelFormats.Bgra32, null, 0);

        var stride = width * 4;
        var buffer = new byte[stride * height];
        converted.CopyPixels(buffer, stride, 0);

        return buffer;
    }

    /// <summary>
    /// Çok kareli bir .ico içinden hedefe en uygun kareyi seçer.
    /// </summary>
    /// <remarks>
    /// Hedeften büyük olan en küçük kare tercih edilir: küçültme, büyütmeye göre
    /// çok daha temiz sonuç verir. Hepsi hedeften küçükse en büyüğü kullanılır.
    /// </remarks>
    private static BitmapSource PickFrame(IReadOnlyList<BitmapFrame> frames, int target)
    {
        BitmapFrame? best = null;

        foreach (var frame in frames)
        {
            if (frame.PixelWidth < target) continue;
            if (best is null || frame.PixelWidth < best.PixelWidth) best = frame;
        }

        if (best is not null) return best;

        foreach (var frame in frames)
            if (best is null || frame.PixelWidth > best.PixelWidth) best = frame;

        return best!;
    }
}
