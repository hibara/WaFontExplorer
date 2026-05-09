using System;
using Avalonia.Media;
using WaFontExplorer.App.Resources;
using WaFontExplorer.Fonts;

namespace WaFontExplorer.App;

/// <summary>
/// Wraps a <see cref="FontProperty"/> together with a back-reference to the
/// owning <see cref="MainWindowViewModel"/>, so that per-item bindings can
/// reach shared preview settings (SampleText / FontSize / Style).
/// Also exposes a strongly-typed <see cref="FontFamily"/>; binding directly to
/// a string under compiled bindings does NOT invoke FontFamily's TypeConverter,
/// which silently falls back to the default font.
/// A single instance is shared between the main list pane and the favorites
/// pane, so toggling <see cref="IsFavorite"/> from either side stays in sync.
/// </summary>
public sealed class FontItemViewModel : ViewModelBase
{
    private bool _isFavorite;
    private string? _installedPath;

    public FontProperty Property { get; }
    public MainWindowViewModel Owner { get; }
    public FontFamily Family { get; }

    /// <summary>
    /// 未インストールのフォントファイル（D&D 等で読み込んだもの）の場合は
    /// その物理ファイルパスが入る。インストール済みフォントなら null。
    /// </summary>
    public string? FilePath { get; }

    /// <summary>
    /// per-user スコープで自分でインストールしたフォントの実体パス。null の場合
    /// 「ユーザーインストール済み」ではない（システムフォント or D&D ホスト）。
    /// <see cref="MarkInstalled"/> / <see cref="MarkUninstalled"/> で更新する。
    /// </summary>
    public string? InstalledPath
    {
        get => _installedPath;
        private set => _installedPath = value;
    }

    /// <summary>
    /// 自分が per-user インストールしたフォントかどうか。右クリックメニューの
    /// 「アンインストール」項目の表示判定に使う。
    /// </summary>
    public bool IsUserInstalled => _installedPath is not null;

    /// <summary>
    /// D&amp;D 等で読み込まれた、まだインストールしていないフォントかどうか。
    /// インストール済みになったら false に転じる（DisplayDescription も追従）。
    /// </summary>
    public bool IsDropped => FilePath is not null && _installedPath is null;

    /// <summary>
    /// 右クリックメニューの「インストール」項目を表示するかどうか。
    /// プラットフォームが per-user インストールに対応していない場合 false。
    /// </summary>
    public bool CanInstall => IsDropped && Owner.InstallerSupported;

    /// <summary>右クリックメニューの「アンインストール」項目を表示するかどうか。</summary>
    public bool CanUninstall => IsUserInstalled && Owner.InstallerSupported;

    /// <summary>「インストール」または「アンインストール」のいずれかが表示される
    /// 状態か。コピー系メニュー項目との間に入れるセパレータの表示判定に使う。</summary>
    public bool HasInstallActions => CanInstall || CanUninstall;

    /// <summary>
    /// Localized "Name / RealName  ( Monospace, Japanese available )" line.
    /// Built here (not on FontProperty) so that the Fonts library stays
    /// language-agnostic and FontDump can keep emitting English diagnostics.
    /// </summary>
    public string DisplayDescription
    {
        get
        {
            var name = Property.DisplayIsReal
                ? Property.DisplayName
                : $"{Property.DisplayName} / {Property.RealName}";

            var meta = new List<string>(3);
            if (IsDropped) meta.Add(Strings.MetaDroppedFont);
            else if (IsUserInstalled) meta.Add(Strings.MetaUserInstalledFont);
            if (Property.IsMonospace) meta.Add(Strings.MetaMonospace);
            if (Property.IsJapanese) meta.Add(Strings.MetaJapaneseAvailable);

            return meta.Count == 0
                ? name
                : $"{name}  ( {string.Join(", ", meta)} )";
        }
    }

    public bool IsFavorite
    {
        get => _isFavorite;
        set
        {
            if (Set(ref _isFavorite, value))
                Owner.OnFavoriteChanged(this);
        }
    }

    public FontItemViewModel(
        FontProperty property,
        MainWindowViewModel owner,
        FontFamily? droppedFamily = null,
        string? filePath = null)
    {
        Property = property;
        Owner = owner;
        FilePath = filePath;

        // D&D 由来の場合は呼び出し側 (MainWindowViewModel.AddDroppedFont) が
        // DroppedFontCollection に登録済みの FontFamily を渡してくる。
        // インストール済みフォントなら従来どおり名前ベースで OS 解決させる。
        Family = droppedFamily ?? new FontFamily(property.RealName);
    }

    /// <summary>
    /// per-user インストール完了時に呼ばれる。<see cref="IsDropped"/> を false に、
    /// <see cref="IsUserInstalled"/> を true にし、関連プロパティを更新通知する。
    /// </summary>
    public void MarkInstalled(string installedPath)
    {
        if (string.Equals(_installedPath, installedPath, StringComparison.Ordinal))
            return;
        _installedPath = installedPath;
        RaiseInstallStateChanged();
    }

    /// <summary>per-user アンインストール完了時に呼ばれる。</summary>
    public void MarkUninstalled()
    {
        if (_installedPath is null) return;
        _installedPath = null;
        RaiseInstallStateChanged();
    }

    private void RaiseInstallStateChanged()
    {
        RaisePropertyChanged(nameof(InstalledPath));
        RaisePropertyChanged(nameof(IsUserInstalled));
        RaisePropertyChanged(nameof(IsDropped));
        RaisePropertyChanged(nameof(CanInstall));
        RaisePropertyChanged(nameof(CanUninstall));
        RaisePropertyChanged(nameof(HasInstallActions));
        RaisePropertyChanged(nameof(DisplayDescription));
    }
}
