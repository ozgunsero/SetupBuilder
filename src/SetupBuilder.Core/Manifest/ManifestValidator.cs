using System.Text.RegularExpressions;

namespace SetupBuilder.Core.Manifest;

/// <summary>Bir doğrulama hatası (alan yolu + insan okunur mesaj).</summary>
/// <param name="Field">Hatalı alanın yolu. Örn: "Product.Version".</param>
/// <param name="Message">Kullanıcıya gösterilecek mesaj.</param>
public readonly record struct ValidationIssue(string Field, string Message)
{
    public override string ToString() => $"{Field}: {Message}";
}

/// <summary>
/// Manifest'in tutarlılığını denetler.
/// Builder tarafında "Derle" butonu bunu çağırır; Engine tarafında da
/// bozuk/elle kurcalanmış paketlere karşı ikinci savunma hattıdır.
/// </summary>
public static class ManifestValidator
{
    private static readonly Regex VersionPattern =
        new(@"^\d+(\.\d+){1,3}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// Manifest'i doğrular ve bulunan tüm sorunları döner. Boş liste = geçerli.
    /// </summary>
    public static IReadOnlyList<ValidationIssue> Validate(InstallManifest m)
    {
        ArgumentNullException.ThrowIfNull(m);
        var issues = new List<ValidationIssue>();

        // --- Şema ---
        if (m.SchemaVersion <= 0 || m.SchemaVersion > ManifestConstants.CurrentSchemaVersion)
            issues.Add(new("SchemaVersion",
                $"Desteklenmeyen şema sürümü: {m.SchemaVersion}. Beklenen: 1..{ManifestConstants.CurrentSchemaVersion}."));

        // --- Ürün ---
        if (string.IsNullOrWhiteSpace(m.Product.Name))
            issues.Add(new("Product.Name", "Uygulama adı boş olamaz."));
        if (string.IsNullOrWhiteSpace(m.Product.Publisher))
            issues.Add(new("Product.Publisher", "Yayıncı adı boş olamaz."));
        if (!VersionPattern.IsMatch(m.Product.Version ?? string.Empty))
            issues.Add(new("Product.Version", "Sürüm 1.0, 1.0.0 veya 1.0.0.0 biçiminde olmalıdır."));
        if (m.Product.ProductCode == Guid.Empty)
            issues.Add(new("Product.ProductCode", "ProductCode boş GUID olamaz; kaldırma kaydı buna bağlıdır."));
        if (!string.IsNullOrWhiteSpace(m.Product.HelpLink) &&
            !Uri.TryCreate(m.Product.HelpLink, UriKind.Absolute, out _))
            issues.Add(new("Product.HelpLink", "Geçerli bir mutlak URL girin."));

        // --- Kurulum ---
        if (string.IsNullOrWhiteSpace(m.Install.DefaultInstallPath))
            issues.Add(new("Install.DefaultInstallPath", "Varsayılan kurulum dizini boş olamaz."));
        if (string.IsNullOrWhiteSpace(m.Install.MainExecutable))
            issues.Add(new("Install.MainExecutable", "Ana çalıştırılabilir dosya seçilmelidir."));
        else if (Path.IsPathRooted(m.Install.MainExecutable))
            issues.Add(new("Install.MainExecutable",
                "Ana çalıştırılabilir dosya, kurulum dizinine göreli olmalıdır (mutlak yol olamaz)."));
        if (m.Install.RequiredDiskBytes < 0)
            issues.Add(new("Install.RequiredDiskBytes", "Gerekli disk alanı negatif olamaz."));

        // Kapsam ile hedef yol arasındaki mantıksal çelişki
        if (m.Install.Scope == InstallScope.PerUser &&
            m.Install.DefaultInstallPath.Contains(PathTokens.ProgramFiles, StringComparison.OrdinalIgnoreCase))
            issues.Add(new("Install.Scope",
                "Kullanıcıya özel kurulumda Program Files kullanılamaz; {LocalAppData} tercih edin."));

        // --- Komutlar ---
        ValidateCommands(m.Install.PostInstallCommands, "Install.PostInstallCommands", issues);
        ValidateCommands(m.Install.PreUninstallCommands, "Install.PreUninstallCommands", issues);

        // --- Ön koşullar ---
        var prereqs = m.Prerequisites ?? [];
        for (var i = 0; i < prereqs.Count; i++)
        {
            var p = prereqs[i];
            var field = $"Prerequisites[{i}]";
            if (p is null) { issues.Add(new(field, "Boş ön koşul tanımı.")); continue; }
            if (string.IsNullOrWhiteSpace(p.DisplayName) && string.IsNullOrWhiteSpace(p.Id))
                issues.Add(new(field, "Ön koşulun adı boş olamaz."));
            if (string.IsNullOrWhiteSpace(p.RegistryKeyPath) && string.IsNullOrWhiteSpace(p.DetectPath))
                issues.Add(new(field, "Ön koşulun kurulu olup olmadığı nasıl anlaşılacak? Kayıt defteri anahtarı ya da klasör verin."));
            if (!string.IsNullOrWhiteSpace(p.DownloadUrl) &&
                (!Uri.TryCreate(p.DownloadUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps))
                issues.Add(new(field, "İndirme adresi geçerli bir https adresi olmalıdır."));
        }

        // --- Güncelleme ---
        if (m.Update is { } up)
        {
            if (!string.IsNullOrWhiteSpace(up.GitHubRepository) &&
                !Regex.IsMatch(up.GitHubRepository.Trim(), @"^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$"))
                issues.Add(new("Update.GitHubRepository", "GitHub deposu \"sahip/depo\" biçiminde olmalıdır (ör. ozgunsero/SetupBuilder)."));
            if (!string.IsNullOrWhiteSpace(up.FeedUrl) && !IsHttps(up.FeedUrl))
                issues.Add(new("Update.FeedUrl", "Güncelleme akışı geçerli bir https adresi olmalıdır."));
        }

        // --- Web kurulum paketi ---
        if (!string.IsNullOrWhiteSpace(m.Payload.RemotePackageUrl))
        {
            if (!IsHttps(m.Payload.RemotePackageUrl))
                issues.Add(new("Payload.RemotePackageUrl", "Tam paketin adresi geçerli bir https adresi olmalıdır."));
            if (m.Payload.RemotePackageSha256 is not { Length: 64 } h || !h.All(Uri.IsHexDigit))
                issues.Add(new("Payload.RemotePackageSha256", "Tam paketin SHA-256 özeti eksik ya da geçersiz."));
        }

        // --- Lisans ---
        if (m.License is { } lic && string.IsNullOrWhiteSpace(lic.AssetName))
            issues.Add(new("License.AssetName", "Lisans etkinken dosya adı boş olamaz."));

        // --- Kısayol ---
        if (!string.IsNullOrWhiteSpace(m.Shortcuts.StartMenuFolderName) &&
            m.Shortcuts.StartMenuFolderName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            issues.Add(new("Shortcuts.StartMenuFolderName", "Klasör adı geçersiz karakter içeriyor."));

        // --- Arayüz ---
        if (!Regex.IsMatch(m.Ui.AccentColor ?? string.Empty, "^#[0-9A-Fa-f]{6}$"))
            issues.Add(new("Ui.AccentColor", "Vurgu rengi #RRGGBB biçiminde olmalıdır."));

        return issues;
    }

    private static void ValidateCommands(List<InstallCommand>? commands, string field, List<ValidationIssue> issues)
    {
        if (commands is null) return;
        for (var i = 0; i < commands.Count; i++)
        {
            var c = commands[i];
            if (c is null || string.IsNullOrWhiteSpace(c.FileName))
                issues.Add(new($"{field}[{i}]", "Komutun çalıştırılacak dosyası boş olamaz."));
            else if (c.TimeoutSeconds is < 1 or > 3600)
                issues.Add(new($"{field}[{i}]", "Zaman aşımı 1 ile 3600 saniye arasında olmalıdır."));
        }
    }

    private static bool IsHttps(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps;

    /// <summary>Kısayol: manifest geçerli mi?</summary>
    public static bool IsValid(InstallManifest m) => Validate(m).Count == 0;
}
