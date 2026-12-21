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
    private const string NodeVersion = "26.15.1";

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

        new("dotnet-framework-48", "Diğer", ".NET Framework 4.8",
            "Eski .NET Framework uygulamaları (Windows 10 1903+ / 11'de zaten var)", () => new PrerequisiteItem
            {
                Id = "dotnet-framework-48",
                DisplayName = ".NET Framework 4.8",
                RegistryHive = "HKLM",
                RegistryKeyPath = @"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full",
                RegistryValueName = "Release",
                RegistryMinimumValue = "528040",   // 4.8
                CheckWow6432Node = false,
                DownloadUrl = "https://go.microsoft.com/fwlink/?linkid=2088631",
                SilentArguments = "/q /norestart",
                RequiresAdmin = true
            }),

        new("webview2", "Diğer", "Microsoft Edge WebView2 Çalışma Zamanı",
            "WebView2 / web içeriği gösteren masaüstü uygulamaları (Windows 11'de çoğunlukla var)", () => new PrerequisiteItem
            {
                Id = "webview2",
                DisplayName = "Microsoft Edge WebView2 Runtime",
                // Makineye kurulumda HKLM (WOW6432Node), kullanıcıya kurulumda HKCU.
                RegistryHive = "Any",
                RegistryKeyPath = @"SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}",
                RegistryValueName = "pv",
                RegistryMinimumValue = "1.0",
                CheckWow6432Node = true,
                DownloadUrl = "https://go.microsoft.com/fwlink/p/?LinkId=2124703",
                SilentArguments = "/silent /install",
                RequiresAdmin = true
            }),

        new("directx-june2010", "Diğer", "DirectX Son Kullanıcı Çalışma Zamanı (Haziran 2010)",
            "Eski oyunlar ve D3DX9/10/11, XAudio2 2.7 kullanan uygulamalar", () => new PrerequisiteItem
            {
                Id = "directx-june2010",
                DisplayName = "DirectX End-User Runtime",
                DetectPath = @"%SystemRoot%\System32\d3dx9_43.dll",
                DownloadUrl = "https://download.microsoft.com/download/1/7/1/1718CCC4-6315-4D8E-9543-8E28A4E18C4C/dxwebsetup.exe",
                SilentArguments = "/Q",
                RequiresAdmin = true
            }),

        new("nodejs-lts", "Diğer", $"Node.js {NodeVersion} LTS (64 bit)",
            "Node.js ile çalışan uygulamalar ve araçlar", () => new PrerequisiteItem
            {
                Id = "nodejs-lts",
                DisplayName = $"Node.js {NodeVersion}",
                DetectPath = @"%ProgramFiles%\nodejs\node.exe",
                DownloadUrl = $"https://nodejs.org/dist/v{NodeVersion}/node-v{NodeVersion}-x64.msi",
                IsMsi = true,
                SilentArguments = "/qn /norestart",
                RequiresAdmin = true
            }),

        Java("21"),
        Java("25"),

        Python("3.13", "3.13.17"),
        Python("3.14", "3.14.11"),
        Python("3.15", "3.15.3"),    ];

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

    /// <summary>Eclipse Temurin JRE (LTS); Adoptium adresi her zaman o sürümün en son yamasını verir.</summary>
    private static Preset Java(string major) =>
        new($"java-{major}", "Java", $"Java {major} (Eclipse Temurin JRE, LTS)",
            "Java uygulamaları; JAVA_HOME ve PATH ayarlanır", () => new PrerequisiteItem
            {
                Id = $"java-{major}",
                DisplayName = $"Eclipse Temurin JRE {major}",
                DetectPath = @"%ProgramFiles%\Eclipse Adoptium",
                DetectSubdirectoryPrefix = $"jre-{major}.",
                DownloadUrl = $"https://api.adoptium.net/v3/installer/latest/{major}/ga/windows/x64/jre/hotspot/normal/eclipse",
                IsMsi = true,
                SilentArguments = "/qn /norestart ADDLOCAL=FeatureMain,FeatureEnvironment,FeatureJarFileRunWith,FeatureJavaHome",
                RequiresAdmin = true
            });

    /// <summary>python.org kurucusu; kullanıcıya kurulur, yönetici gerekmez.</summary>
    private static Preset Python(string minor, string version) =>
        new($"python-{minor}", "Python", $"Python {version} (64 bit)",
            "Kullanıcıya kurulur, PATH'e eklenir; yönetici izni gerekmez", () => new PrerequisiteItem
            {
                Id = $"python-{minor}",
                DisplayName = $"Python {version}",
                // Kullanıcı kurulumunda HKCU'ya, tüm kullanıcılar kurulumunda HKLM'ye yazar; ikisinden biri yeterli.
                RegistryHive = "Any",
                RegistryKeyPath = $@"SOFTWARE\Python\PythonCore\{minor}",
                CheckWow6432Node = false,
                DownloadUrl = $"https://www.python.org/ftp/python/{version}/python-{version}-amd64.exe",
                SilentArguments = "/quiet InstallAllUsers=0 PrependPath=1 Include_test=0 Include_launcher=1",
                RequiresAdmin = false
            });
}