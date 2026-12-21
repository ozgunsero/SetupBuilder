namespace SetupBuilder.Core.Manifest;

/// <summary>
/// Builder'da tek tıkla eklenebilen hazır ön koşullar: .NET çalışma zamanları,
/// Visual C++ ve Python. Eksikse kurulum sırasında resmî adresten arka planda
/// indirilip sessizce kurulur; Setup.exe'nin boyutu büyümez.
/// </summary>
/// <remarks>
/// .NET bağlantıları (<c>aka.ms/dotnet/&lt;kanal&gt;/...</c>) her zaman o kanalın en
/// son yamasına yönlendirir; sürüm yükseldikçe güncellemek gerekmez. Algılama
/// klasörden yapılır: yeni .NET kurucuları eski <c>sharedfx</c> kayıt defteri
/// anahtarlarını artık yazmıyor. Python sürüme sabit bir adres kullanır.
/// </remarks>
public static class PrerequisitePresets
{
    /// <summary>Hazır bileşenin Builder'da gösterilecek bilgisi.</summary>
    public sealed record Preset(string Id, string Group, string Title, string Hint, Func<PrerequisiteItem> Create);

    private const string DotNetSilent = "/install /quiet /norestart";
    private const string PythonVersion = "3.14.11";

    /// <summary>Tüm hazır bileşenler, Builder'daki görünüm sırasıyla.</summary>
    public static IReadOnlyList<Preset> All { get; } =
    [
        DotNet("dotnet-desktop-10", "10", "Microsoft.WindowsDesktop.App", "windowsdesktop-runtime",
               ".NET 10 Masaüstü Çalışma Zamanı", "WPF / WinForms uygulamaları (.NET çalışma zamanını da içerir)"),
        DotNet("dotnet-desktop-9", "9", "Microsoft.WindowsDesktop.App", "windowsdesktop-runtime",
               ".NET 9 Masaüstü Çalışma Zamanı", "WPF / WinForms uygulamaları"),
        DotNet("dotnet-desktop-8", "8", "Microsoft.WindowsDesktop.App", "windowsdesktop-runtime",
               ".NET 8 Masaüstü Çalışma Zamanı (LTS)", "WPF / WinForms uygulamaları"),
        DotNet("dotnet-runtime-10", "10", "Microsoft.NETCore.App", "dotnet-runtime",
               ".NET 10 Çalışma Zamanı", "Konsol uygulamaları ve servisler"),
        DotNet("dotnet-runtime-9", "9", "Microsoft.NETCore.App", "dotnet-runtime",
               ".NET 9 Çalışma Zamanı", "Konsol uygulamaları ve servisler"),
        DotNet("aspnetcore-10", "10", "Microsoft.AspNetCore.App", "aspnetcore-runtime",
               "ASP.NET Core 10 Çalışma Zamanı", "Web uygulamaları ve API'ler"),
        DotNet("aspnetcore-9", "9", "Microsoft.AspNetCore.App", "aspnetcore-runtime",
               "ASP.NET Core 9 Çalışma Zamanı", "Web uygulamaları ve API'ler"),

        new("vcredist-x64", "Diğer", "Visual C++ 2015-2022 Yeniden Dağıtılabilir (x64)",
            "C/C++ ile derlenmiş yerel bileşenler için", () => new PrerequisiteItem
            {
                Id = "vcredist-x64",
                DisplayName = "Microsoft Visual C++ 2015-2022 (x64)",
                RegistryHive = "HKLM",
                RegistryKeyPath = @"SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64",
                RegistryValueName = "Installed",
                RegistryExpectedValue = "1",
                CheckWow6432Node = true,
                DownloadUrl = "https://aka.ms/vs/17/release/vc_redist.x64.exe",
                SilentArguments = DotNetSilent,
                RequiresAdmin = true
            }),

        new("python-3.14", "Diğer", $"Python {PythonVersion} (64 bit)",
            "Kullanıcıya kurulur, PATH'e eklenir; yönetici izni gerekmez", () => new PrerequisiteItem
            {
                Id = "python-3.14",
                DisplayName = $"Python {PythonVersion}",
                // python.org kurucusu kullanıcı kurulumunda HKCU'ya, tüm kullanıcılar
                // kurulumunda HKLM'ye yazar; ikisinden biri yeterli.
                RegistryHive = "Any",
                RegistryKeyPath = @"SOFTWARE\Python\PythonCore\3.14",
                CheckWow6432Node = false,
                DownloadUrl = $"https://www.python.org/ftp/python/{PythonVersion}/python-{PythonVersion}-amd64.exe",
                SilentArguments = "/quiet InstallAllUsers=0 PrependPath=1 Include_test=0 Include_launcher=1",
                RequiresAdmin = false
            })
    ];

    /// <summary>Kimliğe göre hazır bileşeni bulur; yoksa null.</summary>
    public static Preset? Find(string? id) =>
        All.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));

    private static Preset DotNet(
        string id, string channel, string sharedFramework, string fileStem, string title, string hint) =>
        new(id, ".NET", title, hint, () => new PrerequisiteItem
        {
            Id = id,
            DisplayName = title,
            DetectPath = $@"%ProgramFiles%\dotnet\shared\{sharedFramework}",
            DetectSubdirectoryPrefix = channel + ".",
            DownloadUrl = $"https://aka.ms/dotnet/{channel}.0/{fileStem}-win-x64.exe",
            SilentArguments = DotNetSilent,
            RequiresAdmin = true
        });
}
