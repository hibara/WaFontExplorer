using System.Buffers.Binary;
using System.Text;
using SkiaSharp;

namespace WaFontExplorer.Fonts;

/// <summary>
/// Minimal OpenType 'name' table reader. Used to recover human-readable
/// face names (Full Font Name / Subfamily Name) from an SKTypeface.
/// </summary>
internal static class OpenTypeNameTable
{
    // Big-endian 4-CC for "name".
    private const uint NameTag = 0x6E616D65;

    // NameIDs (OpenType spec).
    public const ushort NameIdFamily = 1;
    public const ushort NameIdSubfamily = 2;
    public const ushort NameIdFullName = 4;
    public const ushort NameIdPostScript = 6;

    // Platform / language codes we prefer (Windows English first, then Mac English).
    private const ushort PlatformWindows = 3;
    private const ushort PlatformMac = 1;
    private const ushort WindowsEnglishUS = 0x0409;
    private const ushort MacEnglish = 0;

    /// <summary>
    /// Reads the requested NameID. Picks the first available entry in this order:
    /// preferred Windows LCID → Windows English → Mac English → any match.
    /// Returns null if the table or record is missing.
    /// </summary>
    /// <param name="preferredWindowsLanguageId">
    /// Optional Windows language ID (LCID) to prefer over English. Useful so that
    /// a D&amp;D-loaded font reports the same locale-best name that GDI returns
    /// from <c>EnumFontFamiliesExW</c> on a non-English Windows install
    /// (e.g. 0x0411 on Japanese Windows yields "りいクッキー R" instead of "RiiCookieRt").
    /// Pass <c>null</c> to keep the legacy English-only behavior.
    /// </param>
    public static string? Read(
        SKTypeface typeface, ushort nameId, ushort? preferredWindowsLanguageId = null)
    {
        var data = typeface.GetTableData(NameTag);
        if (data is null || data.Length < 6) return null;

        ReadOnlySpan<byte> bytes = data;
        ushort count = BinaryPrimitives.ReadUInt16BigEndian(bytes[2..]);
        ushort stringOffset = BinaryPrimitives.ReadUInt16BigEndian(bytes[4..]);

        const int recordSize = 12;
        var recordsStart = 6;
        if (bytes.Length < recordsStart + count * recordSize) return null;

        // Treat preferred==English the same as no preference (avoids picking the
        // English entry twice and lets the existing fallback chain do its job).
        bool hasPreferred = preferredWindowsLanguageId.HasValue
            && preferredWindowsLanguageId.Value != WindowsEnglishUS;
        ushort preferredLcid = preferredWindowsLanguageId ?? 0;

        string? winPreferred = null;
        string? winEnglish = null;
        string? macEnglish = null;
        string? anyMatch = null;

        for (int i = 0; i < count; i++)
        {
            var r = bytes.Slice(recordsStart + i * recordSize, recordSize);
            ushort platformId = BinaryPrimitives.ReadUInt16BigEndian(r);
            ushort encodingId = BinaryPrimitives.ReadUInt16BigEndian(r[2..]);
            ushort languageId = BinaryPrimitives.ReadUInt16BigEndian(r[4..]);
            ushort recNameId = BinaryPrimitives.ReadUInt16BigEndian(r[6..]);
            ushort length = BinaryPrimitives.ReadUInt16BigEndian(r[8..]);
            ushort offset = BinaryPrimitives.ReadUInt16BigEndian(r[10..]);

            if (recNameId != nameId) continue;

            int absOffset = stringOffset + offset;
            if (absOffset < 0 || absOffset + length > bytes.Length) continue;

            var raw = bytes.Slice(absOffset, length);
            var decoded = Decode(platformId, encodingId, raw);
            if (decoded is null) continue;

            if (hasPreferred && platformId == PlatformWindows && languageId == preferredLcid)
                winPreferred ??= decoded;
            else if (platformId == PlatformWindows && languageId == WindowsEnglishUS)
                winEnglish ??= decoded;
            else if (platformId == PlatformMac && languageId == MacEnglish)
                macEnglish ??= decoded;
            else
                anyMatch ??= decoded;
        }

        return winPreferred ?? winEnglish ?? macEnglish ?? anyMatch;
    }

    /// <summary>
    /// Returns the requested NameID strictly for the given Windows language ID.
    /// Returns <c>null</c> if no record for that LCID exists. Used by callers
    /// that need to align with GDI's locale-best behavior (e.g. picking
    /// "りいクッキー R" from NameID 1 when NameID 4 only has English).
    /// </summary>
    public static string? ReadLocalized(SKTypeface typeface, ushort nameId, ushort windowsLanguageId)
    {
        var data = typeface.GetTableData(NameTag);
        if (data is null || data.Length < 6) return null;

        ReadOnlySpan<byte> bytes = data;
        ushort count = BinaryPrimitives.ReadUInt16BigEndian(bytes[2..]);
        ushort stringOffset = BinaryPrimitives.ReadUInt16BigEndian(bytes[4..]);

        const int recordSize = 12;
        var recordsStart = 6;
        if (bytes.Length < recordsStart + count * recordSize) return null;

        for (int i = 0; i < count; i++)
        {
            var r = bytes.Slice(recordsStart + i * recordSize, recordSize);
            ushort platformId = BinaryPrimitives.ReadUInt16BigEndian(r);
            ushort encodingId = BinaryPrimitives.ReadUInt16BigEndian(r[2..]);
            ushort languageId = BinaryPrimitives.ReadUInt16BigEndian(r[4..]);
            ushort recNameId = BinaryPrimitives.ReadUInt16BigEndian(r[6..]);
            ushort length = BinaryPrimitives.ReadUInt16BigEndian(r[8..]);
            ushort offset = BinaryPrimitives.ReadUInt16BigEndian(r[10..]);

            if (recNameId != nameId) continue;
            if (platformId != PlatformWindows || languageId != windowsLanguageId) continue;

            int absOffset = stringOffset + offset;
            if (absOffset < 0 || absOffset + length > bytes.Length) continue;

            return Decode(platformId, encodingId, bytes.Slice(absOffset, length));
        }

        return null;
    }

    private static string? Decode(ushort platformId, ushort encodingId, ReadOnlySpan<byte> raw)
    {
        // Windows / Unicode platforms use UTF-16BE.
        if (platformId == PlatformWindows || platformId == 0)
            return Encoding.BigEndianUnicode.GetString(raw);

        // Mac platform with Roman encoding (encodingId=0) is MacRoman; close enough to ASCII for names.
        if (platformId == PlatformMac && encodingId == 0)
            return Encoding.ASCII.GetString(raw);

        // Best-effort fallback: try UTF-16BE, then ASCII.
        try { return Encoding.BigEndianUnicode.GetString(raw); }
        catch { return Encoding.ASCII.GetString(raw); }
    }
}
