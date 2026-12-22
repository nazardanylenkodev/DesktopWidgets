# DesktopWidgets

**A lightweight, modular desktop widget suite for Windows 11 built with C# (.NET 8), WPF, and Win32 Interop.**

Designed to stay out of your way while keeping everyday utilities right on the desktop — featuring multi-group hosting, dynamic theming, layout presets, persistent state, tray controls, and occlusion-aware lifecycle management.

> **Status:** `v0.1.0-beta.2` — Beta release. Core multi-group hosting, dynamic themes, layout presets, tray controls, and built-in widgets are in place; visual polish and edge-case refinement are ongoing.

## Highlights

* **Multi-Group Desktop Hosting** — Group one or more widgets inside independent `WidgetGroupWindow` containers with drag-to-move, resizing, optional auto-sizing, full-bleed media framing, and desktop-bottom z-order placement (`HWND_BOTTOM`, `WS_EX_TOOLWINDOW`).
* **Occlusion-Aware Lifecycle** — `PauseCoordinator` checks window occlusion (including `DWMWA_CLOAKED`) and coordinates `OnPause()` / `OnResume()` so background timers, animations, and polling ease off when covered or hidden.
* **Dynamic Theme System** — Switch themes on the fly via `WidgetStyles.xaml` (`DynamicResource`) and `ThemePresets` / `ThemePalette`, with built-in presets such as **Dark Glass**, **Liquid Glass**, **OLED Stealth**, **Aurora Neon**, **Warm Amber**, and **Nordic Frost**.
* **Layout Presets** — Quickly rearrange groups from the system tray using `LayoutPresets` (such as **Bento Grid**, **Corner Stack**, **Media Focus**, **Productivity Dock**, and **Minimal HUD**).
* **System Tray Control Center** — `TrayIconController` puts pause/resume, position resets, theme switching, layout presets, per-group visibility toggles, and quick photo actions a right-click away.
* **Persistent State** — Group coordinates, dimensions, themes, orientation, spacing, and visibility flags are saved automatically to `%LocalAppData%\DesktopWidgets\layout.json`.

## Built-In Widgets

| Widget | Kind | Description | Key Details |
| :--- | :--- | :--- | :--- |
| **Clock** (`ClockWidget`) | `clock` | Clean clock and date display | Pauses/resumes cleanly with host lifecycle |
| **Notes** (`NotesWidget`) | `notes` | Scratchpad for quick desktop notes | Local autosave on lifecycle/pause events |
| **To-Do** (`TodoWidget`) | `todo` | Lightweight task checklist | Theme-aware input styling, checkboxes, and JSON persistence |
| **Random Photo** (`RandomPhotoWidget`) | `photo` | Folder-based photo & media rotation | Supports full-bleed framing, folder picking, tray refresh, and pause/resume |
| **Media Player** (`MediaPlayerWidget`) | `media` | Now-playing readout & transport controls | Windows SMTC integration, playback buttons, seek/volume sliders, and theme integration |

## Architecture Overview

```text
DesktopWidgets/
├── Widgets.sln
├── Widgets.Core/                  # Contracts, models, and layout/theme definitions
│   ├── Abstractions/              # IWidget, IWidgetHost
│   └── Models/                    # Bounds, ThemeConfig, GroupConfig, WidgetGroupLayout, ShellLayoutState
└── Widgets.Shell/                 # WPF desktop shell & built-in widgets
    ├── Hosting/                   # WidgetGroupWindow, WidgetFactory
    ├── Layout/                    # LayoutPresets
    ├── Lifecycle/                 # PauseCoordinator & occlusion handling
    ├── MediaPlayer/               # NowPlayingService (SMTC)
    ├── Persistence/               # LayoutStore (%LocalAppData%\DesktopWidgets\layout.json)
    ├── Themes/                    # ThemePresets, ThemePalette, WidgetStyles.xaml
    ├── Tray/                      # TrayIconController
    └── Widgets/                   # Clock, Notes, Todo, RandomPhoto, MediaPlayer
```

## Requirements

* **OS:** Windows 10 / Windows 11 (x64)
* **SDK:** [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
* **IDE (optional):** Visual Studio with *.NET desktop development* or VS Code with C# tooling

## Getting Started

```powershell
git clone https://github.com/nazardanylenkodev/DesktopWidgets.git
cd DesktopWidgets
dotnet restore .\Widgets.sln
dotnet build .\Widgets.sln -c Release
dotnet run --project .\Widgets.Shell\Widgets.Shell.csproj -c Release
```

### Standalone Executable (Optional)

To build a single self-contained `.exe` that runs without opening Visual Studio or installing the .NET runtime:

```powershell
dotnet publish .\Widgets.Shell\Widgets.Shell.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\publish\win-x64
```

Or a smaller framework-dependent `.exe` if the .NET 8 Desktop Runtime is already installed:

```powershell
dotnet publish .\Widgets.Shell\Widgets.Shell.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o .\publish\framework-dependent
```

### Configuration & Data

* Layout, theme, and visibility settings are stored in `%LocalAppData%\DesktopWidgets\layout.json`.
* Generated build and publish folders (`bin/`, `obj/`, `publish/`) are ignored by Git.

## Beta Notes & Roadmap

* **Current Beta Scope:** Multi-monitor bounds clamping, tray menu toggles, and external media/SMTC quirks are still being refined across setups.
* **Upcoming Polish:**
  * Richer group and widget management directly from the tray menu
  * Additional layout presets and multi-monitor snapping refinements
  * Custom tray icon (`.ico`) and optional single-instance launch guard
  * Screenshots and pre-built GitHub Release binaries

## License

MIT — replace or remove this section if you prefer a different license.