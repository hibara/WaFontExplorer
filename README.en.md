<div align="center">

<img src="images/main-icon_80x80.png" alt="WaFont Explorer icon" width="80" height="80">

# WaFont Explorer

**A font viewer for listing, comparing, and managing favorite Japanese fonts — all in a single window.**

English ・ [日本語](README.md)

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![Avalonia](https://img.shields.io/badge/Avalonia-11.2-8B5CF6)
![Platforms](https://img.shields.io/badge/Platforms-Windows-blue)
![License](https://img.shields.io/badge/License-MIT-green)

<img src="images/screen-shot-en.png" alt="WaFont Explorer screenshot" width="900">

</div>

---

## Overview

**WaFont Explorer** is a font viewer that runs on Windows. It lists every font installed on your system and lets you compare how a sample text looks across them in real time. It is designed for use cases like "show me only the fonts that support Japanese," "list only the monospaced ones," or "export my favorites and bring them to another machine."

The project takes inspiration from **Quick Font Comparer** by HOSOKAWA Jun (Delphi / FireMonkey) and is a full rewrite in .NET 10 + Avalonia UI.

## Features

- **Font list with instant preview**
  Each installed font is rendered as a single sample line. Scroll through and compare at a glance.
- **Filtering**
  Incremental search by font name, combined with optional "Monospace" and "Japanese-capable" filters.
- **Sample text**
  Built-in presets (English, Japanese, Mixed, etc.) plus a free-form custom text that updates every preview instantly.
- **Preview settings**
  Change size, style (Regular / Bold / Italic / Bold Italic), and foreground / background color in one click.
- **Favorites**
  Check fonts to gather them in the right pane. Export and import via UTF-8 text for sharing across machines.
- **Drag-and-drop temporary preview**
  Drop a font file (`.ttf` / `.otf`) onto the window to add it to the list for the current session, without installing it.
- **Per-user install / uninstall**
  Right-click a dropped font to install it permanently into your user-scoped fonts folder, and uninstall it later when no longer needed.
- **Theme switching**
  Auto (follows OS) / Light / Dark, applied immediately. The choice is persisted.
- **Localized UI**
  English / Japanese, or auto-follow the OS locale.
- **Keyboard shortcuts**
  `Ctrl+F` focus the filter, `Ctrl++` / `Ctrl+-` increase / decrease preview size, `Ctrl+0` reset preview size, and more.
- **Copy to clipboard**
  Right-click menu offers "Copy family name" and "Copy full name."
- **Persistent settings**
  Window size, favorites, sample text, theme, language — all saved automatically.

## Requirements

- Windows 10 / 11
- [.NET 10 Runtime](https://dotnet.microsoft.com/download) (or a self-contained build)

## Build

```bash
# Requires .NET 10 SDK (10.0.203 or later)
git clone https://github.com/hibara/WaFontExplorer.git
cd WaFontExplorer
dotnet build src/WaFontExplorer.App/WaFontExplorer.App.csproj -c Release
dotnet run --project src/WaFontExplorer.App/WaFontExplorer.App.csproj
```

The solution consists of two projects:

| Project | Role |
|---|---|
| `WaFontExplorer.App` | Avalonia UI application (View / ViewModel / Settings / Resources) |
| `WaFontExplorer.Fonts` | Cross-platform font enumeration and loading logic |

## Usage tips

- **Left pane**: full font list. Check a row to promote it to favorites.
- **Right pane**: favorites only. Export / Import operate on this pane.
- **Drag-and-drop**: drop a font file onto the window to have it appear with a "(dropped)" marker. Right-click → Install to make it permanent.
- **Language switch**: Help menu → Language. Restart required to apply.
- **Theme switch**: Help menu → Theme. Applied immediately.

## Acknowledgements

This project was inspired by the following software.

**Quick Font Comparer** by HOSOKAWA Jun
<https://bitbucket.org/JunHosokawa/quickfontcomparer>

The original was developed in Delphi / FireMonkey. WaFont Explorer is a complete rewrite in .NET 10 / Avalonia UI and shares no source code with the original.

## License

This project is released under the MIT License. See [LICENSE](LICENSE) for details.
