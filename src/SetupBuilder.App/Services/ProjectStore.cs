using System.Text.Json;
using System.Text.Json.Serialization;
using SetupBuilder.App.Models;

namespace SetupBuilder.App.Services;

/// <summary>.sbproj proje dosyasını okur/yazar.</summary>
/// <remarks>
/// Builder trim edilmediği için burada yansıma tabanlı serileştirme güvenlidir;
/// Engine tarafındaki kaynak üreteci zorunluluğu buraya uygulanmaz.
/// </remarks>
public static class ProjectStore
{
    public const string FileFilter = "Setup Builder projesi (*.sbproj)|*.sbproj";

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static void Save(BuilderProject project, string path)
        => File.WriteAllText(path, JsonSerializer.Serialize(project, Options));

    public static BuilderProject Load(string path)
        => JsonSerializer.Deserialize<BuilderProject>(File.ReadAllText(path), Options)
           ?? throw new InvalidDataException("Proje dosyası okunamadı.");
}
