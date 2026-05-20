using SkiaSharp;

namespace WaFontExplorer.Fonts;

/// <summary>
/// Cross-platform font enumeration using SkiaSharp.
/// Expands each family into per-style entries (Regular / Bold / Light / Condensed ...)
/// to mirror the Delphi version's per-face listing.
/// Monospace detection: compares advance width of 'i' and 'M'.
/// Japanese detection: tests glyph coverage for hiragana (unique to Japanese).
/// </summary>
public sealed class SkiaFontEnumerator : IFontEnumerator
{
    public string Name => "Skia";

    private static readonly int[] HiraganaProbe = { 0x3042, 0x3044, 0x3046 }; // あ い う

    public IReadOnlyList<FontProperty> GetFonts()
    {
        var manager = SKFontManager.Default;
        var families = manager.GetFontFamilies();

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var list = new List<FontProperty>(families.Length * 2);

        foreach (var family in families)
        {
            if (string.IsNullOrEmpty(family)) continue;
            if (family.StartsWith('@') || family.StartsWith('$')) continue;

            using var styleSet = manager.GetFontStyles(family);
            int count = styleSet.Count;
            if (count == 0) continue;

            for (int i = 0; i < count; i++)
            {
                using var typeface = styleSet.CreateTypeface(i);
                if (typeface is null) continue;

                var fullName =
                    OpenTypeNameTable.Read(typeface, OpenTypeNameTable.NameIdFullName)
                    ?? ComposeFallbackName(family, typeface);

                if (!seen.Add(fullName)) continue;

                var isMono = DetectMonospace(typeface);
                var isJp = DetectJapanese(typeface);
                var isSymbol = DetectSymbolFont(typeface);

                list.Add(new FontProperty(family, fullName, isMono, isJp, isSymbol));
            }
        }

        list.Sort(static (a, b) =>
        {
            var c = string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
            return c != 0 ? c : string.Compare(a.RealName, b.RealName, StringComparison.OrdinalIgnoreCase);
        });
        return list;
    }

    private static string ComposeFallbackName(string family, SKTypeface typeface)
    {
        var subfamily = OpenTypeNameTable.Read(typeface, OpenTypeNameTable.NameIdSubfamily);
        if (!string.IsNullOrEmpty(subfamily))
            return $"{family} {subfamily}";

        var style = typeface.FontStyle;
        var parts = new List<string>(3) { family };
        var weight = WeightName(style.Weight);
        if (weight is not null) parts.Add(weight);
        if (style.Slant == SKFontStyleSlant.Italic) parts.Add("Italic");
        else if (style.Slant == SKFontStyleSlant.Oblique) parts.Add("Oblique");
        return string.Join(' ', parts);
    }

    private static string? WeightName(int weight) => weight switch
    {
        100 => "Thin",
        200 => "ExtraLight",
        300 => "Light",
        400 => null, // Regular: omit
        500 => "Medium",
        600 => "SemiBold",
        700 => "Bold",
        800 => "ExtraBold",
        900 => "Black",
        _ => $"W{weight}",
    };

    private static bool DetectMonospace(SKTypeface typeface)
    {
        using var font = new SKFont(typeface, 16f);
        if (font.GetGlyph('i') == 0 || font.GetGlyph('M') == 0) return false;

        var wi = font.MeasureText("i");
        var wM = font.MeasureText("M");
        return Math.Abs(wi - wM) < 0.01f;
    }

    private static bool DetectJapanese(SKTypeface typeface)
    {
        foreach (var cp in HiraganaProbe)
        {
            if (typeface.GetGlyph(cp) != 0) return true;
        }
        return false;
    }

    // OS/2 テーブルの sFamilyClass (offset 30, int16 big-endian) の上位バイトが
    // 12 のものは "Symbolic" 分類。Wingdings / Webdings / Symbol 等が該当し、
    // ASCII にアイコングリフが割り当てられているためファミリー名そのままだと判読不能。
    // <see href="https://learn.microsoft.com/typography/opentype/spec/ibmfc"/>
    private const uint Os2Tag = 0x4F532F32; // "OS/2"
    private const byte FamilyClassSymbolic = 12;

    private static bool DetectSymbolFont(SKTypeface typeface)
    {
        var data = typeface.GetTableData(Os2Tag);
        if (data is null || data.Length < 32) return false;
        // sFamilyClass big-endian. 高位バイトがファミリー分類。
        return data[30] == FamilyClassSymbolic;
    }
}
