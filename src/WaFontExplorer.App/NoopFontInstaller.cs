namespace WaFontExplorer.App;

/// <summary>
/// 何もしないフォールバック実装。<see cref="IFontInstaller.IsSupported"/> が
/// <c>false</c> なので、UI 側はインストール / アンインストール項目を非表示にする。
/// 未対応プラットフォーム（あるいは将来的にサポートを切るオプション）で使う。
/// </summary>
internal sealed class NoopFontInstaller : IFontInstaller
{
    public bool IsSupported => false;

    public FontInstallResult Install(string sourcePath, string realName, bool overwriteIfExists) =>
        new(FontInstallStatus.Failed, ErrorMessage: "Not supported on this platform.");

    public bool Uninstall(string installedPath, string realName) => false;

    public IEnumerable<string> EnumerateUserInstalledFiles() => Array.Empty<string>();
}
