namespace SetupBuilder.Core.Manifest;

/// <summary>
/// Ürün sürümlerini karşılaştırır. "1.2", "1.2.0", "v1.2.0", "1.2.0-beta.1",
/// "1.2.0+abc123" biçimlerini anlar.
/// </summary>
/// <remarks>
/// Sayısal bölümler 4 haneye kadar karşılaştırılır (eksik bölüm 0 sayılır);
/// ön sürüm etiketi ("-beta") olan sürüm, etiketsiz aynı sürümden küçüktür.
/// "+" sonrası derleme bilgisi yok sayılır.
/// </remarks>
public static class ProductVersion
{
    /// <summary>a &lt; b ise negatif, eşitse 0, a &gt; b ise pozitif.</summary>
    public static int Compare(string? a, string? b)
    {
        var (na, pa) = Parse(a);
        var (nb, pb) = Parse(b);

        for (var i = 0; i < 4; i++)
        {
            var c = na[i].CompareTo(nb[i]);
            if (c != 0) return c;
        }

        // Etiketsiz sürüm, ön sürümden büyüktür.
        if (pa.Length == 0 && pb.Length == 0) return 0;
        if (pa.Length == 0) return 1;
        if (pb.Length == 0) return -1;
        return string.Compare(pa, pb, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Metin anlamlı bir sürüm mü (en az bir sayısal bölüm)?</summary>
    public static bool IsValid(string? text)
    {
        var core = Core(text);
        return core.Length > 0 && char.IsDigit(core[0]);
    }

    /// <summary>Baştaki "v" ve "+" sonrasını atar: "v1.2.0+abc" → "1.2.0".</summary>
    public static string Normalize(string? text) => Core(text);

    private static string Core(string? text)
    {
        var s = (text ?? string.Empty).Trim();
        if (s.StartsWith('v') || s.StartsWith('V')) s = s[1..];
        var plus = s.IndexOf('+');
        if (plus >= 0) s = s[..plus];
        return s;
    }

    private static (long[] Numbers, string PreRelease) Parse(string? text)
    {
        var s = Core(text);
        var pre = string.Empty;
        var dash = s.IndexOf('-');
        if (dash >= 0)
        {
            pre = s[(dash + 1)..];
            s = s[..dash];
        }

        var numbers = new long[4];
        var parts = s.Split('.');
        for (var i = 0; i < Math.Min(4, parts.Length); i++)
        {
            var digits = new string(parts[i].TakeWhile(char.IsDigit).ToArray());
            numbers[i] = long.TryParse(digits, out var n) ? n : 0;
        }

        return (numbers, pre);
    }
}
