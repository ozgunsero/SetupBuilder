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
        DataContext = new MainViewModel(new DialogService());
    }
}
