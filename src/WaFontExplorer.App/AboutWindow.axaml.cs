using System;
using System.Globalization;
using System.Reflection;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using WaFontExplorer.App.Resources;

namespace WaFontExplorer.App;

public partial class AboutWindow : Window
{
    private const string OriginalRepoUrl =
        "https://bitbucket.org/JunHosokawa/quickfontcomparer/src/master/";

    public AboutWindow()
    {
        AvaloniaXamlLoader.Load(this);

        var asm = Assembly.GetExecutingAssembly();
        var product = asm.GetCustomAttribute<AssemblyProductAttribute>()?.Product
                      ?? Strings.AppTitle;
        var fileVersion = asm.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version
                          ?? asm.GetName().Version?.ToString()
                          ?? "1.0.0.0";
        var copyright = asm.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright
                        ?? string.Empty;

        if (this.FindControl<TextBlock>("ProductText") is { } productText)
            productText.Text = product;

        if (this.FindControl<TextBlock>("VersionText") is { } versionText)
            versionText.Text = string.Format(
                CultureInfo.CurrentUICulture,
                Strings.AboutVersionFormat,
                fileVersion);

        if (this.FindControl<TextBlock>("CopyrightText") is { } copyrightText)
            copyrightText.Text = copyright;

        if (this.FindControl<HyperlinkButton>("HomepageLink") is { } homepageLink)
            homepageLink.Content = Strings.AboutHomepageUrl;
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();

    private async void OnHomepageClick(object? sender, RoutedEventArgs e) =>
        await LaunchAsync(Strings.AboutHomepageUrl);

    private async void OnOriginalRepoClick(object? sender, RoutedEventArgs e) =>
        await LaunchAsync(OriginalRepoUrl);

    private async System.Threading.Tasks.Task LaunchAsync(string url)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top?.Launcher is null) return;
        try
        {
            await top.Launcher.LaunchUriAsync(new Uri(url));
        }
        catch
        {
            // Best-effort: failing to launch a browser is not actionable here.
        }
    }
}
