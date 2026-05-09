namespace WaFontExplorer.App;

/// <summary>
/// <see cref="IFontInstaller.Install"/> の結果ステータス。
/// </summary>
public enum FontInstallStatus
{
    /// <summary>新しくインストールされた。</summary>
    Installed,
    /// <summary>
    /// 同一ファイル名のフォントが既に per-user 領域に存在する。
    /// UI 側で確認ダイアログを出した上で <c>overwriteIfExists=true</c> で再呼び出しすると
    /// 上書きインストールできる。
    /// </summary>
    AlreadyExists,
    /// <summary>処理に失敗した。<see cref="FontInstallResult.ErrorMessage"/> を参照。</summary>
    Failed,
}

/// <summary>
/// <see cref="IFontInstaller.Install"/> の戻り値。
/// 成功時は <see cref="InstalledPath"/> に実際にインストールされた絶対パスが入る
/// （アンインストール時はこのパスを使って識別する）。
/// </summary>
public sealed record FontInstallResult(
    FontInstallStatus Status,
    string? InstalledPath = null,
    string? ErrorMessage = null);

/// <summary>
/// per-user スコープでフォントのインストール / アンインストールを行う抽象。
/// プラットフォーム毎に実装を切り替える（<see cref="FontInstallerFactory.Create"/>）。
/// システム全体 (HKLM / <c>C:\Windows\Fonts\</c> など) は対象外。
/// </summary>
public interface IFontInstaller
{
    /// <summary>
    /// このプラットフォームで per-user インストールがサポートされているか。
    /// <c>false</c> の場合、UI 上のインストール / アンインストール項目は非表示にする。
    /// </summary>
    bool IsSupported { get; }

    /// <summary>
    /// <paramref name="sourcePath"/> のフォントファイルを per-user 領域にインストールする。
    /// </summary>
    /// <param name="sourcePath">インストール元のフォントファイルへの絶対パス。</param>
    /// <param name="realName">フォントの RealName (FullName)。Windows ではレジストリキーに使う。</param>
    /// <param name="overwriteIfExists">
    /// 同名ファイルが既にインストール済みの場合に上書きするかどうか。
    /// <c>false</c> なら <see cref="FontInstallStatus.AlreadyExists"/> を返して中止する。
    /// </param>
    FontInstallResult Install(string sourcePath, string realName, bool overwriteIfExists);

    /// <summary>
    /// <see cref="Install"/> がかつて返したパスを指定して、per-user 領域から削除する。
    /// per-user フォルダ配下以外のパスを渡された場合は安全側で <c>false</c> を返す。
    /// </summary>
    bool Uninstall(string installedPath, string realName);

    /// <summary>
    /// per-user フォントフォルダ内に現在存在するフォントファイルの絶対パスを列挙する。
    /// 起動時の自動スキャンで「アプリの台帳には載っていないが OS には存在する」フォントを
    /// 拾い直すために使う（旧バージョンの不整合や手動コピーで発生した orphan の救済）。
    /// 未対応プラットフォームでは空シーケンスを返す。
    /// </summary>
    IEnumerable<string> EnumerateUserInstalledFiles();
}
