using System.Windows;
using System.Windows.Threading;

namespace SetupBuilder.App;

/// <summary>Uygulama giriş noktası.</summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Beklenmeyen bir hata uygulamayı sessizce kapatmasın; kullanıcı görsün.
        DispatcherUnhandledException += OnUnhandledException;
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            e.Exception.ToString(),
            "Beklenmeyen hata",
            MessageBoxButton.OK,
            MessageBoxImage.Error);

        e.Handled = true;
    }
}
