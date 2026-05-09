using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;

namespace WaFontExplorer.App.Resources;

/// <summary>
/// Strongly-typed accessor for localized strings backed by Strings.resx /
/// Strings.ja.resx. Each property is a static get that calls Get() with
/// CallerMemberName, so adding a new key only takes one line per property.
///
/// Lookups go through the ambient CultureInfo.CurrentUICulture, which is set
/// once at startup by Program.ApplyCulture(); we do NOT support hot-swapping
/// at runtime — language changes require an app restart by design.
///
/// Missing keys fall back to the key name itself rather than throwing, so a
/// resource lookup typo is visible in the UI but never crashes the app.
/// </summary>
public static class Strings
{
    private static readonly ResourceManager s_rm = new(
        "WaFontExplorer.App.Resources.Strings",
        typeof(Strings).Assembly);

    private static string Get([CallerMemberName] string? key = null) =>
        s_rm.GetString(key!, CultureInfo.CurrentUICulture) ?? key!;

    public static string AppTitle => Get();

    public static string FileMenu => Get();
    public static string FileExportFavoritesMenuItem => Get();
    public static string FileImportFavoritesMenuItem => Get();
    public static string FileResetPreviewMenuItem => Get();
    public static string FileExitMenuItem => Get();

    public static string ExportFavoritesDialogTitle => Get();
    public static string ImportFavoritesDialogTitle => Get();
    public static string FavoritesFileTypeText => Get();

    public static string HelpMenu => Get();
    public static string HelpAboutMenuItem => Get();
    public static string HelpLanguageMenu => Get();
    public static string LanguageAuto => Get();
    public static string LanguageEnglish => Get();
    public static string LanguageJapanese => Get();

    public static string HelpThemeMenu => Get();
    public static string ThemeAuto => Get();
    public static string ThemeLight => Get();
    public static string ThemeDark => Get();

    public static string FilterLabel => Get();
    public static string FilterWatermark => Get();
    public static string ClearButton => Get();
    public static string MonospaceCheckBox => Get();
    public static string JapaneseCheckBox => Get();

    public static string SampleLabel => Get();
    public static string PresetMixed => Get();
    public static string PresetEnglishPangram => Get();
    public static string PresetIroha => Get();
    public static string PresetHiraganaAll => Get();
    public static string PresetKatakanaAll => Get();
    public static string PresetDigitsSymbols => Get();
    public static string PresetLoremIpsum => Get();
    public static string PresetCustom => Get();
    public static string SizeLabel => Get();
    public static string StyleLabel => Get();
    public static string StyleRegular => Get();
    public static string StyleBold => Get();
    public static string StyleItalic => Get();
    public static string StyleBoldItalic => Get();
    public static string ForegroundLabel => Get();
    public static string BackgroundLabel => Get();

    public static string FontCountFormat => Get();
    public static string FavoritesFormat => Get();

    public static string MetaMonospace => Get();
    public static string MetaJapaneseAvailable => Get();
    public static string MetaDroppedFont => Get();

    public static string CopyFamilyNameMenu => Get();
    public static string CopyFullNameMenu => Get();

    public static string DetailWindowTitle => Get();
    public static string UnicodeLabel => Get();
    public static string InsertButton => Get();
    public static string CloseButton => Get();

    public static string AboutWindowTitle => Get();
    public static string AboutVersionFormat => Get();
    public static string AboutHomepageUrl => Get();
    public static string AboutCreditsHeader => Get();
    public static string AboutCreditsBody => Get();
    public static string AboutOriginalProjectLabel => Get();

    public static string LangChangedTitle => Get();
    public static string LangChangedMessage => Get();
    public static string YesButton => Get();
    public static string NoButton => Get();
    public static string OkButton => Get();

    public static string MetaUserInstalledFont => Get();

    public static string InstallFontMenu => Get();
    public static string UninstallFontMenu => Get();

    public static string InstallFontConfirmTitle => Get();
    public static string InstallFontConfirmMessageFormat => Get();
    public static string UninstallFontConfirmTitle => Get();
    public static string UninstallFontConfirmMessageFormat => Get();

    public static string FontAlreadyInstalledTitle => Get();
    public static string FontAlreadyInstalledMessageFormat => Get();

    public static string FontInstallFailedTitle => Get();
    public static string FontInstallFailedMessageFormat => Get();
    public static string FontUninstallFailedTitle => Get();
    public static string FontUninstallFailedMessage => Get();
}
