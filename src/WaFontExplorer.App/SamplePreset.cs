using WaFontExplorer.App.Resources;

namespace WaFontExplorer.App;

/// <summary>
/// プレビュー用サンプル文字列のプリセット。
/// ComboBox にバインドして使う。DisplayName はローカライズ済みの表示名、
/// Text は実際にプレビューに流し込むサンプル文字列。
/// </summary>
public sealed class SamplePreset
{
    public string DisplayName { get; }
    public string Text { get; }

    /// <summary>
    /// プリセットのいずれにも該当しない自由入力状態を表す番兵。
    /// IsCustom=true の項目は ComboBox 上では「カスタム」として表示され、
    /// 選択しても SampleText は書き換えない。
    /// </summary>
    public bool IsCustom { get; }

    public SamplePreset(string displayName, string text, bool isCustom = false)
    {
        DisplayName = displayName;
        Text = text;
        IsCustom = isCustom;
    }

    public override string ToString() => DisplayName;

    /// <summary>
    /// 既定で提示するプリセット一式を返す。末尾に「カスタム」番兵が入る。
    /// 表示名はリソース経由なので、現在の UI カルチャでローカライズされる。
    /// 実テキストは言語非依存（日本語固有のものは日本語で固定）。
    /// </summary>
    public static IReadOnlyList<SamplePreset> CreateDefaults() => new SamplePreset[]
    {
        new(Strings.PresetMixed,
            "The quick brown fox jumps over the lazy dog すばしっこい茶色の狐はのろまな犬を飛び越える"),
        new(Strings.PresetEnglishPangram,
            "The quick brown fox jumps over the lazy dog. 0123456789"),
        new(Strings.PresetIroha,
            "いろはにほへと ちりぬるを わかよたれそ つねならむ うゐのおくやま けふこえて あさきゆめみし ゑひもせす"),
        new(Strings.PresetHiraganaAll,
            "あいうえお かきくけこ さしすせそ たちつてと なにぬねの はひふへほ まみむめも やゆよ らりるれろ わをん"),
        new(Strings.PresetKatakanaAll,
            "アイウエオ カキクケコ サシスセソ タチツテト ナニヌネノ ハヒフヘホ マミムメモ ヤユヨ ラリルレロ ワヲン"),
        new(Strings.PresetDigitsSymbols,
            "0123456789 ABCDEFGHIJKLMNOPQRSTUVWXYZ abcdefghijklmnopqrstuvwxyz !\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~"),
        new(Strings.PresetLoremIpsum,
            "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua."),
        new(Strings.PresetCustom, string.Empty, isCustom: true),
    };
}
