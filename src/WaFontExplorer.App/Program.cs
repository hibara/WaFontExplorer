using System;
using System.Globalization;
using Avalonia;

namespace WaFontExplorer.App;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // DLL プリロード攻撃対策。Avalonia の初期化より先に呼ぶ。
        SecurityHardening.Apply();

        // Apply UI culture BEFORE Avalonia parses any XAML, so {x:Static}
        // references to Strings.* resolve in the chosen language on startup.
        ApplyCulture();
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    private static void ApplyCulture()
    {
        try
        {
            var settings = SettingsStore.LoadOrDefault();
            var choice = string.IsNullOrWhiteSpace(settings.LanguageChoice)
                ? "auto"
                : settings.LanguageChoice;

            CultureInfo culture = choice switch
            {
                "en" => CultureInfo.GetCultureInfo("en"),
                "ja" => CultureInfo.GetCultureInfo("ja"),
                _    => ResolveAuto(),
            };

            CultureInfo.DefaultThreadCurrentUICulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }
        catch
        {
            // Any failure here means we keep the OS default culture; we
            // never want startup to abort over a bad settings file.
        }
    }

    /// <summary>
    /// Auto-detect: Japanese if the OS UI culture is in the ja-* family,
    /// English otherwise. Anything we don't ship a translation for falls
    /// back to the neutral (English) resource set.
    /// </summary>
    private static CultureInfo ResolveAuto()
    {
        var os = CultureInfo.CurrentUICulture;
        if (os.TwoLetterISOLanguageName.Equals("ja", StringComparison.OrdinalIgnoreCase))
            return CultureInfo.GetCultureInfo("ja");
        return CultureInfo.GetCultureInfo("en");
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
