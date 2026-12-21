using SetupBuilder.App.ViewModels;

namespace SetupBuilder.App.Services;

/// <summary>
/// Pencere açmadan bir .sbproj projesinden Setup.exe üretir (betikler ve CI için).
/// </summary>
/// <remarks>
/// <c>SetupBuilder.exe --build proje.sbproj [--log günlük.txt]</c>
/// <para>
/// Arayüzdeki "Setup.exe Üret" ile aynı kod yolunu kullanır. Günlük standart çıktıya
/// ve (verilmezse) Setup.exe'nin yanındaki <c>.build.log</c> dosyasına yazılır.
/// Çıkış kodu: 0 başarılı, 1 derleme hatası, 2 proje okunamadı.
/// </para>
/// </remarks>
public static class HeadlessBuild
{
    public const string BuildSwitch = "--build";
    private const string LogSwitch = "--log";

    /// <summary>Komut satırında <c>--build</c> var mı?</summary>
    public static bool IsRequested(string[] args, out string? projectPath, out string? logPath)
    {
        projectPath = null;
        logPath = null;
        var requested = false;

        for (var i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], BuildSwitch, StringComparison.OrdinalIgnoreCase))
            {
                requested = true;
                if (i + 1 < args.Length) projectPath = args[++i];
            }
            else if (string.Equals(args[i], LogSwitch, StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                logPath = args[++i];
            }
        }

        return requested;
    }

    public static async Task<int> RunAsync(string? projectPath, string? logPath)
    {
        var dialogs = new RecordingDialogService();
        var lines = new List<string>();

        if (string.IsNullOrWhiteSpace(projectPath) || !File.Exists(projectPath))
        {
            Write(lines, $"HATA: proje dosyası bulunamadı: {projectPath}");
            Flush(lines, logPath);
            return 2;
        }

        projectPath = Path.GetFullPath(projectPath);

        MainViewModel vm;
        try
        {
            vm = new MainViewModel(dialogs);
            vm.ApplyProject(ProjectStore.Load(projectPath));
        }
        catch (Exception ex)
        {
            Write(lines, "HATA: proje okunamadı: " + ex.Message);
            Flush(lines, logPath);
            return 2;
        }

        logPath ??= string.IsNullOrWhiteSpace(vm.OutputSetupPath)
            ? Path.ChangeExtension(projectPath, ".build.log")
            : vm.OutputSetupPath + ".build.log";

        Write(lines, $"Proje: {projectPath}");
        await vm.BuildCommand.ExecuteAsync(null);

        foreach (var line in vm.LogLines) Write(lines, line);
        foreach (var error in dialogs.Errors) Write(lines, "HATA: " + error);

        var ok = dialogs.Errors.Count == 0 && !string.IsNullOrEmpty(vm.BuildSummary);
        if (ok) Write(lines, vm.BuildSummary);

        Flush(lines, logPath);
        return ok ? 0 : 1;
    }

    private static void Write(List<string> lines, string text)
    {
        lines.Add(text);
        try { Console.Out.WriteLine(text); } catch (IOException) { }
    }

    private static void Flush(List<string> lines, string? logPath)
    {
        if (string.IsNullOrWhiteSpace(logPath)) return;
        try { File.WriteAllLines(logPath, lines); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>İletileri gösterme yerine kaydeden; seçicileri iptal eden diyalog hizmeti.</summary>
    private sealed class RecordingDialogService : IDialogService
    {
        public List<string> Errors { get; } = [];

        public string? PickFolder(string title, string? initialPath = null) => null;
        public string? PickFile(string title, string filter, string? initialPath = null) => null;
        public string[] PickFiles(string title, string filter, string? initialPath = null) => [];
        public string? PickSaveFile(string title, string filter, string? defaultFileName = null) => null;
        public void ShowError(string message, string title = "Hata") => Errors.Add($"{title}: {message}");
        public void ShowInfo(string message, string title = "Bilgi") { }
        public bool Confirm(string message, string title = "Onay") => false;
    }
}
