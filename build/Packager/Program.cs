using SetupBuilder.Core.Manifest;
using SetupBuilder.Core.Payload;

string? sourceDir = null;
string? enginePath = null;
string? outputPath = null;
string version = "1.0.0";
string? iconPath = null;
string? uninstallIconPath = null;

for (int i = 0; i < args.Length; i++)
{
    string arg = args[i];
    string? NextValue() => i + 1 < args.Length ? args[++i] : null;

    switch (arg)
    {
        case "--source":
            sourceDir = NextValue();
            break;
        case "--engine":
            enginePath = NextValue();
            break;
        case "--output":
            outputPath = NextValue();
            break;
        case "--version":
            version = NextValue() ?? version;
            break;
        case "--icon":
            iconPath = NextValue();
            break;
        case "--uninstall-icon":
            uninstallIconPath = NextValue();
            break;
        default:
            Console.Error.WriteLine($"Bilinmeyen parametre: {arg}");
            return 2;
    }
}

if (string.IsNullOrWhiteSpace(sourceDir) ||
    string.IsNullOrWhiteSpace(enginePath) ||
    string.IsNullOrWhiteSpace(outputPath))
{
    Console.Error.WriteLine("Kullanım: Packager --source <dir> --engine <exe> --output <exe> [--version <ver>] [--icon <ico>] [--uninstall-icon <ico>]");
    return 2;
}

var assets = new List<PayloadAsset>();
string? iconAssetName = null;
string? uninstallIconAssetName = null;

if (!string.IsNullOrWhiteSpace(iconPath))
{
    if (!File.Exists(iconPath))
    {
        Console.Error.WriteLine($"İkon dosyası bulunamadı: {iconPath}");
        return 2;
    }
    iconAssetName = "app.ico";
    assets.Add(new PayloadAsset(iconAssetName, Path.GetFullPath(iconPath)));
}

if (!string.IsNullOrWhiteSpace(uninstallIconPath))
{
    if (!File.Exists(uninstallIconPath))
    {
        Console.Error.WriteLine($"Kaldırma ikonu bulunamadı: {uninstallIconPath}");
        return 2;
    }
    uninstallIconAssetName = "uninstall.ico";
    assets.Add(new PayloadAsset(uninstallIconAssetName, Path.GetFullPath(uninstallIconPath)));
}

var manifest = new InstallManifest
{
    Product = new ProductInfo
    {
        Name = "SetupBuilder",
        Publisher = "Ozgun Sero",
        Version = version,
        ProductCode = Guid.Parse("7e4c9a12-5b8d-4f31-9a6e-2c1d8f4e3b90"),
        Description = "Custom Installer & Setup Builder",
        HelpLink = "https://github.com/ozgunsero/SetupBuilder",
        IconAssetName = iconAssetName,
        UninstallIconAssetName = uninstallIconAssetName,
    },
    Install = new InstallOptions
    {
        DefaultInstallPath = @"{ProgramFiles}\Ozgun Sero\SetupBuilder",
        AllowUserPathChange = true,
        MainExecutable = "SetupBuilder.exe",
        Scope = InstallScope.PerMachine,
        Architecture = TargetArchitecture.X64,
        RegisterInAddRemovePrograms = true,
        CreateUninstaller = true,
        CreateUninstallShortcut = true,
        OfferRunAfterInstall = true,
        AllowOverwriteExisting = true,
        AllowPortableMode = true,
    },
    Shortcuts = new ShortcutOptions
    {
        OfferDesktopShortcut = true,
        DesktopShortcutDefaultChecked = true,
        OfferStartMenuShortcut = true,
        StartMenuShortcutDefaultChecked = true,
        StartMenuFolderName = "SetupBuilder",
        ShortcutDisplayName = "SetupBuilder",
    },
    Ui = new UiOptions
    {
        WindowTitle = "SetupBuilder Kurulumu",
        AccentColor = "#0078D4",
        Language = "tr",
    },
    Payload = new PayloadInfo
    {
        Compression = CompressionMethod.Brotli,
    },
};

var request = new PayloadBuildRequest
{
    Manifest = manifest,
    SourceDirectory = Path.GetFullPath(sourceDir),
    EngineTemplatePath = Path.GetFullPath(enginePath),
    OutputSetupPath = Path.GetFullPath(outputPath),
    Assets = assets,
};

try
{
    var result = PayloadWriter.Build(request);
    Console.WriteLine($"SetupPath       : {result.SetupPath}");
    Console.WriteLine($"FileCount       : {result.FileCount}");
    Console.WriteLine($"TotalSetupBytes : {result.TotalSetupBytes}");
    Console.WriteLine($"Sha256Hex       : {result.Sha256Hex}");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Paketleme hatası: {ex.Message}");
    return 1;
}
