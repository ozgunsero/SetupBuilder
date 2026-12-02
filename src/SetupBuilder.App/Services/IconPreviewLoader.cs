using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SetupBuilder.App.Services;

/// <summary>
/// Arayüzdeki küçük simge önizlemesini yükler.
/// </summary>
/// <remarks>
/// XAML'de <c>Source="{Binding Yol}"</c> yazmak da çalışırdı ama WPF o durumda
/// dosyayı kilitli tutar; kullanıcı simgeyi değiştirip yeniden seçtiğinde
/// eski görüntü ekranda kalır. Burada dosyayı belleğe alıp hemen kapatıyoruz.
/// </remarks>
public static class IconPreviewLoader
{
    /// <summary>Dosyayı önizleme için yükler; okunamazsa <c>null</c> döndürür.</summary>
    public static ImageSource? Load(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;

        try
        {
            var image = new BitmapImage();

            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;      // dosyayı serbest bırak
            image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            image.UriSource = new Uri(Path.GetFullPath(path));
            image.DecodePixelWidth = 128;                      // önizleme için fazlası gereksiz
            image.EndInit();
            image.Freeze();                                    // arka plandan da erişilebilsin

            return image;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or UriFormatException or ArgumentException)
        {
            return null;
        }
    }
}
