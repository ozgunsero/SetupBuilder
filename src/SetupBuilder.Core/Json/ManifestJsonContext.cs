using System.Text.Json;
using System.Text.Json.Serialization;
using SetupBuilder.Core.Install;
using SetupBuilder.Core.Manifest;

namespace SetupBuilder.Core.Json;

/// <summary>
/// System.Text.Json kaynak üreteci (source generator) bağlamı.
/// </summary>
/// <remarks>
/// Installer Engine tek dosya olarak yayınlandığı ve gelecekte trim edilebileceği için
/// yansıma tabanlı (reflection) serileştirmeye güvenmiyoruz. Bu bağlam sayesinde
/// serileştirme kodu derleme zamanında üretilir; modeller budanmaz.
/// </remarks>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(InstallManifest))]
[JsonSerializable(typeof(InstallationRecord))]
[JsonSerializable(typeof(PrerequisiteItem))]
[JsonSerializable(typeof(CustomConfigPageOptions))]
[JsonSerializable(typeof(CustomConfigField))]
[JsonSerializable(typeof(Dictionary<string, string>))]
public partial class ManifestJsonContext : JsonSerializerContext
{
}

/// <summary>Manifest ve kurulum envanteri için tek okuma/yazma giriş noktası.</summary>
public static class ManifestSerializer
{
    /// <summary>Manifest'i biçimlendirilmiş JSON metnine çevirir.</summary>
    public static string Serialize(InstallManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        return JsonSerializer.Serialize(manifest, ManifestJsonContext.Default.InstallManifest);
    }

    /// <summary>JSON metninden manifest üretir.</summary>
    /// <exception cref="InvalidDataException">JSON bozuk veya boş ise.</exception>
    public static InstallManifest Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new InvalidDataException("manifest.json boş.");

        try
        {
            return JsonSerializer.Deserialize(json, ManifestJsonContext.Default.InstallManifest)
                   ?? throw new InvalidDataException("manifest.json çözümlenemedi.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("manifest.json geçersiz biçimde: " + ex.Message, ex);
        }
    }

    /// <summary>Kurulum envanterini JSON'a çevirir.</summary>
    public static string SerializeRecord(InstallationRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return JsonSerializer.Serialize(record, ManifestJsonContext.Default.InstallationRecord);
    }

    /// <summary>JSON'dan kurulum envanterini çözer.</summary>
    public static InstallationRecord DeserializeRecord(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new InvalidDataException("install.log.json boş.");

        try
        {
            return JsonSerializer.Deserialize(json, ManifestJsonContext.Default.InstallationRecord)
                   ?? throw new InvalidDataException("install.log.json çözümlenemedi.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("install.log.json geçersiz biçimde: " + ex.Message, ex);
        }
    }

    /// <summary>Akıştan manifest okur (arşiv girdisi için kullanışlı).</summary>
    public static InstallManifest Deserialize(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var reader = new StreamReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        return Deserialize(reader.ReadToEnd());
    }
}
