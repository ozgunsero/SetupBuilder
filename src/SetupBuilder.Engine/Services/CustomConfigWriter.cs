using System.Globalization;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SetupBuilder.Core.Manifest;

namespace SetupBuilder.Engine.Services;

/// <summary>
/// Özel yapılandırma sayfasından alınan değerleri (gerekirse DPAPI ile şifreleyerek) JSON dosyasına yazar.
/// </summary>
[SupportedOSPlatform("windows")]
public static class CustomConfigWriter
{
    public static void WriteConfig(
        CustomConfigPageOptions options,
        InstallManifest manifest,
        string installPath,
        IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(values);

        if (string.IsNullOrWhiteSpace(options.TargetJsonPath))
            return;

        var expanded = PathTokens.Expand(options.TargetJsonPath, manifest)
            .Replace("{InstallDir}", installPath, StringComparison.OrdinalIgnoreCase);

        var dir = Path.GetDirectoryName(expanded);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        using var stream = new FileStream(expanded, FileMode.Create, FileAccess.Write, FileShare.None);
        using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });

        writer.WriteStartObject();

        var writtenKeys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var field in options.Fields)
        {
            if (string.IsNullOrWhiteSpace(field.JsonKey))
                continue;

            values.TryGetValue(field.JsonKey, out var rawValue);
            rawValue = (rawValue ?? string.Empty).Trim();

            if (field.IsInteger && long.TryParse(rawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var intVal))
            {
                writer.WriteNumber(field.JsonKey, intVal);
            }
            else if (field.ProtectWithDpapi)
            {
                var protectedBase64 = string.IsNullOrEmpty(rawValue)
                    ? string.Empty
                    : Convert.ToBase64String(ProtectedData.Protect(
                        Encoding.UTF8.GetBytes(rawValue),
                        optionalEntropy: null,
                        DataProtectionScope.CurrentUser));
                writer.WriteString(field.JsonKey, protectedBase64);
            }
            else
            {
                writer.WriteString(field.JsonKey, rawValue);
            }

            writtenKeys.Add(field.JsonKey);
        }

        if (options.StaticDefaults is not null)
        {
            foreach (var kv in options.StaticDefaults)
            {
                if (writtenKeys.Contains(kv.Key))
                    continue;

                if (bool.TryParse(kv.Value, out var boolVal))
                    writer.WriteBoolean(kv.Key, boolVal);
                else if (long.TryParse(kv.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var numVal))
                    writer.WriteNumber(kv.Key, numVal);
                else
                    writer.WriteString(kv.Key, kv.Value);
            }
        }

        writer.WriteEndObject();
    }
}
