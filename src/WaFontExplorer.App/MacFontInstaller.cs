using System.Runtime.Versioning;

namespace WaFontExplorer.App;

/// <summary>
/// macOS での per-user フォントインストール実装。
/// <c>~/Library/Fonts/</c> にコピー / 削除するだけで OS が拾ってくれる
/// （再ログイン不要、ユーザーフォントのキャッシュも自動更新される）。
/// </summary>
[SupportedOSPlatform("macos")]
internal sealed class MacFontInstaller : IFontInstaller
{
    public bool IsSupported => true;

    private static string GetUserFontsDirectory()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Path.Combine(home, "Library", "Fonts");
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

        // 安全のため ~/Library/Fonts 配下のみ受け付ける（/Library/Fonts や
        // /System/Library/Fonts は絶対に触らない）。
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
}
