namespace WaFontExplorer.Fonts;

/// <summary>
/// Picks the platform-appropriate <see cref="IFontEnumerator"/>:
/// Win32 on Windows for parity with the original Delphi version,
/// Skia elsewhere.
/// </summary>
public static class FontEnumerator
{
    public static IFontEnumerator CreateDefault()
    {
        if (OperatingSystem.IsWindows())
            return new Win32FontEnumerator();

        return new SkiaFontEnumerator();
    }
}
