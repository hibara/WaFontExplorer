using System.Globalization;
using SkiaSharp;

namespace WaFontExplorer.Fonts;

/// <summary>
/// .ttf / .otf / .ttc / .otc などのフォントファイルから FontProperty を
/// 取り出すためのヘルパー。インストールしないままプレビューしたい
/// (ドラッグ＆ドロップ等) ケースで使う。
///
/// SKTypeface.FromFile は失敗時 null を返すだけなので、呼び出し側は
/// 戻り値の null チェックだけで安全にハンドリングできる。
/// </summary>
public static class FontFileLoader
{
    private static readonly int[] HiraganaProbe = { 0x3042, 0x3044, 0x3046 }; // あ い う

    /// <summary>
    /// 単一フェイス前提でファイルから読み込む（.ttc 等の場合は最初のフェイス）。
    /// 失敗時は null を返す。
    /// </summary>
    public static LoadedFontFile? Load(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;

        SKTypeface? typeface;
        try
        {
            typeface = SKTypeface.FromFile(path);
        }
        catch
        {
            return null;
        }
        if (typeface is null) return null;

        try
        {
            // システム列挙 (Win32FontEnumerator → GDI EnumFontFamiliesExW) と
            // 同じ名前が取れるよう、現在のカルチャ LCID で読む。
            // - DisplayName は GDI の faceName ＝ NameID 1 (Family) ローカライズ相当
            // - RealName は GDI の elfFullName ＝ NameID 4 (FullName) で
            //   ローカライズ → 英語 → ... のチェーン
            //
            // 重要: NameID 1 にだけ日本語があって NameID 4 は英語しか無い、という
            // 非対称な日本語フォントが存在する（例: RiiCookieTest-R では
            // NameID 1=「りいクッキーお試し」, NameID 4=「RiiCookieTest-R」）。
            // GDI も同じ非対称を返すので、RealName 側で NameID 1 ローカライズ版に
            // フォールバックしてはいけない。GDI と食い違って byName 照合が破綻する。
            var preferredLcid = (ushort)(CultureInfo.CurrentCulture.LCID & 0xFFFF);
            var skiaFamily = typeface.FamilyName ?? Path.GetFileNameWithoutExtension(path);

            var localizedFamily =
                OpenTypeNameTable.ReadLocalized(typeface, OpenTypeNameTable.NameIdFamily, preferredLcid);

            var displayName = localizedFamily ?? skiaFamily;
            var fullName =
                OpenTypeNameTable.Read(typeface, OpenTypeNameTable.NameIdFullName, preferredLcid)
                ?? skiaFamily;

            // 旧バージョンが英語名で保存していたお気に入り等を実体ファイル経由で
            // 拾い直すための alias。RealName が既に英語ならわざわざ取らない。
            const ushort windowsEnglishUS = 0x0409;
            string? englishFullName = null;
            if (preferredLcid != 0 && preferredLcid != windowsEnglishUS)
            {
                var eng = OpenTypeNameTable.ReadLocalized(
                    typeface, OpenTypeNameTable.NameIdFullName, windowsEnglishUS);
                if (eng is not null && !string.Equals(eng, fullName, StringComparison.Ordinal))
                    englishFullName = eng;
            }

            var property = new FontProperty(
                DisplayName: displayName,
                RealName: fullName,
                IsMonospace: DetectMonospace(typeface),
                IsJapanese: DetectJapanese(typeface),
                IsSymbolFont: DetectSymbolFont(typeface));

            return new LoadedFontFile(property, path, englishFullName);
        }
        finally
        {
            typeface.Dispose();
        }
    }

    // SkiaFontEnumerator と同じ判定ロジック（重複だが小さいので意図的に共有しない）
    private static bool DetectMonospace(SKTypeface typeface)
    {
        using var font = new SKFont(typeface, 16f);
        if (font.GetGlyph('i') == 0 || font.GetGlyph('M') == 0) return false;
        var wi = font.MeasureText("i");
        var wM = font.MeasureText("M");
        return Math.Abs(wi - wM) < 0.01f;
    }

    private static bool DetectJapanese(SKTypeface typeface)
    {
        foreach (var cp in HiraganaProbe)
        {
            if (typeface.GetGlyph(cp) != 0) return true;
        }
        return false;
    }

    // OS/2 sFamilyClass の上位バイトが 12 ("Symbolic") のフォントを判定する。
    // 詳細は SkiaFontEnumerator.DetectSymbolFont のコメント参照。
    private const uint Os2Tag = 0x4F532F32; // "OS/2"
    private const byte FamilyClassSymbolic = 12;

    private static bool DetectSymbolFont(SKTypeface typeface)
    {
        var data = typeface.GetTableData(Os2Tag);
        if (data is null || data.Length < 32) return false;
        return data[30] == FamilyClassSymbolic;
    }
}

/// <summary>
/// FontFileLoader.Load の戻り値。FontProperty に加え、Avalonia 側で
/// FontFamily(Uri, FamilyName) を組み立てるためのファイルパスを保持する。
/// <see cref="EnglishFullName"/> は preferredLcid 優先で得た RealName と異なる場合の
/// 英語版 FullName。旧バージョンが英語名で保存したお気に入り等を救済するための alias。
/// </summary>
public sealed record LoadedFontFile(
    FontProperty Property, string FilePath, string? EnglishFullName = null);
