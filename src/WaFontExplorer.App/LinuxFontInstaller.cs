using System.Diagnostics;
using System.Runtime.Versioning;

namespace WaFontExplorer.App;

/// <summary>
/// Linux での per-user フォントインストール実装。
/// <c>~/.local/share/fonts/</c> にコピーした後、<c>fc-cache -f</c> を呼んで
/// fontconfig のキャッシュを更新する（fc-cache が無い環境でも次回ログイン時に
/// 自動再構築される）。
/// </summary>
[SupportedOSPlatform("linux")]
internal sealed class LinuxFontInstaller : IFontInstaller
{
    public bool IsSupported => true;

    private static string GetUserFontsDirectory()
    {
        // XDG_DATA_HOME が設定されていればそちらを優先する。未設定なら既定の
        // ~/.local/share を使う（XDG Base Directory Specification 準拠）。
        var xdg = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        if (string.IsNullOrEmpty(xdg))
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            xdg = Path.Combine(home, ".local", "share");
        }
        return Path.Combine(xdg, "fonts");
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

            var destPath = Path.Combine(fontsDir, Path.GetFileName(sourcePath));
            if (File.Exists(destPath) && !overwriteIfExists)
                return new FontInstallResult(FontInstallStatus.AlreadyExists,
                    InstalledPath: destPath);

            File.Copy(sourcePath, destPath, overwrite: overwriteIfExists);
            TryRunFcCache(fontsDir);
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

        var fontsDir = GetUserFontsDirectory();
        var fullInstalled = Path.GetFullPath(installedPath);
        var fullFontsDir = Path.GetFullPath(fontsDir);
        if (!fullInstalled.StartsWith(
                fullFontsDir + Path.DirectorySeparatorChar,
                StringComparison.Ordinal))
            return false;

        try
        {
            if (File.Exists(fullInstalled))
                File.Delete(fullInstalled);
            TryRunFcCache(fontsDir);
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
            return Directory.EnumerateFiles(fontsDir, "*", SearchOption.AllDirectories)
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

    /// <summary>
    /// fc-cache を非同期に走らせる。失敗（コマンドが無い等）は致命ではないので
    /// 例外を握り潰す。プロセス終了は待たない（数秒掛かることがあるため）。
    /// </summary>
    private static void TryRunFcCache(string fontsDir)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "fc-cache",
                ArgumentList = { "-f", fontsDir },
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            using var p = Process.Start(psi);
            // プロセスは投げっぱなしで OK。Dispose は using で。
        }
        catch
        {
            // fontconfig が入っていない環境では無視
        }
    }
}
