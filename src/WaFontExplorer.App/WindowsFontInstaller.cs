using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace WaFontExplorer.App;

/// <summary>
/// Windows での per-user フォントインストール実装。
///
/// インストール手順:
///   1. <c>%LOCALAPPDATA%\Microsoft\Windows\Fonts\</c> 配下にファイルをコピー
///   2. HKCU の <c>Software\Microsoft\Windows NT\CurrentVersion\Fonts</c> に
///      <c>"&lt;FullName&gt; (TrueType)" = 絶対パス</c> を書く
///      （per-user ではファイル名のみだと Windows がパスを解決できないので必ず絶対パスを書く）
///   3. <see cref="AddFontResourceW"/> で GDI に登録し、
///      <see cref="WM_FONTCHANGE"/> をブロードキャストして他プロセスにも通知する
///
/// アンインストールはこの逆操作。
/// 安全のため <see cref="Uninstall"/> は per-user フォルダ配下のパスのみ受け付ける
/// （<c>C:\Windows\Fonts\</c> のシステムフォントを誤って消さないように）。
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed partial class WindowsFontInstaller : IFontInstaller
{
    private const string FontsRegistryKey =
        @"Software\Microsoft\Windows NT\CurrentVersion\Fonts";

    /// <summary>WM_FONTCHANGE: フォントセット変更を通知するウィンドウメッセージ。</summary>
    private const uint WM_FONTCHANGE = 0x001D;

    /// <summary>HWND_BROADCAST: 全トップレベルウィンドウへの送信先。</summary>
    private static readonly IntPtr HWND_BROADCAST = new(0xFFFF);

    /// <summary>SendMessageTimeout: 応答しないウィンドウを諦めるためのフラグ。</summary>
    private const uint SMTO_ABORTIFHUNG = 0x0002;

    public bool IsSupported => true;

    /// <summary>per-user フォントの格納先ディレクトリ。存在しなければ作る。</summary>
    private static string GetUserFontsDirectory()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(local, "Microsoft", "Windows", "Fonts");
    }

    public FontInstallResult Install(string sourcePath, string realName, bool overwriteIfExists)
    {
        if (!File.Exists(sourcePath))
            return new FontInstallResult(FontInstallStatus.Failed,
                ErrorMessage: $"Source file not found: {sourcePath}");

        try
        {
            var fontsDir = GetUserFontsDirectory();
            Directory.CreateDirectory(fontsDir);

            var fileName = Path.GetFileName(sourcePath);
            var destPath = Path.Combine(fontsDir, fileName);

            if (File.Exists(destPath) && !overwriteIfExists)
                return new FontInstallResult(FontInstallStatus.AlreadyExists,
                    InstalledPath: destPath);

            // GDI が掴んでいると上書きコピーに失敗するので、上書き時は先に
            // RemoveFontResource で参照を落としておく（失敗しても続行する）。
            if (File.Exists(destPath) && overwriteIfExists)
                _ = RemoveFontResourceW(destPath);

            File.Copy(sourcePath, destPath, overwrite: overwriteIfExists);

            // レジストリ書き込み: per-user では絶対パスを値にする
            // （ファイル名だけだと %WINDIR%\Fonts を見にいって解決できない）
            var valueName = $"{realName} (TrueType)";
            using (var key = Registry.CurrentUser.CreateSubKey(FontsRegistryKey, writable: true))
            {
                key.SetValue(valueName, destPath, RegistryValueKind.String);
            }

            // GDI 通知。失敗しても致命ではない（次回ログイン時には反映される）。
            _ = AddFontResourceW(destPath);
            BroadcastFontChange();

            return new FontInstallResult(FontInstallStatus.Installed, InstalledPath: destPath);
        }
        catch (Exception ex)
        {
            return new FontInstallResult(FontInstallStatus.Failed, ErrorMessage: ex.Message);
        }
    }

    public bool Uninstall(string installedPath, string realName)
    {
        if (string.IsNullOrEmpty(installedPath)) return false;

        // per-user フォルダ配下でないパスは絶対に触らない（システムフォント保護）。
        var fontsDir = GetUserFontsDirectory();
        var fullInstalled = Path.GetFullPath(installedPath);
        var fullFontsDir = Path.GetFullPath(fontsDir);
        if (!fullInstalled.StartsWith(
                fullFontsDir + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
            return false;

        try
        {
            // GDI から外す（失敗しても続行）
            _ = RemoveFontResourceW(fullInstalled);

            // レジストリ値を消す。realName から組み立てたキー名で消すと、過去に
            // 別名（例: 旧バージョンが英語名で書いた）で登録されたエントリが
            // 取り残されるので、データ（パス）が一致するエントリを全部削除する。
            using (var key = Registry.CurrentUser.OpenSubKey(FontsRegistryKey, writable: true))
            {
                if (key is not null)
                {
                    foreach (var valueName in key.GetValueNames())
                    {
                        var data = key.GetValue(valueName) as string;
                        if (string.Equals(data, fullInstalled, StringComparison.OrdinalIgnoreCase))
                            key.DeleteValue(valueName, throwOnMissingValue: false);
                    }
                }
            }

            // ファイル本体を削除
            if (File.Exists(fullInstalled))
                File.Delete(fullInstalled);

            BroadcastFontChange();
            return true;
        }
        catch
        {
            return false;
        }
    }

    public IEnumerable<string> EnumerateUserInstalledFiles()
    {
        var fontsDir = GetUserFontsDirectory();
        if (!Directory.Exists(fontsDir)) return Array.Empty<string>();

        try
        {
            return Directory.EnumerateFiles(fontsDir)
                .Where(p => IsFontFile(p))
                .ToList();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }

    private static bool IsFontFile(string path)
    {
        var ext = Path.GetExtension(path);
        return ext.Equals(".ttf", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".otf", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".ttc", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".otc", StringComparison.OrdinalIgnoreCase);
    }

    private static void BroadcastFontChange()
    {
        try
        {
            _ = SendMessageTimeoutW(
                HWND_BROADCAST, WM_FONTCHANGE,
                IntPtr.Zero, IntPtr.Zero,
                SMTO_ABORTIFHUNG, 1000, out _);
        }
        catch
        {
            // 通知失敗は致命ではない
        }
    }

    [LibraryImport("gdi32.dll", EntryPoint = "AddFontResourceW",
        StringMarshalling = StringMarshalling.Utf16)]
    private static partial int AddFontResourceW(string lpFileName);

    [LibraryImport("gdi32.dll", EntryPoint = "RemoveFontResourceW",
        StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RemoveFontResourceW(string lpFileName);

    [LibraryImport("user32.dll", EntryPoint = "SendMessageTimeoutW",
        StringMarshalling = StringMarshalling.Utf16)]
    private static partial IntPtr SendMessageTimeoutW(
        IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam,
        uint fuFlags, uint uTimeout, out IntPtr lpdwResult);
}
