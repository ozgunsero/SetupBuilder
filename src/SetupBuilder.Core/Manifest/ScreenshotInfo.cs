namespace SetupBuilder.Core.Manifest;

/// <summary>
/// Sihirbazın tanıtım sayfasında gösterilecek tek bir ekran görüntüsü.
/// </summary>
/// <remarks>
/// Görsellerin kendisi arşivde <c>assets/</c> altında durur; burada yalnızca
/// dosya adı tutulur. Builder, ad çakışmasını önlemek için dosya adlarının
/// başına sıra numarası ekler (ör. <c>shot01_ana-ekran.png</c>).
/// </remarks>
public sealed class ScreenshotInfo
{
    /// <summary>Arşivde "assets/" altındaki dosya adı.</summary>
    public string AssetName { get; set; } = string.Empty;

    /// <summary>Görselin altında gösterilecek kısa açıklama (opsiyonel).</summary>
    public string? Caption { get; set; }
}
