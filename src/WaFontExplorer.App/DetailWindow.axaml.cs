using System.Globalization;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace WaFontExplorer.App;

public partial class DetailWindow : Window
{
    public DetailWindow()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public DetailWindow(DetailWindowViewModel vm) : this()
    {
        DataContext = vm;
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();

    private void OnInsertClick(object? sender, RoutedEventArgs e) => InsertCodepoint();

    private void OnUnicodeKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            InsertCodepoint();
            e.Handled = true;
        }
    }

    /// <summary>
    /// Parse the hex codepoint, append the character at the current caret
    /// position of <c>SampleBox</c>, and advance the caret. Mirrors the
    /// Delphi original's btnInputUnicodeClick behavior.
    /// </summary>
    private void InsertCodepoint()
    {
        if (DataContext is not DetailWindowViewModel vm) return;

        var hex = (vm.UnicodeHex ?? string.Empty).Trim();
        if (hex.Length == 0) return;
        if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var code))
            return;
        if (code < 0 || code > 0x10FFFF) return;

        var sampleBox = this.FindControl<TextBox>("SampleBox");
        if (sampleBox is null) return;

        var current = sampleBox.Text ?? string.Empty;
        var caret = sampleBox.CaretIndex;
        if (caret < 0) caret = current.Length;
        if (caret > current.Length) caret = current.Length;

        var inserted = char.ConvertFromUtf32(code);
        var next = current.Substring(0, caret) + inserted + current.Substring(caret);

        sampleBox.Text = next;
        sampleBox.CaretIndex = caret + inserted.Length;
        sampleBox.Focus();
    }
}
