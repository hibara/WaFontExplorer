using System.Runtime.InteropServices;

namespace WaFontExplorer.App;

/// <summary>
/// 実行中の OS に応じた <see cref="IFontInstaller"/> 実装を返すファクトリ。
/// プロセス寿命中に OS が変わることはないのでシングルトンで構わないが、
/// テスト時の差し替え余地を残すためインスタンスを返す形にしておく。
/// </summary>
internal static class FontInstallerFactory
{
    private static readonly Lazy<IFontInstaller> s_instance = new(CreateCore);

    public static IFontInstaller Instance => s_instance.Value;

    private static IFontInstaller CreateCore()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return new WindowsFontInstaller();
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            return new MacFontInstaller();
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            return new LinuxFontInstaller();
        return new NoopFontInstaller();
    }
}
