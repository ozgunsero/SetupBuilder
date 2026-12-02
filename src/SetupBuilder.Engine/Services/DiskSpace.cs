namespace SetupBuilder.Engine.Services;

/// <summary>Sürücü boş alan sorgulaması ve insan okunur boyut biçimlendirme.</summary>
public static class DiskSpace
{
    /// <summary>
    /// Verilen yolun bulunduğu sürücüdeki kullanılabilir boş alanı döner.
    /// Sürücü bulunamazsa null döner (yol geçersiz / ağ sürücüsü erişilemez).
    /// </summary>
    public static long? GetAvailableFreeSpace(string path)
    {
        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(path));
            if (string.IsNullOrEmpty(root)) return null;

            var drive = new DriveInfo(root);
            return drive.IsReady ? drive.AvailableFreeSpace : null;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Bayt değerini "12,4 MB" gibi okunur bir metne çevirir.</summary>
    public static string Format(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        var unit = 0;

        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        // InvariantGlobalization açık olduğu için sabit biçim kullanıyoruz.
        return unit == 0
            ? $"{bytes} {units[unit]}"
            : $"{value:0.0} {units[unit]}";
    }
}
