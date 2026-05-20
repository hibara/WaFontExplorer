namespace WaFontExplorer.Fonts;

/// <summary>
/// Equivalent of Delphi <c>TFontProperty</c> in PK.FontList.Default.pas.
/// </summary>
public sealed record FontProperty(
    string DisplayName,
    string RealName,
    bool IsMonospace,
    bool IsJapanese,
    bool IsSymbolFont = false)
{
    public bool DisplayIsReal => DisplayName == RealName;

    public override string ToString()
    {
        var name = DisplayIsReal ? DisplayName : $"{DisplayName} / {RealName}";
        var props = new List<string>(2);
        if (IsMonospace) props.Add("Monospace");
        if (IsJapanese) props.Add("Japanese available");
        return props.Count == 0 ? name : $"{name}  ( {string.Join(", ", props)} )";
    }
}
