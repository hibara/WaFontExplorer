namespace WaFontExplorer.Fonts;

/// <summary>
/// Equivalent of Delphi <c>IFontList</c>. Implementations enumerate all
/// installed fonts and classify them (monospace / Japanese-capable).
/// </summary>
public interface IFontEnumerator
{
    /// <summary>Short name identifying the implementation (e.g. "Skia", "Win32").</summary>
    string Name { get; }

    /// <summary>Returns a sorted, deduplicated list of fonts.</summary>
    IReadOnlyList<FontProperty> GetFonts();
}
