using System.Diagnostics;
using System.Reflection;

namespace DemoApp;

/// <summary>
/// Setup Builder testleri için minik örnek uygulama.
/// Kurulumun doğru yaptığı her şeyi ekranda gösterir:
/// nereye kuruldu, alt klasör dosyaları geldi mi, sürüm doğru mu.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var exePath = Environment.ProcessPath ?? "(bilinmiyor)";
        var directory = Path.GetDirectoryName(exePath) ?? "(bilinmiyor)";
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "?";

        // Alt klasördeki veri dosyası da geldi mi? Bu, paketin klasör
        // yapısını koruduğunu doğrular.
        var assetPath = Path.Combine(directory, "Assets", "readme.txt");
        var assetState = File.Exists(assetPath)
            ? $"BULUNDU ({new FileInfo(assetPath).Length} bayt)"
            : "EKSİK  <-- paketleme hatası!";

        var form = new Form
        {
            Text = "DemoApp — Setup Builder test uygulaması",
            ClientSize = new Size(620, 300),
            StartPosition = FormStartPosition.CenterScreen,
            Font = new Font("Segoe UI", 9f),
            BackColor = Color.White,
            Padding = new Padding(20)
        };

        var info = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            Font = new Font("Consolas", 9.5f),
            Text = string.Join(Environment.NewLine,
                "DemoApp calisiyor.",
                "",
                $"Surum          : {version}",
                $"Calisan exe    : {exePath}",
                $"Kurulum dizini : {directory}",
                $"Assets\\readme  : {assetState}",
                "",
                "Bu pencereyi goruyorsaniz:",
                "  - dosyalar dogru cikarildi",
                "  - kisayol / 'simdi calistir' hedefi dogru",
                "",
                "Kaldirma testi icin: Ayarlar > Uygulamalar > DemoApp > Kaldir")
        };

        var openFolder = new Button
        {
            Text = "Kurulum klasörünü aç",
            Dock = DockStyle.Bottom,
            Height = 32
        };

        openFolder.Click += (_, _) =>
        {
            // Kurulum dizinini Gezgin'de aç — envanter dosyasını incelemek için pratik.
            Process.Start(new ProcessStartInfo { FileName = directory, UseShellExecute = true });
        };

        form.Controls.Add(info);
        form.Controls.Add(openFolder);

        Application.Run(form);
    }
}
