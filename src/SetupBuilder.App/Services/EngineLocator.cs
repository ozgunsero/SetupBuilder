namespace SetupBuilder.App.Services;

/// <summary>
/// Derlenmiş <c>InstallerEngine.exe</c> şablonunu otomatik bulur.
/// </summary>
/// <remarks>
/// Builder üç farklı şekilde çalıştırılabilir; üçünde de şablonun bulunması gerekir:
///
///   1. Yayınlanmış exe olarak (artifacts\builder\SetupBuilder.exe)
///      -> şablon exe'nin YANINA kopyalanır
///   2. "dotnet run" ile (src\SetupBuilder.App\bin\...)
///      -> solution kökü bulunup artifacts\engine altına bakılır
///   3. Visual Studio'dan F5 ile
///      -> aynı şekilde solution kökü üzerinden
///
/// Aday listesi sırayla denenir; ilk bulunan kazanır.
/// </remarks>
public static class EngineLocator
{
    private const string EngineFileName = "InstallerEngine.exe";

    /// <summary>Şablonu bulur; bulamazsa null döner.</summary>
    public static string? Locate()
    {
        foreach (var candidate in EnumerateCandidates())
            if (File.Exists(candidate)) return Path.GetFullPath(candidate);

        // --- 3) Tek EXE taşınabilir sürüm: exe'ye gömülü şablon ---
        return EmbeddedBundleExtractor.GetEnginePath();
    }

    private static IEnumerable<string> EnumerateCandidates()
    {
        var appDir = AppContext.BaseDirectory;

        // --- 1) Builder exe'sinin yanında (yayınlanmış senaryo) ---
        yield return Path.Combine(appDir, EngineFileName);
        yield return Path.Combine(appDir, "engine", EngineFileName);

        // --- 2) Solution kökünü yukarı doğru arayarak bul ---
        var directory = new DirectoryInfo(appDir);
        for (var depth = 0; depth < 8 && directory is not null; depth++, directory = directory.Parent)
        {
            if (!File.Exists(Path.Combine(directory.FullName, "SetupBuilder.sln"))) continue;

            var root = directory.FullName;

            // build\publish-engine.ps1 ve KUR.bat buraya yayınlar
            foreach (var rid in new[] { "win-x64", "win-arm64", "win-x86" })
                yield return Path.Combine(root, "artifacts", "engine", rid, EngineFileName);

            // Elle "dotnet publish" yapılmışsa proje çıktısı da denenir
            yield return Path.Combine(root, "src", "SetupBuilder.Engine", "bin", "Release",
                                      "net10.0-windows", "win-x64", "publish", EngineFileName);
            yield return Path.Combine(root, "src", "SetupBuilder.Engine", "bin", "Release",
                                      "net10.0-windows", "win-x64", EngineFileName);
            yield return Path.Combine(root, "src", "SetupBuilder.Engine", "bin", "Debug",
                                      "net10.0-windows", "win-x64", EngineFileName);

            break;
        }
    }
}
