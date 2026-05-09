using System.Collections.Generic;
using Avalonia.Controls;

namespace WaFontExplorer.App;

/// <summary>
/// Persisted user settings. Plain DTO for System.Text.Json.
/// All numeric/bool fields have sensible defaults so a partial settings file
/// (or one written by an older version) still deserializes cleanly.
/// </summary>
public sealed class AppSettings
{
    // --- Window geometry (Normal-state position/size; null = first run) ---
    public double? WindowX { get; set; }
    public double? WindowY { get; set; }
    public double WindowWidth { get; set; } = 1200d;
    public double WindowHeight { get; set; } = 600d;
    public WindowState WindowState { get; set; } = WindowState.Normal;

    // --- Pane split ratio (Fonts pane : Favorites pane), star units ---
    public double LeftPaneStar { get; set; } = 2d;
    public double RightPaneStar { get; set; } = 1d;

    // --- Filter options ---
    public bool MonospaceOnly { get; set; }
    public bool JapaneseOnly { get; set; }

    // --- Preview ---
    public string SampleText { get; set; } =
        "The quick brown fox jumps over the lazy dog すばしっこい茶色の狐はのろまな犬を飛び越える";

    // ドロップダウンの「カスタム」プリセットに紐づく、ユーザーが最後に
    // 自由入力したサンプル文字列。SampleText をプリセットに切り替えても
    // ここは消さずに保持し、再度「カスタム」を選んだとき復元する。
    public string CustomSampleText { get; set; } = string.Empty;
    public double FontSize { get; set; } = 20d;
    public int StyleIndex { get; set; }
    public string ForegroundColor { get; set; } = "#FF000000";
    public string BackgroundColor { get; set; } = "#FFFFFFFF";

    // --- Favorites: ordered list of FontProperty.RealName ---
    public List<string> Favorites { get; set; } = new();

    // --- Language: "auto" (OS-detect), "en", or "ja". Unrecognized values
    //     are treated as "auto" by Program.ApplyCulture(). ---
    public string LanguageChoice { get; set; } = "auto";

    // --- Theme: "auto" (follow OS), "light", or "dark". Unrecognized values
    //     are treated as "auto". Applied at startup in App.cs and on change
    //     via Application.Current.RequestedThemeVariant. ---
    public string ThemeChoice { get; set; } = "auto";

    // --- 自前で per-user インストールしたフォントの台帳。
    //     アンインストール対象を識別するために (RealName, InstalledPath) を覚える。
    //     起動時に存在チェックして、ファイル消失している項目は掃除する。 ---
    public List<UserInstalledFont> UserInstalledFonts { get; set; } = new();
}

/// <summary>
/// 自分でインストールしたフォントの記録。<see cref="IFontInstaller.Install"/> が
/// 返す絶対パスをそのまま <see cref="InstalledPath"/> に格納する。
/// </summary>
public sealed class UserInstalledFont
{
    public string RealName { get; set; } = string.Empty;
    public string InstalledPath { get; set; } = string.Empty;
}
