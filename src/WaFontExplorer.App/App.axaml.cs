using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;

namespace WaFontExplorer.App;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        // D&D で読み込む未インストールフォントを描画するためのコレクションを
        // FontManager に登録する。FontManager.Current は Avalonia の初期化が
        // 終わって以降でないと取れないので、ここ（OnFrameworkInitializationCompleted）
        // が最も早い妥当な登録ポイント。MainWindow 構築前に呼んでおく。
        FontManager.Current.AddFontCollection(DroppedFontCollection.Instance);

        // 永続化済みのテーマ選択を、MainWindow 構築前にここで適用しておく。
        // OnFrameworkInitializationCompleted より遅らせると初期描画でフラッシュが
        // 出るため。MainWindow 側でも同じ設定ファイルを読み直すが、Json をもう
        // 一度パースする程度のコストなのでその二重ロードは許容する。
        var settings = SettingsStore.LoadOrDefault();
        RequestedThemeVariant = ParseThemeVariant(settings.ThemeChoice);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }
        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// "auto" / "light" / "dark" を <see cref="ThemeVariant"/> に対応付ける。
    /// 認識できない値は OS 追従 (<see cref="ThemeVariant.Default"/>) として扱う。
    /// </summary>
    internal static ThemeVariant ParseThemeVariant(string? choice) => choice switch
    {
        "light" => ThemeVariant.Light,
        "dark" => ThemeVariant.Dark,
        _ => ThemeVariant.Default,
    };
}
