using CommunityToolkit.Mvvm.ComponentModel;

namespace SetupBuilder.App.Models;

/// <summary>
/// Builder listesindeki tek bir ekran görüntüsü satırı.
/// </summary>
/// <remarks>
/// Altyazı arayüzden düzenlenebildiği için gözlemlenebilir olmak zorunda;
/// bu yüzden düz bir kayıt (record) değil, ObservableObject.
/// </remarks>
public sealed partial class ScreenshotItem : ObservableObject
{
    /// <summary>Geliştirici makinesindeki görsel dosyasının tam yolu.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FileName))]
    private string _sourcePath = string.Empty;

    /// <summary>Sihirbazda görselin altında gösterilecek açıklama.</summary>
    [ObservableProperty]
    private string _caption = string.Empty;

    /// <summary>Listede gösterilecek kısa ad.</summary>
    public string FileName =>
        string.IsNullOrWhiteSpace(SourcePath) ? "(boş)" : Path.GetFileName(SourcePath);
}
