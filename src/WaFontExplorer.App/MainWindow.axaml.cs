using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using WaFontExplorer.App.Resources;

namespace WaFontExplorer.App;

public partial class MainWindow : Window
{
    private readonly AppSettings _initialSettings;

    // Track Normal-state geometry independent of the current WindowState so
    // that closing while maximized still saves a usable Normal-mode size.
    private PixelPoint _normalPosition;
    private double _normalWidth;
    private double _normalHeight;

    public MainWindow()
    {
        AvaloniaXamlLoader.Load(this);

        _initialSettings = SettingsStore.LoadOrDefault();
        DataContext = new MainWindowViewModel(_initialSettings);

        ApplyWindowGeometry(_initialSettings);
        ApplyLanguageRadioState(_initialSettings.LanguageChoice);
        ApplyThemeRadioState(_initialSettings.ThemeChoice);

        // Seed the normal-state trackers from whatever we just applied so the
        // first PositionChanged/SizeChanged events don't overwrite them with
        // pre-init values.
        _normalPosition = Position;
        _normalWidth = Width;
        _normalHeight = Height;

        PositionChanged += OnPositionChanged;
        Closing += OnWindowClosing;
        Opened += OnWindowOpened;

        // フォントファイルの D&D を有効化。DragDrop.AllowDrop は XAML 側で設定済み。
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DropEvent, OnDrop);

#if DEBUG
        // Debug ビルドでのみ Avalonia DevTools を有効化。F12 で開く。
        // Release ビルドには含めない（Avalonia.Diagnostics への参照は残るが、
        // この呼び出しが無いと F12 ハンドラがアタッチされず実害は無い）。
        this.AttachDevTools();
#endif
    }

    private void ApplyWindowGeometry(AppSettings s)
    {
        // Always apply persisted Normal-mode size; if state is Maximized,
        // we'll still want to remember this size for un-maximizing later.
        Width = s.WindowWidth;
        Height = s.WindowHeight;

        if (s.WindowX is double x && s.WindowY is double y)
        {
            var pos = new PixelPoint((int)x, (int)y);
            if (IsPositionVisible(pos, s.WindowWidth, s.WindowHeight))
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Position = pos;
            }
            // Otherwise leave WindowStartupLocation at its XAML default
            // (CenterScreen) so we don't end up off-screen.
        }

        // Defer Maximized state until the window is actually shown, otherwise
        // the platform may fight with our Position/Size assignments.
        // Handled in OnWindowOpened.
    }

    /// <summary>
    /// Reflect the persisted language choice on the Help &gt; Language radio
    /// items. The actual switch happens at startup via Program.ApplyCulture;
    /// this is purely visual.
    /// </summary>
    private void ApplyLanguageRadioState(string? choice)
    {
        var auto = this.FindControl<MenuItem>("LangAutoItem");
        var en = this.FindControl<MenuItem>("LangEnItem");
        var ja = this.FindControl<MenuItem>("LangJaItem");
        if (auto is null || en is null || ja is null) return;

        var c = string.IsNullOrWhiteSpace(choice) ? "auto" : choice;
        auto.IsChecked = c == "auto";
        en.IsChecked = c == "en";
        ja.IsChecked = c == "ja";
    }

    /// <summary>
    /// Heuristic: consider the saved position usable if any of the connected
    /// screens' working area contains the top-left point. Avoids restoring
    /// onto a monitor that no longer exists.
    /// </summary>
    private bool IsPositionVisible(PixelPoint topLeft, double width, double height)
    {
        var screens = Screens;
        if (screens?.All is null || screens.All.Count == 0) return true;

        // Require at least the title bar area (top-left corner plus a small
        // chunk to the right) to lie within some screen's working area.
        var probe = new PixelRect(topLeft.X, topLeft.Y, 64, 32);
        foreach (var s in screens.All)
        {
            if (s.WorkingArea.Intersects(probe)) return true;
        }
        return false;
    }

    private void OnWindowOpened(object? sender, System.EventArgs e)
    {
        // Apply maximized state after the window exists; setting it earlier
        // can cause flicker or be overridden during initial layout.
        if (_initialSettings.WindowState == WindowState.Maximized)
            WindowState = WindowState.Maximized;

        // Restore pane split ratio.
        if (this.FindControl<Grid>("PaneGrid") is { } grid && grid.ColumnDefinitions.Count >= 3)
        {
            var left = _initialSettings.LeftPaneStar;
            var right = _initialSettings.RightPaneStar;
            if (left > 0 && right > 0)
            {
                grid.ColumnDefinitions[0].Width = new GridLength(left, GridUnitType.Star);
                grid.ColumnDefinitions[2].Width = new GridLength(right, GridUnitType.Star);
            }
        }
    }

    private void OnPositionChanged(object? sender, PixelPointEventArgs e)
    {
        if (WindowState == WindowState.Normal)
            _normalPosition = Position;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var result = base.ArrangeOverride(finalSize);
        if (WindowState == WindowState.Normal)
        {
            _normalWidth = finalSize.Width;
            _normalHeight = finalSize.Height;
        }
        return result;
    }

    private void OnWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        var settings = vm.CaptureSettings();
        FillPersistenceSettings(settings);
        SettingsStore.Save(settings);
    }

    /// <summary>
    /// Stamp window/pane geometry plus the (unchanged) language choice onto
    /// the captured ViewModel settings before we hand them to SettingsStore.
    /// Shared so a manual save (e.g. from the language switcher) writes the
    /// same kind of snapshot a normal window-close would.
    /// </summary>
    private void FillPersistenceSettings(AppSettings settings)
    {
        settings.WindowX = _normalPosition.X;
        settings.WindowY = _normalPosition.Y;
        settings.WindowWidth = _normalWidth > 0 ? _normalWidth : Width;
        settings.WindowHeight = _normalHeight > 0 ? _normalHeight : Height;
        settings.WindowState = WindowState;

        if (this.FindControl<Grid>("PaneGrid") is { } grid && grid.ColumnDefinitions.Count >= 3)
        {
            var leftActual = grid.ColumnDefinitions[0].ActualWidth;
            var rightActual = grid.ColumnDefinitions[2].ActualWidth;
            var total = leftActual + rightActual;
            if (total > 0)
            {
                settings.LeftPaneStar = leftActual / total;
                settings.RightPaneStar = rightActual / total;
            }
        }

        // Always overwrite the captured choice with the one we tracked since
        // load. CaptureSettings has no knowledge of language and would always
        // emit the AppSettings default, which would silently revert the
        // user's choice on every save.
        settings.LanguageChoice = string.IsNullOrWhiteSpace(_initialSettings.LanguageChoice)
            ? "auto"
            : _initialSettings.LanguageChoice;

        // 同じ理由でテーマ選択もここで上書きする。
        settings.ThemeChoice = NormalizeTheme(_initialSettings.ThemeChoice);
    }

    /// <summary>
    /// グローバルなキーボードショートカット:
    /// <list type="bullet">
    ///   <item><description><c>Ctrl+F</c> — フィルター TextBox にフォーカス + 全選択</description></item>
    ///   <item><description><c>Ctrl+Plus / Ctrl+Add</c> — フォントサイズを +1（上限 200）</description></item>
    ///   <item><description><c>Ctrl+Minus / Ctrl+Subtract</c> — フォントサイズを -1（下限 8）</description></item>
    ///   <item><description><c>Ctrl+0 / Ctrl+NumPad0</c> — フォントサイズを既定値に戻す</description></item>
    /// </list>
    /// 終了は Windows 流儀の Alt+F4 に任せる方針なので Ctrl+Q は割り当てない。
    /// 既定の Window バブルを利用するので、TextBox 等にフォーカスが居ても
    /// 各コントロールが消費しない限りここまで来る。
    /// </summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled) return;
        if (DataContext is not MainWindowViewModel vm) return;

        // Ctrl 単独の組み合わせのみを対象。Shift / Alt が混ざる組合せは
        // OS / 他のハンドラに譲るため弾く。
        var mods = e.KeyModifiers;
        if ((mods & KeyModifiers.Control) == 0) return;
        if ((mods & (KeyModifiers.Alt | KeyModifiers.Meta)) != 0) return;

        switch (e.Key)
        {
            case Key.F:
                FocusFilterBox();
                e.Handled = true;
                break;

            // OemPlus は US 配列の "=" キー（Shift 併用で "+"）。Add は NumPad の "+"。
            case Key.OemPlus:
            case Key.Add:
                vm.FontSize = Math.Min(200d, vm.FontSize + 1d);
                e.Handled = true;
                break;

            case Key.OemMinus:
            case Key.Subtract:
                vm.FontSize = Math.Max(8d, vm.FontSize - 1d);
                e.Handled = true;
                break;

            case Key.D0:
            case Key.NumPad0:
                vm.FontSize = MainWindowViewModel.DefaultFontSize;
                e.Handled = true;
                break;
        }
    }

    private void FocusFilterBox()
    {
        var box = this.FindControl<TextBox>("FilterBox");
        if (box is null) return;
        box.Focus();
        // 既存のフィルター文字列が残っていてもすぐ打ち直せるように全選択。
        box.SelectAll();
    }

    private void OnClearFilterClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
            vm.ClearFilter();
    }

    private void OnAboutClick(object? sender, RoutedEventArgs e)
    {
        var dlg = new AboutWindow();
        dlg.ShowDialog(this);
    }

    private void OnExitClick(object? sender, RoutedEventArgs e)
    {
        // 通常の Close 経路をたどることで OnClosing 等の保存処理が走る。
        Close();
    }

    private void OnResetPreviewClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
            vm.ResetPreviewSettings();
    }

    private async void OnExportFavoritesClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        var top = TopLevel.GetTopLevel(this);
        if (top?.StorageProvider is null) return;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = Strings.ExportFavoritesDialogTitle,
            SuggestedFileName = "favorites.txt",
            DefaultExtension = "txt",
            FileTypeChoices =
            [
                new FilePickerFileType(Strings.FavoritesFileTypeText)
                {
                    Patterns = ["*.txt"],
                },
            ],
        });
        if (file is null) return;

        try
        {
            var content = vm.ExportFavoritesAsText();
            await using var stream = await file.OpenWriteAsync();
            await using var writer = new StreamWriter(stream, new UTF8Encoding(false));
            await writer.WriteAsync(content);
        }
        catch
        {
            // 書き込み失敗（権限不足・ロックなど）は静かに諦める。
            // フォントブラウザでお気に入りエクスポート程度の機能なので
            // クラッシュさせる意味も、エラーダイアログを出すほどでもない。
        }
    }

    private async void OnImportFavoritesClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        var top = TopLevel.GetTopLevel(this);
        if (top?.StorageProvider is null) return;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Strings.ImportFavoritesDialogTitle,
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType(Strings.FavoritesFileTypeText)
                {
                    Patterns = ["*.txt"],
                },
            ],
        });
        if (files.Count == 0) return;

        try
        {
            await using var stream = await files[0].OpenReadAsync();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            var content = await reader.ReadToEndAsync();
            // マージのみ（既存お気に入りを破壊しない）。件数は今回 UI に出さない。
            vm.ImportFavoritesFromText(content);
        }
        catch
        {
            // 読み込み失敗は静かに諦める（同上）。
        }
    }

    /// <summary>
    /// 受け付けるフォントファイルの拡張子。.ttc / .otc は複数フェイスを
    /// 含むコレクションだが、SkiaSharp は最初のフェイスとしてロードする。
    /// </summary>
    private static readonly string[] FontFileExtensions =
        { ".ttf", ".otf", ".ttc", ".otc" };

    private static bool LooksLikeFontFile(string path) =>
        FontFileExtensions.Any(ext =>
            path.EndsWith(ext, StringComparison.OrdinalIgnoreCase));

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        // ファイルだけ受け付ける（テキスト等は弾く）。
        if (!e.Data.Contains(DataFormats.Files))
        {
            e.DragEffects = DragDropEffects.None;
            return;
        }
        e.DragEffects = DragDropEffects.Copy;
    }

    private void OnDrop(object? sender, DragEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        var files = e.Data.GetFiles();
        if (files is null) return;

        FontItemViewModel? lastAdded = null;
        foreach (var item in files)
        {
            // ローカルファイル前提。シェル拡張等から URL が来た場合は弾く。
            var localPath = item.TryGetLocalPath();
            if (string.IsNullOrEmpty(localPath)) continue;
            if (!LooksLikeFontFile(localPath)) continue;

            var added = vm.AddDroppedFont(localPath);
            if (added is not null) lastAdded = added;
        }

        // 最後に追加した（または既にあった同名）項目をリストでハイライト
        // できると親切なので、お気に入りペインではなくフォントペインを選択する。
        if (lastAdded is not null)
        {
            var list = this.FindControl<ListBox>("FontList");
            if (list is not null)
            {
                list.SelectedItem = lastAdded;
                list.ScrollIntoView(lastAdded);
            }
        }
    }

    /// <summary>
    /// テーマ選択 (auto / light / dark) のラジオ状態を現在値に揃える。
    /// 言語と異なりテーマは即時反映なので、再起動を促す UI は不要。
    /// </summary>
    private void ApplyThemeRadioState(string? choice)
    {
        var auto = this.FindControl<MenuItem>("ThemeAutoItem");
        var light = this.FindControl<MenuItem>("ThemeLightItem");
        var dark = this.FindControl<MenuItem>("ThemeDarkItem");
        if (auto is null || light is null || dark is null) return;

        var c = NormalizeTheme(choice);
        auto.IsChecked = c == "auto";
        light.IsChecked = c == "light";
        dark.IsChecked = c == "dark";
    }

    private static string NormalizeTheme(string? c) => c switch
    {
        "light" => "light",
        "dark" => "dark",
        _ => "auto",
    };

    private void OnThemeAutoClick(object? sender, RoutedEventArgs e) =>
        ApplyAndPersistTheme("auto");

    private void OnThemeLightClick(object? sender, RoutedEventArgs e) =>
        ApplyAndPersistTheme("light");

    private void OnThemeDarkClick(object? sender, RoutedEventArgs e) =>
        ApplyAndPersistTheme("dark");

    /// <summary>
    /// テーマを切り替え、即時に Application.RequestedThemeVariant に反映し、
    /// 設定ファイルにも書き出す。同じ値を再選択された場合はラジオ状態を整える
    /// だけで何もしない。
    /// </summary>
    private void ApplyAndPersistTheme(string choice)
    {
        var current = NormalizeTheme(_initialSettings.ThemeChoice);
        if (string.Equals(current, choice, StringComparison.Ordinal))
        {
            // ラジオが暴れないように現在値で再描画。
            ApplyThemeRadioState(current);
            return;
        }

        if (Application.Current is { } app)
            app.RequestedThemeVariant = App.ParseThemeVariant(choice);

        _initialSettings.ThemeChoice = choice;
        ApplyThemeRadioState(choice);

        // 言語切替と同じく即時保存する。
        if (DataContext is MainWindowViewModel vm)
        {
            var settings = vm.CaptureSettings();
            FillPersistenceSettings(settings);
            SettingsStore.Save(settings);
        }
    }

    private void OnLanguageAutoClick(object? sender, RoutedEventArgs e) =>
        _ = HandleLanguageChoiceAsync("auto");

    private void OnLanguageEnglishClick(object? sender, RoutedEventArgs e) =>
        _ = HandleLanguageChoiceAsync("en");

    private void OnLanguageJapaneseClick(object? sender, RoutedEventArgs e) =>
        _ = HandleLanguageChoiceAsync("ja");

    /// <summary>
    /// Persist the new language choice and offer a restart. If the user
    /// declines, the change still applies on the next launch. Picking the
    /// already-active choice is a no-op.
    /// </summary>
    private async Task HandleLanguageChoiceAsync(string choice)
    {
        var current = string.IsNullOrWhiteSpace(_initialSettings.LanguageChoice)
            ? "auto"
            : _initialSettings.LanguageChoice;

        // Reset radios to reflect current choice; we'll re-set below if needed.
        ApplyLanguageRadioState(current);

        if (string.Equals(current, choice, StringComparison.Ordinal))
            return;

        // Persist immediately so even if the user closes the restart dialog
        // via the X button, the change still takes effect next launch.
        if (DataContext is not MainWindowViewModel vm) return;
        var settings = vm.CaptureSettings();
        FillPersistenceSettings(settings);
        settings.LanguageChoice = choice;
        SettingsStore.Save(settings);

        // Update our cached copy so a subsequent click compares correctly.
        _initialSettings.LanguageChoice = choice;
        ApplyLanguageRadioState(choice);

        var restart = await ShowConfirmAsync(
            this, Strings.LangChangedTitle, Strings.LangChangedMessage);

        if (restart)
            RelaunchSelf();
    }

    /// <summary>
    /// Spawn a fresh instance of ourselves and close this one. We use
    /// Environment.ProcessPath so this works for both "dotnet run" and a
    /// published single-file binary.
    /// </summary>
    private void RelaunchSelf()
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = exe,
                    UseShellExecute = true,
                });
            }
        }
        catch
        {
            // If the relaunch fails, falling back to "applies on next start"
            // is acceptable; we already saved the new choice above.
        }
        Close();
    }

    /// <summary>
    /// Minimal modal Yes/No dialog. Avalonia ships no MessageBox, and pulling
    /// in MessageBox.Avalonia for a single confirmation isn't worth the
    /// dependency.
    /// </summary>
    private static Task<bool> ShowConfirmAsync(Window owner, string title, string message)
    {
        var tcs = new TaskCompletionSource<bool>();

        var yesBtn = new Button
        {
            Content = Strings.YesButton,
            IsDefault = true,
            MinWidth = 80,
        };
        var noBtn = new Button
        {
            Content = Strings.NoButton,
            IsCancel = true,
            MinWidth = 80,
            Margin = new Thickness(8, 0, 0, 0),
        };

        var btnPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 0),
        };
        btnPanel.Children.Add(yesBtn);
        btnPanel.Children.Add(noBtn);

        var content = new StackPanel { Margin = new Thickness(20) };
        content.Children.Add(new TextBlock
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
        });
        content.Children.Add(btnPanel);

        var dlg = new Window
        {
            Title = title,
            Width = 380,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false,
            Content = content,
        };

        yesBtn.Click += (_, _) => { tcs.TrySetResult(true); dlg.Close(); };
        noBtn.Click += (_, _) => { tcs.TrySetResult(false); dlg.Close(); };
        dlg.Closed += (_, _) => tcs.TrySetResult(false);

        dlg.ShowDialog(owner);
        return tcs.Task;
    }

    /// <summary>
    /// OK ボタンのみの情報ダイアログ。インストール / アンインストール失敗時の
    /// 通知に使う。<see cref="ShowConfirmAsync"/> と同じくモーダル表示。
    /// </summary>
    private static Task ShowInfoAsync(Window owner, string title, string message)
    {
        var tcs = new TaskCompletionSource<bool>();

        var okBtn = new Button
        {
            Content = Strings.OkButton,
            IsDefault = true,
            IsCancel = true,
            MinWidth = 80,
        };

        var btnPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 0),
        };
        btnPanel.Children.Add(okBtn);

        var content = new StackPanel { Margin = new Thickness(20) };
        content.Children.Add(new TextBlock
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
        });
        content.Children.Add(btnPanel);

        var dlg = new Window
        {
            Title = title,
            Width = 380,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false,
            Content = content,
        };

        okBtn.Click += (_, _) => { tcs.TrySetResult(true); dlg.Close(); };
        dlg.Closed += (_, _) => tcs.TrySetResult(true);

        dlg.ShowDialog(owner);
        return tcs.Task;
    }

    /// <summary>
    /// 右クリック → 「このユーザーにインストール」。確認ダイアログを出してから
    /// VM 経由で per-user インストールを実行する。同名ファイルが既に存在する
    /// 場合は二段目の上書き確認ダイアログを出す（ロードマップで決めた仕様）。
    /// </summary>
    private async void OnInstallFontClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (sender is not MenuItem mi || mi.DataContext is not FontItemViewModel item) return;

        var name = item.Property.DisplayName;

        // 1段目: 通常の確認
        var ok = await ShowConfirmAsync(
            this,
            Strings.InstallFontConfirmTitle,
            string.Format(CultureInfo.CurrentUICulture,
                Strings.InstallFontConfirmMessageFormat, name));
        if (!ok) return;

        // 2段目以降: 衝突時は上書き確認
        var result = vm.InstallFont(item, overwriteIfExists: false);
        if (result.Status == FontInstallStatus.AlreadyExists)
        {
            var existing = result.InstalledPath ?? string.Empty;
            var overwrite = await ShowConfirmAsync(
                this,
                Strings.FontAlreadyInstalledTitle,
                string.Format(CultureInfo.CurrentUICulture,
                    Strings.FontAlreadyInstalledMessageFormat, existing));
            if (!overwrite) return;
            result = vm.InstallFont(item, overwriteIfExists: true);
        }

        if (result.Status == FontInstallStatus.Failed)
        {
            await ShowInfoAsync(
                this,
                Strings.FontInstallFailedTitle,
                string.Format(CultureInfo.CurrentUICulture,
                    Strings.FontInstallFailedMessageFormat,
                    result.ErrorMessage ?? string.Empty));
        }
    }

    /// <summary>
    /// 右クリック → 「アンインストール」。確認ダイアログのあと VM 経由で
    /// per-user アンインストールを実行する。失敗時のみ情報ダイアログを出す。
    /// </summary>
    private async void OnUninstallFontClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (sender is not MenuItem mi || mi.DataContext is not FontItemViewModel item) return;

        var name = item.Property.DisplayName;
        var ok = await ShowConfirmAsync(
            this,
            Strings.UninstallFontConfirmTitle,
            string.Format(CultureInfo.CurrentUICulture,
                Strings.UninstallFontConfirmMessageFormat, name));
        if (!ok) return;

        if (!vm.UninstallFont(item))
        {
            await ShowInfoAsync(
                this,
                Strings.FontUninstallFailedTitle,
                Strings.FontUninstallFailedMessage);
        }
    }

    /// <summary>
    /// 右クリック → 「ファミリー名をコピー」。MenuItem の DataContext は
    /// ContextMenu を貼った Grid 経由で FontItemViewModel まで継承される。
    /// </summary>
    private void OnCopyFamilyNameClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem mi && mi.DataContext is FontItemViewModel item)
            _ = CopyToClipboardAsync(item.Property.DisplayName);
    }

    /// <summary>右クリック → 「フル名をコピー」。RealName 側を使う。</summary>
    private void OnCopyFullNameClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem mi && mi.DataContext is FontItemViewModel item)
            _ = CopyToClipboardAsync(item.Property.RealName);
    }

    /// <summary>
    /// Avalonia のクリップボードは TopLevel から取得する。アプリ起動直後など
    /// TopLevel が見つからない場合や、Linux/Wayland の権限拒否などで失敗しても
    /// フォント名コピーごときでクラッシュさせる意味は無いので握り潰す。
    /// </summary>
    private async Task CopyToClipboardAsync(string text)
    {
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null) return;
        try
        {
            await clipboard.SetTextAsync(text);
        }
        catch
        {
            // ignore
        }
    }

    /// <summary>
    /// Open a non-modal DetailWindow for the double-clicked item. The handler
    /// lives on the item-template root, so <c>sender</c>'s DataContext is the
    /// FontItemViewModel that was hit.
    /// </summary>
    private void OnFontItemDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel main) return;
        if (sender is not Control c) return;
        if (c.DataContext is not FontItemViewModel item) return;

        var detail = new DetailWindow(new DetailWindowViewModel(item, main));
        detail.Show(this);
    }
}
