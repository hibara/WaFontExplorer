using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using Avalonia.Media;
using WaFontExplorer.App.Resources;
using WaFontExplorer.Fonts;

namespace WaFontExplorer.App;

public sealed class MainWindowViewModel : ViewModelBase
{
    private const string DefaultSampleText =
        "The quick brown fox jumps over the lazy dog すばしっこい茶色の狐はのろまな犬を飛び越える";

    /// <summary>
    /// プレビュー用フォントサイズの既定値。設定ファイルに値が無い時の初期値であり、
    /// Ctrl+0 でリセットする際の戻り先でもある。
    /// </summary>
    public const double DefaultFontSize = 20d;

    /// <summary>
    /// プレビュー TextBlock / TextBox に明示的に与える LineHeight の倍率。
    /// フォントが宣言する Ascent/Descent を超えてグリフが描画される装飾系フォント
    /// （例: 851マカポップ）で下端が欠けるのを防ぐためのマージン。値を上げれば
    /// 行間が広くなる代わりに、より極端なフォントでもクリップされにくくなる。
    /// </summary>
    public const double PreviewLineHeightFactor = 1.4d;

    // Master list: one FontItemViewModel per (style-expanded) font, created once.
    // The same instances are referenced from both Fonts (filtered list) and
    // Favorites, so IsFavorite stays in sync between the two panes automatically.
    private readonly List<FontItemViewModel> _allItems;

    // 起動中に作業した「自分でインストールしたフォント」の最新台帳。
    // 設定保存時にここから AppSettings.UserInstalledFonts を組み立てる。
    // FontItemViewModel.InstalledPath を信頼するのが基本だが、
    // アンインストール後も次回起動時の整合性チェックに備えて単独で保持する。
    private readonly Dictionary<string, string> _userInstalled =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 現在のプラットフォームで per-user フォントインストールがサポートされているか。
    /// <see cref="FontItemViewModel.CanInstall"/> / <see cref="FontItemViewModel.CanUninstall"/>
    /// から参照される。インスタンス生成時に一度だけ確定する（OS が変わることはない）。
    /// </summary>
    public bool InstallerSupported { get; }

    // Favorites that were persisted but whose font is not currently installed.
    // We keep them in memory (and re-emit them on save) so a font getting
    // uninstalled and later reinstalled doesn't drop its favorite status.
    private readonly List<string> _originalFavoritesOrder = new();
    private readonly HashSet<string> _ghostFavorites =
        new(StringComparer.OrdinalIgnoreCase);

    private string _filterText = string.Empty;
    private bool _monospaceOnly;
    private bool _japaneseOnly;
    private string _sampleText = DefaultSampleText;
    private string _customSampleText = string.Empty;
    private SamplePreset? _selectedSamplePreset;
    private double _fontSize = DefaultFontSize;
    private int _styleIndex;
    private Color _previewForegroundColor = Colors.Black;
    private Color _previewBackgroundColor = Colors.White;

    public ObservableCollection<FontItemViewModel> Fonts { get; } = new();
    public ObservableCollection<FontItemViewModel> Favorites { get; } = new();

    public string FontCountTitle =>
        string.Format(CultureInfo.CurrentUICulture, Strings.FontCountFormat, Fonts.Count);

    public string FavoritesTitle =>
        string.Format(CultureInfo.CurrentUICulture, Strings.FavoritesFormat, Favorites.Count);

    public string FilterText
    {
        get => _filterText;
        set { if (Set(ref _filterText, value)) Refilter(); }
    }

    public bool MonospaceOnly
    {
        get => _monospaceOnly;
        set { if (Set(ref _monospaceOnly, value)) Refilter(); }
    }

    public bool JapaneseOnly
    {
        get => _japaneseOnly;
        set { if (Set(ref _japaneseOnly, value)) Refilter(); }
    }

    public string SampleText
    {
        get => _sampleText;
        set
        {
            if (Set(ref _sampleText, value))
            {
                // テキストが変わったら、対応するプリセットに選択を合わせる。
                // 一致するプリセットがなければ「カスタム」を選択し、
                // 入力内容を _customSampleText に保持する（再選択で復元できるように）。
                var match = MatchPreset(value);
                if (match.IsCustom)
                    _customSampleText = value;

                // SelectedSamplePreset の setter を経由しないように
                // バッキングフィールド直接更新で無限ループを防ぐ。
                if (!ReferenceEquals(_selectedSamplePreset, match))
                {
                    _selectedSamplePreset = match;
                    RaisePropertyChanged(nameof(SelectedSamplePreset));
                }
            }
        }
    }

    public IReadOnlyList<SamplePreset> SamplePresets { get; } = SamplePreset.CreateDefaults();

    public SamplePreset? SelectedSamplePreset
    {
        get => _selectedSamplePreset;
        set
        {
            if (!Set(ref _selectedSamplePreset, value) || value is null) return;

            // 通常プリセット → そのテキストへ。
            // カスタム → 記憶しておいた _customSampleText へ復元
            //            （未保存・空の場合は何もしない）。
            string newText = value.IsCustom ? _customSampleText : value.Text;
            if (string.IsNullOrEmpty(newText) || newText == _sampleText) return;

            // SampleText の setter を経由すると選択判定が二重に走るので
            // バッキングフィールドを直接更新。
            _sampleText = newText;
            RaisePropertyChanged(nameof(SampleText));
        }
    }

    private SamplePreset MatchPreset(string sampleText)
    {
        SamplePreset? custom = null;
        foreach (var p in SamplePresets)
        {
            if (p.IsCustom) { custom = p; continue; }
            if (p.Text == sampleText) return p;
        }
        // CreateDefaults() で必ずカスタムが入っているのでここで null にはならない。
        return custom!;
    }

    public double FontSize
    {
        get => _fontSize;
        set
        {
            if (Set(ref _fontSize, value))
                RaisePropertyChanged(nameof(PreviewLineHeight));
        }
    }

    /// <summary>
    /// プレビュー TextBlock 用の明示 LineHeight。FontSize に追従して再評価される。
    /// </summary>
    public double PreviewLineHeight => _fontSize * PreviewLineHeightFactor;

    /// <summary>
    /// フォント一覧のフォント名行（FontSize=20 固定）に流す LineHeight。
    /// プレビュー側と同じ <see cref="PreviewLineHeightFactor"/> を掛けることで、
    /// 倍率を変更したときフォント名行とサンプル行の見た目を一括で揃える。
    /// </summary>
    public static double FontNameLineHeight => 20d * PreviewLineHeightFactor;

    public int StyleIndex
    {
        get => _styleIndex;
        set
        {
            if (Set(ref _styleIndex, value))
            {
                RaisePropertyChanged(nameof(PreviewFontWeight));
                RaisePropertyChanged(nameof(PreviewFontStyle));
            }
        }
    }

    public FontWeight PreviewFontWeight =>
        StyleIndex is 1 or 3 ? FontWeight.Bold : FontWeight.Normal;

    public FontStyle PreviewFontStyle =>
        StyleIndex is 2 or 3 ? FontStyle.Italic : FontStyle.Normal;

    public Color PreviewForegroundColor
    {
        get => _previewForegroundColor;
        set
        {
            if (Set(ref _previewForegroundColor, value))
                RaisePropertyChanged(nameof(PreviewForeground));
        }
    }

    public Color PreviewBackgroundColor
    {
        get => _previewBackgroundColor;
        set
        {
            if (Set(ref _previewBackgroundColor, value))
                RaisePropertyChanged(nameof(PreviewBackground));
        }
    }

    // SolidColorBrush instances for binding to TextBlock.Foreground/Background.
    // Recreated on each get because immutable; change notification is what
    // matters for the binding to refresh.
    public IBrush PreviewForeground => new SolidColorBrush(_previewForegroundColor);
    public IBrush PreviewBackground => new SolidColorBrush(_previewBackgroundColor);

    public MainWindowViewModel() : this(new AppSettings()) { }

    public MainWindowViewModel(AppSettings settings)
    {
        InstallerSupported = FontInstallerFactory.Instance.IsSupported;

        var allFonts = FontEnumerator.CreateDefault().GetFonts();
        _allItems = new List<FontItemViewModel>(allFonts.Count);
        var byName = new Dictionary<string, FontItemViewModel>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in allFonts)
        {
            var vm = new FontItemViewModel(f, this);
            _allItems.Add(vm);
            byName.TryAdd(f.RealName, vm);
        }

        // 自前で per-user インストールしたフォントの台帳を復元する。
        // ファイルが消えていたり、対応する VM が見つからない（手動アンインストール
        // 等で OS から消えている）エントリは破棄する。
        if (settings.UserInstalledFonts is { Count: > 0 })
        {
            foreach (var entry in settings.UserInstalledFonts)
            {
                if (entry is null) continue;
                var name = entry.RealName;
                var path = entry.InstalledPath;
                if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(path)) continue;
                if (!File.Exists(path)) continue;

                FontItemViewModel? vm = null;
                if (!byName.TryGetValue(name, out vm))
                {
                    // 旧バージョンが英語名で保存していたエントリの救済:
                    // 実ファイルから現在ロケール優先で名前を再導出して再検索する
                    // （例: 旧データ "RiiCookieRt" → 再導出 "りいクッキー R" → ヒット）。
                    var loaded = FontFileLoader.Load(path);
                    if (loaded is not null)
                        byName.TryGetValue(loaded.Property.RealName, out vm);
                }
                if (vm is null) continue;

                vm.MarkInstalled(path);
                // 台帳キーは VM の RealName（システム列挙が返した名前）に揃える。
                // こうすると次回保存時に新しい名前で書き出され、徐々に整合する。
                _userInstalled[vm.Property.RealName] = path;
            }
        }

        // 自動スキャン: per-user フォントフォルダの実ファイルを舐めて、台帳に
        // 載っていない orphan を拾い、ついでに英語名 alias を集める。
        // - orphan の救済: 旧バージョンの整合バグや手動コピーで台帳から外れた
        //   フォントを「自分が入れたもの」として再認識させ、右クリック→アンインストール
        //   が出るようにする。
        // - alias 収集: 旧バージョンが英語名で保存したお気に入りを後段の Favorites
        //   復元ループで照合できるようにするための補助辞書。
        var byAlias = new Dictionary<string, FontItemViewModel>(StringComparer.OrdinalIgnoreCase);
        if (FontInstallerFactory.Instance.IsSupported)
        {
            foreach (var path in FontInstallerFactory.Instance.EnumerateUserInstalledFiles())
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) continue;
                var loaded = FontFileLoader.Load(path);
                if (loaded is null) continue;

                // GDI の elfFullName は OTF (CFF) フォントでは NameID 4 の英語版を
                // 返す傾向がある（TTF は日本語 NameID 4 があれば日本語を返す）。
                // FontFileLoader は preferred LCID 優先で日本語を返すことがあるので、
                // RealName が miss したときは EnglishFullName でも byName を引く。
                FontItemViewModel? vm;
                if (!byName.TryGetValue(loaded.Property.RealName, out vm)
                    && (loaded.EnglishFullName is null
                        || !byName.TryGetValue(loaded.EnglishFullName, out vm)))
                {
                    continue;
                }

                if (!vm.IsUserInstalled)
                {
                    vm.MarkInstalled(path);
                    _userInstalled[vm.Property.RealName] = path;
                }

                if (loaded.EnglishFullName is { } eng)
                    byAlias.TryAdd(eng, vm);
            }
        }

        // Apply persisted preview/filter state directly to backing fields so
        // we don't trigger Refilter once per setter; we'll do a single
        // Refilter at the end.
        _monospaceOnly = settings.MonospaceOnly;
        _japaneseOnly = settings.JapaneseOnly;
        _sampleText = string.IsNullOrEmpty(settings.SampleText) ? DefaultSampleText : settings.SampleText;
        _customSampleText = settings.CustomSampleText ?? string.Empty;
        _selectedSamplePreset = MatchPreset(_sampleText);

        // 古い設定ファイルや初回起動など CustomSampleText が無い場合でも、
        // 現在の SampleText 自体がカスタム入力ならそれを記憶として持っておく。
        if (string.IsNullOrEmpty(_customSampleText) && _selectedSamplePreset.IsCustom)
            _customSampleText = _sampleText;
        _fontSize = settings.FontSize > 0 ? settings.FontSize : DefaultFontSize;
        _styleIndex = settings.StyleIndex;
        _previewForegroundColor = ParseColor(settings.ForegroundColor, Colors.Black);
        _previewBackgroundColor = ParseColor(settings.BackgroundColor, Colors.White);

        // Restore favorites in saved order. Setting IsFavorite=true triggers
        // OnFavoriteChanged which appends to the Favorites collection. Names
        // that don't resolve are remembered as "ghost favorites" so they
        // survive an uninstall+reinstall round-trip.
        if (settings.Favorites is { Count: > 0 })
        {
            foreach (var name in settings.Favorites)
            {
                if (string.IsNullOrEmpty(name)) continue;
                _originalFavoritesOrder.Add(name);
                if (byName.TryGetValue(name, out var vm)
                    || byAlias.TryGetValue(name, out vm))
                {
                    vm.IsFavorite = true;
                }
                else
                {
                    _ghostFavorites.Add(name);
                }
            }
        }

        Refilter();
    }

    /// <summary>
    /// Snapshot the user-visible state into an <see cref="AppSettings"/>.
    /// Window geometry and pane split are filled in by the caller (the View
    /// owns those concerns).
    /// </summary>
    public AppSettings CaptureSettings()
    {
        return new AppSettings
        {
            MonospaceOnly = _monospaceOnly,
            JapaneseOnly = _japaneseOnly,
            SampleText = _sampleText,
            CustomSampleText = _customSampleText,
            FontSize = _fontSize,
            StyleIndex = _styleIndex,
            ForegroundColor = _previewForegroundColor.ToString(),
            BackgroundColor = _previewBackgroundColor.ToString(),
            Favorites = MergeFavoritesForSave(),
            UserInstalledFonts = _userInstalled
                .Select(kv => new UserInstalledFont
                {
                    RealName = kv.Key,
                    InstalledPath = kv.Value,
                })
                .ToList(),
        };
    }

    /// <summary>
    /// Build the favorites list to persist by merging:
    ///  - the original saved order (so ghost entries keep their slot for when
    ///    the missing font is reinstalled),
    ///  - currently-favorited entries (kept where the user placed them),
    ///  - newly-favorited entries that weren't in the saved order (appended).
    /// Any name from the original list that the user explicitly unfavorited
    /// this session is dropped.
    /// </summary>
    private List<string> MergeFavoritesForSave()
    {
        var current = new HashSet<string>(
            Favorites.Select(f => f.Property.RealName),
            StringComparer.OrdinalIgnoreCase);

        var result = new List<string>(_originalFavoritesOrder.Count + Favorites.Count);
        var emitted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Pass 1: walk the original save order, keeping ghost entries and
        // entries that are still favorited.
        foreach (var name in _originalFavoritesOrder)
        {
            if (emitted.Contains(name)) continue;
            if (_ghostFavorites.Contains(name) || current.Contains(name))
            {
                result.Add(name);
                emitted.Add(name);
            }
        }

        // Pass 2: append newly added favorites (not present in the original
        // saved order) in their current collection order.
        foreach (var item in Favorites)
        {
            var name = item.Property.RealName;
            if (emitted.Add(name)) result.Add(name);
        }

        return result;
    }

    private static Color ParseColor(string? value, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(value)) return fallback;
        return Color.TryParse(value, out var c) ? c : fallback;
    }

    public void ClearFilter() => FilterText = string.Empty;

    /// <summary>
    /// 現在のお気に入り（生きている項目 + ゴースト）を、保存と同じ並び順で
    /// 1 行 1 RealName のテキストに整形する。先頭にコメントを 2 行入れて
    /// 人間が中身を眺めても何のファイルか分かるようにする。
    /// </summary>
    public string ExportFavoritesAsText()
    {
        // 並び順は MergeFavoritesForSave() に揃える（保存ファイルと同じ並び）。
        var ordered = MergeFavoritesForSave();
        var sb = new StringBuilder(64 + ordered.Count * 32);
        sb.AppendLine("# WaFont Explorer favorites");
        sb.AppendLine("# One font (RealName) per line. Lines starting with '#' are comments.");
        sb.AppendLine();
        foreach (var name in ordered)
            sb.AppendLine(name);
        return sb.ToString();
    }

    /// <summary>
    /// テキスト形式のお気に入りリストを取り込む。マージ動作（既存お気に入りは
    /// 削除しない）。各行を RealName として扱い、インストール済みなら
    /// その項目の <see cref="FontItemViewModel.IsFavorite"/> を true にし、
    /// 未インストールならゴーストお気に入りとして登録する。
    /// 戻り値は実際に追加された件数（既にお気に入りだった行は数えない）。
    /// </summary>
    public int ImportFavoritesFromText(string content)
    {
        if (string.IsNullOrEmpty(content)) return 0;

        var byName = new Dictionary<string, FontItemViewModel>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in _allItems)
            byName.TryAdd(item.Property.RealName, item);

        // _originalFavoritesOrder は List<string> で Contains が遅いので
        // 取り込み中だけ Set を併用して O(1) チェックする。
        var orderSet = new HashSet<string>(_originalFavoritesOrder, StringComparer.OrdinalIgnoreCase);

        int added = 0;
        // CRLF / LF どちらでも来るので、'\n' で分割してから '\r' を落とす。
        foreach (var rawLine in content.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r').Trim();
            if (line.Length == 0) continue;
            if (line[0] == '#') continue;

            if (byName.TryGetValue(line, out var item))
            {
                if (!item.IsFavorite)
                {
                    item.IsFavorite = true;
                    added++;
                }
            }
            else
            {
                // 未インストールフォント: ゴーストとして覚えるだけ。
                // ゴーストは _originalFavoritesOrder に載っていないと
                // MergeFavoritesForSave で出力されないため、両方に追加する。
                if (_ghostFavorites.Add(line))
                    added++;
            }

            if (orderSet.Add(line))
                _originalFavoritesOrder.Add(line);
        }
        return added;
    }

    /// <summary>
    /// プレビュー関連設定（サンプル / サイズ / スタイル / 前景色 / 背景色）を
    /// 既定値に戻す。フィルター系や _customSampleText は触らないので、
    /// 「カスタム」プリセットを再選択すれば直前のカスタム文字列が復元される。
    /// 公開 setter 経由で値を入れるので、各バインディングも自動で更新される。
    /// </summary>
    public void ResetPreviewSettings()
    {
        SampleText = DefaultSampleText;
        FontSize = DefaultFontSize;
        StyleIndex = 0;
        PreviewForegroundColor = Colors.Black;
        PreviewBackgroundColor = Colors.White;
    }

    /// <summary>
    /// D&amp;D 等で受け取ったフォントファイルを一時プレビュー対象として追加する。
    /// 同じ RealName のものが既にあれば追加せず、その既存項目を返す
    /// （連打や同一ファイルの重複ドロップを吸収する）。
    /// 失敗した場合は null を返す。
    /// </summary>
    public FontItemViewModel? AddDroppedFont(string filePath)
    {
        var loaded = FontFileLoader.Load(filePath);
        if (loaded is null) return null;

        // 同名（既インストール、または既にドロップ済み）なら何もしない。
        foreach (var existing in _allItems)
        {
            if (string.Equals(existing.Property.RealName, loaded.Property.RealName,
                              StringComparison.OrdinalIgnoreCase))
            {
                return existing;
            }
        }

        // Avalonia の StandardAssetLoader は file:// を解決しないため、
        // DroppedFontCollection に (familyName -> 絶対パス) を登録し、
        // そこから返ってくる "fonts:dropped#FamilyName" な FontFamily を使う。
        var fullPath = Path.GetFullPath(filePath);
        var family = DroppedFontCollection.Instance.Register(
            loaded.Property.DisplayName, fullPath);
        var vm = new FontItemViewModel(loaded.Property, this, family, fullPath);

        // 過去にお気に入りだったフォント（ゴースト）が再登場した場合は
        // お気に入り状態を復活させる。これによりインストール → アンインストール
        // → 再 D&D の往復でお気に入りが失われない。
        if (_ghostFavorites.Remove(loaded.Property.RealName))
            vm.IsFavorite = true;

        // ドロップしたフォントは一覧の先頭に表示したいので _allItems の頭に挿入。
        _allItems.Insert(0, vm);
        Refilter();
        return vm;
    }

    /// <summary>
    /// <paramref name="item"/> を per-user 領域にインストールする。
    /// 同名ファイルが既に存在する場合は <see cref="FontInstallStatus.AlreadyExists"/>
    /// を返すので、UI 側で確認ダイアログを出した上で
    /// <paramref name="overwriteIfExists"/> を <c>true</c> にして再呼び出しする。
    /// 成功時は <see cref="FontItemViewModel.MarkInstalled"/> 経由で表示状態を更新する。
    /// </summary>
    public FontInstallResult InstallFont(FontItemViewModel item, bool overwriteIfExists)
    {
        if (!InstallerSupported || item.FilePath is null)
            return new FontInstallResult(FontInstallStatus.Failed,
                ErrorMessage: "Not installable.");

        var result = FontInstallerFactory.Instance.Install(
            item.FilePath, item.Property.RealName, overwriteIfExists);

        if (result.Status == FontInstallStatus.Installed && result.InstalledPath is not null)
        {
            item.MarkInstalled(result.InstalledPath);
            _userInstalled[item.Property.RealName] = result.InstalledPath;
        }
        return result;
    }

    /// <summary>
    /// <paramref name="item"/> を per-user 領域からアンインストールする。
    /// アンインストールに成功したらマスタ一覧から取り除き、
    /// お気に入り扱いだった場合はゴーストお気に入りに降格させる
    /// （後で再インストールしたとき、お気に入り状態が自動的に戻るように）。
    /// </summary>
    public bool UninstallFont(FontItemViewModel item)
    {
        if (!InstallerSupported || item.InstalledPath is null) return false;

        var ok = FontInstallerFactory.Instance.Uninstall(
            item.InstalledPath, item.Property.RealName);
        if (!ok) return false;

        var realName = item.Property.RealName;
        _userInstalled.Remove(realName);
        item.MarkUninstalled();

        // お気に入り状態を保ちたいので、ゴーストに降格させてから一覧から外す。
        // _originalFavoritesOrder に存在しなければ追加もしておく
        // （MergeFavoritesForSave がそれを参照するため）。
        if (item.IsFavorite)
        {
            _ghostFavorites.Add(realName);
            if (!_originalFavoritesOrder.Contains(realName, StringComparer.OrdinalIgnoreCase))
                _originalFavoritesOrder.Add(realName);
            item.IsFavorite = false; // OnFavoriteChanged が Favorites から削除する
        }

        _allItems.Remove(item);
        Refilter();
        return true;
    }

    /// <summary>
    /// Called by <see cref="FontItemViewModel"/> whenever its IsFavorite flag
    /// flips. We add/remove the same VM instance from <see cref="Favorites"/>;
    /// because the main list and favorites pane share that instance, the
    /// CheckBox state stays consistent on both sides without further work.
    /// </summary>
    public void OnFavoriteChanged(FontItemViewModel item)
    {
        if (item.IsFavorite)
        {
            if (!Favorites.Contains(item))
                Favorites.Add(item);
        }
        else
        {
            Favorites.Remove(item);
        }
        RaisePropertyChanged(nameof(FavoritesTitle));
    }

    private void Refilter()
    {
        var filter = _filterText?.Trim() ?? string.Empty;

        Fonts.Clear();
        foreach (var item in _allItems)
        {
            var f = item.Property;
            if (_monospaceOnly && !f.IsMonospace) continue;
            if (_japaneseOnly && !f.IsJapanese) continue;
            if (filter.Length > 0 &&
                f.DisplayName.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            Fonts.Add(item);
        }

        RaisePropertyChanged(nameof(FontCountTitle));
    }
}
