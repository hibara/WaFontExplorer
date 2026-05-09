using Avalonia.Media;
using WaFontExplorer.Fonts;

namespace WaFontExplorer.App;

/// <summary>
/// Independent snapshot for the detail window. Pulls font + preview settings
/// from the main view model at open time but does not write back, so editing
/// the sample text or codepoint here doesn't disturb the main list.
/// </summary>
public sealed class DetailWindowViewModel : ViewModelBase
{
    private string _sampleText;
    private string _unicodeHex = string.Empty;

    public FontProperty Property { get; }
    public FontFamily Family { get; }
    public double FontSize { get; }
    public double PreviewLineHeight { get; }
    public FontWeight PreviewFontWeight { get; }
    public FontStyle PreviewFontStyle { get; }
    public IBrush PreviewForeground { get; }
    public IBrush PreviewBackground { get; }

    // Reuse FontItemViewModel.DisplayDescription so the title here matches
    // exactly what the user sees in the main list (including localized
    // metadata).
    public string FontDescription { get; }

    public string SampleText
    {
        get => _sampleText;
        set => Set(ref _sampleText, value);
    }

    public string UnicodeHex
    {
        get => _unicodeHex;
        set => Set(ref _unicodeHex, value);
    }

    public DetailWindowViewModel(FontItemViewModel item, MainWindowViewModel owner)
    {
        Property = item.Property;
        Family = item.Family;
        FontSize = owner.FontSize;
        PreviewLineHeight = owner.FontSize * MainWindowViewModel.PreviewLineHeightFactor;
        PreviewFontWeight = owner.PreviewFontWeight;
        PreviewFontStyle = owner.PreviewFontStyle;
        PreviewForeground = new SolidColorBrush(owner.PreviewForegroundColor);
        PreviewBackground = new SolidColorBrush(owner.PreviewBackgroundColor);
        FontDescription = item.DisplayDescription;
        _sampleText = owner.SampleText;
    }
}
