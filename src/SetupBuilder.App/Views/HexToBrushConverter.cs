using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace SetupBuilder.App.Views;

/// <summary>
/// "#RRGGBB" metnini renk fırçasına çevirir — renk kutucuklarının canlı önizlemesi için.
/// </summary>
/// <remarks>
/// Geçersiz veya yarım yazılmış bir değer (kullanıcı hâlâ yazıyor olabilir)
/// hata vermez; şeffaf döner. Renk alanı yazarken kırmızı hata kutusu görmek
/// rahatsız edici olurdu.
/// </remarks>
public sealed class HexToBrushConverter : IValueConverter
{
    /// <summary>XAML'den x:Static ile erişilen paylaşılan örnek.</summary>
    public static readonly HexToBrushConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var text = value as string;
        if (string.IsNullOrWhiteSpace(text)) return Brushes.Transparent;

        try
        {
            var color = (Color)ColorConverter.ConvertFromString(text.Trim());
            return new SolidColorBrush(color);
        }
        catch (Exception ex) when (ex is FormatException or InvalidOperationException or NotSupportedException)
        {
            return Brushes.Transparent;
        }
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
