# DesktopWidgets

**A lightweight, modular desktop widget suite for Windows 11 built with C# (.NET 8), WPF, and Win32 Interop.**

Designed to stay out of your way while keeping everyday utilities right on the desktop — featuring multi-group hosting, glass-inspired theming, persistent layouts, tray controls, and occlusion-aware lifecycle management.

> **Release Status:** `v0.1.0-beta.1` — Beta release. Core multi-group hosting, theming, tray controls, and built-in widgets are in place; visual polish and edge-case refinement are ongoing.

---

## Highlights

- **Multi-Group Desktop Hosting** — Group widgets into independent `WidgetGroupWindow` containers with drag-to-move, resizing, optional auto-sizing, full-bleed media framing, and desktop-bottom z-order placement.
- **Occlusion-Aware Lifecycle** — `PauseCoordinator` coordinates `OnPause()` and `OnResume()` so background timers, animations, and polling ease off when covered or hidden.
- **Theme System & Presets** — Shared styling via `WidgetStyles.xaml` and preset themes (such as Dark Glass, Liquid Glass, and Responsive variants) applied dynamically across cards and controls.
- **System Tray Control Center** — `TrayIconController` puts pause/resume, layout resets, theme switching, per-group visibility toggles, and quick photo actions a right-click away.
- **Persistent State** — Group coordinates, dimensions, themes, orientation, spacing, and visibility flags are saved to `%LocalAppData%\DesktopWidgets\layout.json`.

---

## Built-In Widgets

| Widget | What It Does | Key Details |
| :--- | :--- | :--- |
| **Clock** (`ClockWidget`) | Clean clock and date display | Pauses/resumes cleanly with host lifecycle |
| **Notes** (`NotesWidget`) | Scratchpad for quick desktop notes | Autosaves local notes |
| **To-Do** (`TodoWidget`) | Lightweight task checklist | Theme-aware inputs, checkboxes, and state persistence |
| **Random Photo / Media** (`RandomPhotoWidget`) | Folder-based photo & muted video rotation | Supports full-bleed framing, folder picking, refresh actions, and pause/resume |
| **Media Player** (`MediaPlayerWidget`) | Now-playing readout & transport controls | Track metadata, playback buttons, seek slider, and theme integration |

---

## Architecture Overview

```text
DesktopWidgets/
├── Widgets.sln
├── Widgets.Core/                  # Contracts, models, and layout/theme definitions
│   └── Models/                    # Bounds, ThemeConfig, GroupConfig, WidgetGroupLayout, etc.
└── Widgets.Shell/                 # WPF desktop shell & built-in widgets
    ├── Hosting/                   # WidgetGroupWindow, WidgetFactory
    ├── Lifecycle/                 # PauseCoordinator & occlusion handling
    ├── Persistence/               # LayoutStore (%LocalAppData%\DesktopWidgets\layout.json)
    ├── Themes/                    # Theme presets & WidgetStyles.xaml
    ├── Tray/                      # TrayIconController
    └── Widgets/                   # Clock, Notes, Todo, RandomPhoto, MediaPlayer
```

---

## Requirements

- **OS:** Windows 10 / Windows 11 (x64)
- **SDK:** [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

---

## Getting Started

```powershell
git clone https://github.com/<your-username>/DesktopWidgets.git
cd DesktopWidgets
dotnet build .\Widgets.sln -c Release
dotnet run --project .\Widgets.Shell\Widgets.Shell.csproj -c Release
```

### Configuration & Data
- Layout and visibility settings live in `%LocalAppData%\DesktopWidgets\layout.json`.
- Missing optional fields (such as group visibility flags) fall back to safe defaults for backward compatibility.

---

## Beta Notes & Roadmap

- **Current Beta Scope:** Multi-monitor bounds clamping, tray menu toggles, and external media/SMTC quirks are still being refined across setups.
- **Upcoming Polish:**
  - Richer group/widget management directly from the tray menu
  - Additional layout presets and multi-monitor snapping refinements
  - Expanded documentation, screenshots, and release binaries

---

## License

MIT — replace or remove this section if you prefer a different license.