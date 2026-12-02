namespace SetupBuilder.Core.Manifest;

/// <summary>Masaüstü ve Başlat Menüsü kısayolu ayarları.</summary>
public sealed class ShortcutOptions
{
    /// <summary>Masaüstü kısayolu seçeneği sihirbazda sunulsun mu?</summary>
    public bool OfferDesktopShortcut { get; set; } = true;

    /// <summary>Masaüstü kısayolu onay kutusu varsayılan olarak işaretli gelsin mi?</summary>
    public bool DesktopShortcutDefaultChecked { get; set; } = true;

    /// <summary>Başlat Menüsü kısayolu seçeneği sihirbazda sunulsun mu?</summary>
    public bool OfferStartMenuShortcut { get; set; } = true;

    /// <summary>Başlat Menüsü onay kutusu varsayılan olarak işaretli gelsin mi?</summary>
    public bool StartMenuShortcutDefaultChecked { get; set; } = true;

    /// <summary>
    /// Başlat Menüsü'nde oluşturulacak klasör adı. Boş ise kısayol doğrudan
    /// Programs köküne konur. Örn: "Acme".
    /// </summary>
    public string? StartMenuFolderName { get; set; }

    /// <summary>
    /// Kısayol dosyasının görünen adı (.lnk uzantısı hariç).
    /// Boş ise <see cref="ProductInfo.Name"/> kullanılır.
    /// </summary>
    public string? ShortcutDisplayName { get; set; }
}
