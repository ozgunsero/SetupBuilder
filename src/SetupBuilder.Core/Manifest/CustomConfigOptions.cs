namespace SetupBuilder.Core.Manifest;

/// <summary>
/// Sihirbazda kullanıcıdan özel yapılandırma alanları toplayıp hedef JSON dosyasına yazan sayfa tanımı.
/// </summary>
public sealed class CustomConfigPageOptions
{
    public string PageTitle { get; set; } = "Uygulama Yapılandırması";

    public string PageSubtitle { get; set; } = "Başlangıç ayarlarını yapılandırın.";

    public string? Description { get; set; }

    public string? HelpLinkText { get; set; }

    public string? HelpLinkUrl { get; set; }

    public bool AllowSkip { get; set; } = true;

    public string SkipCheckboxText { get; set; } = "Daha sonra uygulama içinden gireceğim";

    /// <summary>Hedef JSON dosyası yolu ({AppData}, {LocalAppData}, {InstallDir} destekler).</summary>
    public string TargetJsonPath { get; set; } = string.Empty;

    /// <summary>Hedef JSON'a eklenecek sabit varsayılan anahtar-değer çiftleri.</summary>
    public Dictionary<string, string>? StaticDefaults { get; set; }

    /// <summary>Kullanıcıya gösterilecek giriş alanları.</summary>
    public List<CustomConfigField> Fields { get; set; } = [];
}

/// <summary>
/// Özel yapılandırma sayfasındaki tek bir giriş alanı.
/// </summary>
public sealed class CustomConfigField
{
    public string JsonKey { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public string? Placeholder { get; set; }

    public bool Required { get; set; } = true;

    public string? ValidationRegex { get; set; }

    public string? ValidationErrorMessage { get; set; }

    /// <summary>Doğruysa JSON değerini sayı (int64) olarak yazar.</summary>
    public bool IsInteger { get; set; }

    /// <summary>Doğruysa değeri Windows DPAPI (CurrentUser, null entropy) ile şifreleyip Base64 yazar.</summary>
    public bool ProtectWithDpapi { get; set; }
}
