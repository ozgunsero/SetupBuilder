using System.Windows;
using System.Windows.Threading;

namespace SetupBuilder.App;

/// <summary>Uygulama giriş noktası.</summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // "SetupBuilder.exe --build proje.sbproj": pencere açmadan derle ve çık.
        if (Services.HeadlessBuild.IsRequested(e.Args, out var project, out var log))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            _ = RunHeadlessAsync(project, log);
            return;
        }

        // Beklenmeyen bir hata uygulamayı sessizce kapatmasın; kullanıcı görsün.
        DispatcherUnhandledException += OnUnhandledException;

        // Ana pencere StartupUri yerine burada açılır: başsız modda hiç oluşturulmamalı.
        new Views.MainWindow().Show();
    }

    private async Task RunHeadlessAsync(string? project, string? log)
    {
        var code = 1;
        try { code = await Services.HeadlessBuild.RunAsync(project, log); }
        catch (Exception ex) { Console.Error.WriteLine(ex); }
        Shutdown(code);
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
