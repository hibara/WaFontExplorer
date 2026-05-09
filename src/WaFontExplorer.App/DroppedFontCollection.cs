using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Avalonia.Media;
using Avalonia.Media.Fonts;
using Avalonia.Platform;

namespace WaFontExplorer.App;

/// <summary>
/// D&amp;D 等で読み込んだ未インストールフォントを保持するカスタム IFontCollection。
///
/// Avalonia の StandardAssetLoader は <c>avares://</c> と <c>resm:</c> しか扱えず、
/// <c>file://</c> URI を直接 <see cref="FontFamily"/> に渡してもアセットとして
/// 解決できない（フォールバックされ既定フォントで描画される）。
/// そのため、こちら側で <see cref="FontCollectionBase"/> を派生したコレクションに
/// ファミリー名 → ファイルパスの対応を覚えさせ、Avalonia から
/// <see cref="TryGetGlyphTypeface"/> が呼ばれた時にだけ実ファイルを開いて
/// グリフタイプフェイスを生成する仕組みを取る。
///
/// 起動時に <see cref="FontManager.AddFontCollection"/> でシングルトンを一度だけ
/// 登録しておけば、<c>fonts:dropped#FamilyName</c> という URI で参照できる
/// FontFamily が描画系で正しく解決されるようになる。
/// </summary>
internal sealed class DroppedFontCollection : FontCollectionBase
{
    /// <summary>このコレクションを識別する URI。FontFamily の URI フラグメント前の部分。</summary>
    public static readonly Uri CollectionKey = new("fonts:dropped");

    private static readonly DroppedFontCollection s_instance = new();
    public static DroppedFontCollection Instance => s_instance;

    private readonly object _lock = new();
    private readonly Dictionary<string, string> _familyToFile =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly List<FontFamily> _families = new();
    private IFontManagerImpl? _fontManager;

    /// <summary>
    /// IFontManagerImpl.TryCreateGlyphTypeface(Stream, FontSimulations, out IGlyphTypeface?)
    /// は Avalonia 11.2 では interface メンバが <c>internal</c> 修飾されており、
    /// Avalonia.Base 外の assembly からは型システム経由で呼び出せない。
    /// EmbeddedFontCollection は同じ assembly 内にあるので問題ないが、
    /// アプリ側で IFontCollection を実装するこのケースだけはリフレクションで
    /// 一度だけ MethodInfo を取得し、以後はそれを通して呼ぶ。
    /// </summary>
    private static readonly MethodInfo? s_tryCreateFromStream = typeof(IFontManagerImpl)
        .GetMethod(
            // nameof(IFontManagerImpl.TryCreateGlyphTypeface) はオーバーロード群に
            // internal メンバが含まれているため CS0122 を引き起こす。リフレクションで
            // 呼ぶ以上、ここはあえて文字列リテラルでメソッド名を指定する。
            "TryCreateGlyphTypeface",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            types:
            [
                typeof(Stream),
                typeof(FontSimulations),
                typeof(IGlyphTypeface).MakeByRefType(),
            ],
            modifiers: null);

    private DroppedFontCollection() { }

    public override Uri Key => CollectionKey;

    public override int Count
    {
        get { lock (_lock) return _families.Count; }
    }

    public override FontFamily this[int index]
    {
        get { lock (_lock) return _families[index]; }
    }

    public override void Initialize(IFontManagerImpl fontManager)
    {
        // FontCollectionBase.Initialize は 11.2.3 では abstract 宣言なので
        // base 呼び出しはできない。フォントマネージャ参照を覚えるだけで良い。
        _fontManager = fontManager;
    }

    public override IEnumerator<FontFamily> GetEnumerator()
    {
        // 列挙中の Add に強くなるようスナップショットを返す。
        FontFamily[] snapshot;
        lock (_lock) snapshot = _families.ToArray();
        return ((IEnumerable<FontFamily>)snapshot).GetEnumerator();
    }

    /// <summary>
    /// ファミリー名と物理ファイルパスのペアを登録する。
    /// 同名が登録済みなら何もせず既存の FontFamily を返す。
    /// 戻り値は <c>fonts:dropped#FamilyName</c> を指す Avalonia 用 FontFamily。
    /// </summary>
    public FontFamily Register(string familyName, string filePath)
    {
        lock (_lock)
        {
            if (_familyToFile.TryGetValue(familyName, out _))
            {
                // 既に同じ familyName が登録されていれば既存のものを返す。
                foreach (var existing in _families)
                {
                    if (string.Equals(existing.Name, familyName, StringComparison.OrdinalIgnoreCase))
                        return existing;
                }
            }

            _familyToFile[familyName] = filePath;
            // FontFamily(string) は "scheme:path#Name" 形式を解釈し
            // Key = (Source: fonts:dropped, FamilyName: familyName) を作る。
            var ff = new FontFamily($"{CollectionKey}#{familyName}");
            _families.Add(ff);
            return ff;
        }
    }

    public override bool TryGetGlyphTypeface(
        string familyName, FontStyle style, FontWeight weight, FontStretch stretch,
        [NotNullWhen(true)] out IGlyphTypeface? glyphTypeface)
    {
        glyphTypeface = null;
        if (_fontManager is null || s_tryCreateFromStream is null) return false;

        string? path;
        lock (_lock)
        {
            if (!_familyToFile.TryGetValue(familyName, out path)) return false;
        }

        try
        {
            using var stream = File.OpenRead(path);
            // out 引数を載せるための object?[]。args[2] が out IGlyphTypeface?。
            object?[] args = [stream, FontSimulations.None, null];
            var ok = s_tryCreateFromStream.Invoke(_fontManager, args) is true;
            glyphTypeface = args[2] as IGlyphTypeface;
            return ok && glyphTypeface is not null;
        }
        catch
        {
            return false;
        }
    }
}
