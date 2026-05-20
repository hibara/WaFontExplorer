using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace WaFontExplorer.Fonts;

/// <summary>
/// Verification implementation that mirrors PK.FontList.Win.pas exactly:
/// uses GDI EnumFontFamiliesExW, skips raster and '@'/'$' prefixed faces,
/// classifies monospace via lfPitchAndFamily &amp; FIXED_PITCH and Japanese via
/// elfScript containing "日本".
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Win32FontEnumerator : IFontEnumerator
{
    private const int LF_FACESIZE = 32;
    private const int LF_FULLFACESIZE = 64;

    private const byte DEFAULT_CHARSET = 1;
    private const byte SYMBOL_CHARSET = 2;
    private const byte FIXED_PITCH = 1;

    private const uint RASTER_FONTTYPE = 0x0001;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct LOGFONTW
    {
        public int lfHeight;
        public int lfWidth;
        public int lfEscapement;
        public int lfOrientation;
        public int lfWeight;
        public byte lfItalic;
        public byte lfUnderline;
        public byte lfStrikeOut;
        public byte lfCharSet;
        public byte lfOutPrecision;
        public byte lfClipPrecision;
        public byte lfQuality;
        public byte lfPitchAndFamily;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = LF_FACESIZE)]
        public string lfFaceName;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ENUMLOGFONTEXW
    {
        public LOGFONTW elfLogFont;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = LF_FULLFACESIZE)]
        public string elfFullName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = LF_FACESIZE)]
        public string elfStyle;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = LF_FACESIZE)]
        public string elfScript;
    }

    private delegate int EnumFontFamExProc(
        IntPtr lpelfe,
        IntPtr lpntme,
        uint fontType,
        IntPtr lParam);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern int EnumFontFamiliesExW(
        IntPtr hdc,
        ref LOGFONTW lpLogfont,
        EnumFontFamExProc lpEnumFontFamExProc,
        IntPtr lParam,
        uint dwFlags);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    public string Name => "Win32";

    public IReadOnlyList<FontProperty> GetFonts()
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Win32FontEnumerator requires Windows.");

        var collected = new List<FontProperty>(512);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        var dc = GetDC(IntPtr.Zero);
        try
        {
            var lf = new LOGFONTW
            {
                lfCharSet = DEFAULT_CHARSET,
                lfFaceName = string.Empty,
            };

            int Callback(IntPtr lpelfe, IntPtr lpntme, uint fontType, IntPtr lParam)
            {
                if ((fontType & RASTER_FONTTYPE) != 0) return 1;

                var elfex = Marshal.PtrToStructure<ENUMLOGFONTEXW>(lpelfe);
                var faceName = elfex.elfLogFont.lfFaceName ?? string.Empty;
                if (faceName.Length == 0) return 1;
                if (faceName[0] == '@' || faceName[0] == '$') return 1;

                var fullName = elfex.elfFullName ?? faceName;
                if (!seen.Add(fullName)) return 1;

                var isMono = (elfex.elfLogFont.lfPitchAndFamily & FIXED_PITCH) != 0;
                var isJapanese = (elfex.elfScript ?? string.Empty).Contains("日本", StringComparison.Ordinal);
                // Wingdings / Symbol / Webdings 等の "シンボルフォント" は ASCII 部分が
                // アイコンに置き換わっているため、ファミリー名そのまま描画すると判読不能。
                // GDI 的には lfCharSet == SYMBOL_CHARSET (=2) で識別できる。
                var isSymbol = elfex.elfLogFont.lfCharSet == SYMBOL_CHARSET;

                collected.Add(new FontProperty(faceName, fullName, isMono, isJapanese, isSymbol));
                return 1;
            }

            EnumFontFamiliesExW(dc, ref lf, Callback, IntPtr.Zero, 0);
        }
        finally
        {
            ReleaseDC(IntPtr.Zero, dc);
        }

        collected.Sort(static (a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));
        return collected;
    }
}
