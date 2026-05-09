<div align="center">

<img src="images/main-icon_80x80.png" alt="WaFont Explorer icon" width="80" height="80">

# WaFont Explorer

**和文フォントの一覧・比較・お気に入り管理を 1 画面で完結させるWindowsフォントビューワー**

[English](README.en.md) ・ 日本語

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![Avalonia](https://img.shields.io/badge/Avalonia-11.2-8B5CF6)
![Platforms](https://img.shields.io/badge/Platforms-Windows-blue)
![License](https://img.shields.io/badge/License-MIT-green)

<img src="images/screen-shot-ja.png" alt="WaFont Explorer スクリーンショット" width="900">

</div>

---

## 概要

**WaFont Explorer** は、Windowsで動作し、システムにインストールされているフォントを一覧表示しながら、サンプルテキストの見え方をその場で比較できる、フォントビューワーです。日本語環境で「和文として使えるフォントだけを絞り込みたい」「等幅フォントだけ並べたい」「お気に入りを書き出して別マシンに持っていきたい」といった使い方ができます。

ベースとなったアイデアは、HOSOKAWA Jun 氏の **Quick Font Comparer** (Delphi / FireMonkey) で、本プロジェクトはそれを参考にしつつ .NET 10 + Avalonia UI で完全に書き起こしたものです。

## 主な機能

- **フォント一覧と即時プレビュー**
  インストール済みフォントを 1 行ずつサンプル表示。スクロールするだけで比較できます。
- **絞り込みフィルター**
  フォント名のインクリメンタル検索 + 「等幅」「日本語対応」の組み合わせ絞り込み。
- **サンプルテキスト**
  プリセット (英文、日本語、混在 など) + 任意のカスタム文を入力して全フォントに即反映。
- **プレビュー設定**
  サイズ、スタイル (Regular / Bold / Italic / Bold Italic)、前景色・背景色をワンクリックで変更。
- **お気に入り**
  チェックを入れたフォントを右ペインに集約。エクスポート / インポート (UTF-8 テキスト) で他環境と共有可能。
- **ドラッグ＆ドロップでの一時プレビュー**
  フォントファイル (`.ttf` / `.otf`) をウィンドウに放り込めば、インストールせずにそのセッション中だけ一覧に追加。
- **per-user フォントのインストール / アンインストール**
  ドラッグ＆ドロップしたフォントを右クリックメニューから現ユーザー領域へ恒久インストール、不要になればアンインストール。
- **テーマ切替**
  自動 (OS 追従) / ライト / ダークを即時切替。設定は永続化。
- **多言語 UI**
  英語 / 日本語、または OS のロケールに自動追従。
- **キーボードショートカット**
  `Ctrl+F` フィルターへフォーカス、`Ctrl++` / `Ctrl+-` プレビューサイズ増減、`Ctrl+0` サイズ既定値復帰、ほか。
- **クリップボードコピー**
  右クリックメニューから「ファミリー名」「フルネーム」をコピー。
- **設定の永続化**
  ウィンドウサイズ、お気に入り、サンプル文、テーマ、言語などすべて自動保存。

## 動作環境

- Windows 10 / 11
- 実行には [.NET 10 Runtime](https://dotnet.microsoft.com/download) (もしくは Self-contained ビルド) が必要

## ビルド方法

```bash
# .NET 10 SDK (10.0.203 以降) が必要です
git clone https://github.com/hibara/WaFontExplorer.git
cd WaFontExplorer
dotnet build src/WaFontExplorer.App/WaFontExplorer.App.csproj -c Release
dotnet run --project src/WaFontExplorer.App/WaFontExplorer.App.csproj
```

ソリューション構成は以下の 2 プロジェクトです:

| プロジェクト | 役割 |
|---|---|
| `WaFontExplorer.App` | Avalonia UI アプリ本体 (View / ViewModel / 設定 / リソース) |
| `WaFontExplorer.Fonts` | プラットフォーム横断のフォント列挙・読み込みロジック |

## 使い方のヒント

- **左ペイン**: 全フォント一覧。チェックを入れるとお気に入りに昇格。
- **右ペイン**: お気に入りだけを集めたビュー。エクスポート / インポートはここの内容が対象。
- **ドラッグ＆ドロップ**: フォントファイルをウィンドウへドロップすると一覧に「(ドロップ済み)」として加わります。右クリック → インストールで恒久化できます。
- **言語切替**: ヘルプメニュー → 言語。切替には再起動が必要です。
- **テーマ切替**: ヘルプメニュー → テーマ。即時反映。

## 謝辞

本プロジェクトは以下のソフトウェアから着想を得ています。

**Quick Font Comparer** by HOSOKAWA Jun
<https://bitbucket.org/JunHosokawa/quickfontcomparer>

オリジナルは Delphi / FireMonkey で開発されています。本プロジェクトは .NET 10 / Avalonia UI による完全な再実装であり、オリジナルとコードを共有していません。

## ライセンス

本プロジェクトは MIT License の下で公開しています。詳細は [LICENSE](LICENSE) を参照してください。
