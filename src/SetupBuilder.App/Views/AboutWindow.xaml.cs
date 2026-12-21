using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Navigation;

namespace SetupBuilder.App.Views;

/// <summary>
/// Hakkında penceresi: özellikler, Apache 2.0 lisansı ve üçüncü taraf bildirimleri.
/// </summary>
/// <remarks>
/// Lisans metinleri depo kökündeki LICENSE ve THIRD-PARTY-NOTICES.txt dosyalarından
/// gömülü kaynak olarak derlenir; metin tek yerde tutulur, exe ile birlikte taşınır.
/// </remarks>
public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();

        var assembly = Assembly.GetExecutingAssembly();
        var version = assembly.GetName().Version;
        VersionText.Text = version is null ? "Sürüm bilinmiyor" : $"Sürüm {version.ToString(3)}";
        CopyrightText.Text = assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? string.Empty;

        LicenseBox.Text = ReadResource("LICENSE");
        ThirdPartyBox.Text = ReadResource("THIRD-PARTY-NOTICES.txt");
    }

    /// <summary>Gömülü metin kaynağını okur; bulunamazsa açıklayıcı bir metin döner.</summary>
    private static string ReadResource(string logicalName)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(logicalName);
        if (stream is null) return $"({logicalName} bulunamadı.)";

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Trim('\r', '\n');
    }

    private void OnRequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            // Varsayılan tarayıcı yoksa sessizce geç; adres zaten ekranda yazıyor.
        }

        e.Handled = true;
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
