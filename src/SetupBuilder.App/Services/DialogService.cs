using Microsoft.Win32;

namespace SetupBuilder.App.Services;

/// <summary>
/// Dosya/klasör seçicileri ve iletiler. ViewModel'in doğrudan WPF diyaloglarına
/// bağımlı olmaması için arayüz arkasına alınmıştır (test edilebilirlik).
/// </summary>
public interface IDialogService
{
    string? PickFolder(string title, string? initialPath = null);
    string? PickFile(string title, string filter, string? initialPath = null);

    /// <summary>Birden çok dosya seçtirir. İptal edilirse boş dizi döner.</summary>
    string[] PickFiles(string title, string filter, string? initialPath = null);

    string? PickSaveFile(string title, string filter, string? defaultFileName = null);
    void ShowError(string message, string title = "Hata");
    void ShowInfo(string message, string title = "Bilgi");
    bool Confirm(string message, string title = "Onay");
}

/// <inheritdoc />
public sealed class DialogService : IDialogService
{
    public string? PickFolder(string title, string? initialPath = null)
    {
        // .NET 8+ WPF ile birlikte gelen yerleşik klasör seçici;
        // WindowsAPICodePack gibi harici bir pakete gerek yok.
        var dialog = new OpenFolderDialog { Title = title, Multiselect = false };

        if (!string.IsNullOrWhiteSpace(initialPath) && Directory.Exists(initialPath))
            dialog.InitialDirectory = initialPath;

        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    public string? PickFile(string title, string filter, string? initialPath = null)
    {
        var dialog = new OpenFileDialog { Title = title, Filter = filter, CheckFileExists = true };

        if (!string.IsNullOrWhiteSpace(initialPath) && Directory.Exists(initialPath))
            dialog.InitialDirectory = initialPath;

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string[] PickFiles(string title, string filter, string? initialPath = null)
    {
        var dialog = new OpenFileDialog
        {
            Title = title,
            Filter = filter,
            CheckFileExists = true,
            Multiselect = true
        };

        if (!string.IsNullOrWhiteSpace(initialPath) && Directory.Exists(initialPath))
            dialog.InitialDirectory = initialPath;

        return dialog.ShowDialog() == true ? dialog.FileNames : [];
    }

    public string? PickSaveFile(string title, string filter, string? defaultFileName = null)
    {
        var dialog = new SaveFileDialog
        {
            Title = title,
            Filter = filter,
            FileName = defaultFileName ?? string.Empty,
            OverwritePrompt = true
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public void ShowError(string message, string title = "Hata")
        => System.Windows.MessageBox.Show(message, title,
            System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);

    public void ShowInfo(string message, string title = "Bilgi")
        => System.Windows.MessageBox.Show(message, title,
            System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);

    public bool Confirm(string message, string title = "Onay")
        => System.Windows.MessageBox.Show(message, title,
            System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question)
           == System.Windows.MessageBoxResult.Yes;
}
