using System.Windows;
using SetupBuilder.App.Services;
using SetupBuilder.App.ViewModels;

namespace SetupBuilder.App.Views;

/// <summary>
/// Ana pencere. Kod arkasında mantık YOKTUR — yalnızca ViewModel bağlanır.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // Basit bir kompozisyon kökü. Projenin ölçeği büyürse
        // Microsoft.Extensions.DependencyInjection'a geçirilebilir.
        var viewModel = new MainViewModel(new DialogService());
        DataContext = viewModel;

        // "SetupBuilder.exe proje.sbproj" ile açıldıysa projeyi hemen yükle.
        var args = Environment.GetCommandLineArgs();
        if (args.Length > 1 &&
            args[1].EndsWith(".sbproj", StringComparison.OrdinalIgnoreCase) &&
            File.Exists(args[1]))
            viewModel.OpenProjectFile(Path.GetFullPath(args[1]));
    }

    /// <summary>Hakkında penceresi yalnızca görünüm işidir; ViewModel'e taşınmaz.</summary>
    private void OnAboutClick(object sender, RoutedEventArgs e)
        => new AboutWindow { Owner = this }.ShowDialog();

    /// <summary>PasswordBox bağlanamaz (güvenlik gereği); değeri ViewModel'e elle aktar.</summary>
    private void SigningPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.SigningPassword = SigningPasswordBox.Password;
    }
}
