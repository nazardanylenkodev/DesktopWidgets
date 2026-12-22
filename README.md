# DesktopWidgets

**A lightweight, modular desktop widget suite for Windows 11 built with C# (.NET 8), WPF, and Win32 Interop.**

Designed to stay out of your way while keeping everyday utilities right on the desktop — featuring multi-group hosting, dynamic theming, layout presets, per-widget appearance customization, persistent state, system tray controls, and occlusion-aware lifecycle management.

> **Status:** Beta (`v0.1.0-beta.2`) — core multi-group hosting, themes, layout presets, settings editor, tray controls, and built-in widgets are in place; visual polish and edge-case tuning are ongoing.

## Highlights

* **Multi-Group Desktop Hosting** — Group one or more widgets inside independent `WidgetGroupWindow` containers with drag-to-move, resizing, optional auto-sizing, full-bleed media framing, and desktop z-order placement (`HWND_BOTTOM`, `WS_EX_TOOLWINDOW`).
* **Occlusion-Aware Lifecycle** — `PauseCoordinator` checks window occlusion (including `DWMWA_CLOAKED` filtering) and coordinates `OnPause()` / `OnResume()` transitions so background timers, animations, and polling ease off when covered or hidden.
* **Dynamic Theme System** — Switch themes on the fly via `WidgetStyles.xaml` (`DynamicResource`) and `ThemePresets` / `ThemePalette`, with presets such as **Dark Glass**, **Liquid Glass**, **OLED Stealth**, **Aurora Neon**, **Warm Amber**, and **Nordic Frost**.
* **Layout Presets** — Rearrange all widget groups from the system tray using `LayoutPresets` (**Bento Grid**, **Corner Stack**, **Media Focus**, **Productivity Dock**, **Minimal HUD**).
* **Per-Widget Settings Editor** — `SettingsWindow` lets you tune visibility, font family, font size, background opacity, color hex values, and clock face variants (`Classic`, `Minimal Mono`, `Stacked Date`, `Accent Pill`, `Analog Wall`).
* **System Tray Control Center** — `TrayIconController` provides quick access to pause/resume, group visibility toggles, theme switching, layout presets, photo refresh/folder selection, position resets, and clean shutdown.
* **Persistent State** — Group coordinates, dimensions, themes, orientation, spacing, visibility flags, and widget appearance settings are saved automatically to `%LocalAppData%\DesktopWidgets\layout.json`.

## Built-In Widgets

| Widget | Kind | Description | Key Details |
| :--- | :--- | :--- | :--- |
| **Clock** (`ClockWidget`) | `clock` | Digital and analog clock variants | Multiple dial/layout styles, pauses/resumes with host lifecycle |
| **Notes** (`NotesWidget`) | `notes` | Scratchpad for quick desktop notes | Local autosave on focus/pause/lifecycle events |
| **To-Do** (`TodoWidget`) | `todo` | Lightweight task checklist | Theme-aware styling, checkboxes, and persistent state |
| **Random Photo** (`RandomPhotoWidget`) | `photo` | Folder-backed photo & media rotation | Supports full-bleed framing, folder picking, tray refresh, and pause/resume |
| **Media Player** (`MediaPlayerWidget`) | `media` | Now-playing readout & transport controls | Windows SMTC integration, playback buttons, seek/volume sliders, and theme sync |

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
    ├── Settings/                  # SettingsWindow
    ├── Themes/                    # ThemePresets, ThemePalette, WidgetStyles.xaml
    ├── Tray/                      # TrayIconController
    └── Widgets/                   # Clock, Notes, Todo, RandomPhoto, MediaPlayer
```

## Requirements

* **OS:** Windows 10 / Windows 11 (x64)
* **SDK:** [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
* **IDE (optional):** Visual Studio with *Desktop development with .NET* or VS Code with C# tooling

## Getting Started

```powershell
git clone https://github.com/nazardanylenkodev/DesktopWidgets.git
cd DesktopWidgets
dotnet restore .\Widgets.sln
dotnet build .\Widgets.sln -c Release
dotnet run --project .\Widgets.Shell\Widgets.Shell.csproj -c Release
```

### Standalone Executable (Optional)

Build a single self-contained `.exe` that runs without opening Visual Studio:

```powershell
dotnet publish .\Widgets.Shell\Widgets.Shell.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\publish\win-x64
```

Or a smaller framework-dependent `.exe` if the .NET 8 Desktop Runtime is already installed:

```powershell
dotnet publish .\Widgets.Shell\Widgets.Shell.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o .\publish\framework-dependent
```

### Configuration & Releases

* Layout, theme, visibility, and widget appearance files live under `%LocalAppData%\DesktopWidgets\`.
* Keep generated build and release archives (`bin/`, `obj/`, `publish/`, `*.zip`) out of Git; distribute compiled binaries as `.zip` assets on **GitHub Releases**.

## Beta Notes & Roadmap

* **Current Scope:** Multi-monitor bounds clamping, tray toggles, and external SMTC media sessions are being refined across setups.
* **Upcoming Polish:**
  * Custom tray icon (`.ico`) and single-instance launch guard
  * Additional layout presets and multi-monitor snapping refinements
  * Screenshots and pre-built GitHub Release packages

## License

MIT — add or update a `LICENSE` file in the repository root before publishing public binaries.