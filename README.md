# DesktopWidgets

A lightweight Windows 11 desktop widgets application built with **C# (.NET 8) + WPF + Win32 Interop**.
Focused on minimal resource usage, simple widget grouping inside containers, and automatic pausing when widgets are occluded by other windows.

> **Status:** `v0.1.0-alpha.1` (early alpha, actively in development).

## What's Implemented
- **Widgets.Core** — core contracts (`IWidget`, `IWidgetHost`) and configuration models (`Bounds`, `ThemeConfig`, `GroupConfig`, `WidgetInstanceConfig`, `WidgetGroupLayout`)[cite: 1].
- **Widgets.Shell** — WPF shell:
  - widget grouping in `WidgetGroupWindow` with drag-to-move, desktop bottom z-order (`HWND_BOTTOM`, `WS_EX_TOOLWINDOW`), and persistent layout (`LayoutStore` in `%LocalAppData%\DesktopWidgets\layout.json`)[cite: 1];
  - pause coordinator (`PauseCoordinator`) managing the `OnPause()` / `OnResume()` lifecycle[cite: 1];
  - system tray controller (`TrayIconController`) with Pause/Resume, Reset Position, and Exit[cite: 1];
  - widget factory (`WidgetFactory`) for dynamic group composition[cite: 1].
- **Built-in widgets:**
  - `ClockWidget` — clock and date display[cite: 1].
  - `NotesWidget` — local notes with autosave[cite: 1].

## Roadmap
- [ ] `To-Do` — task list with checkboxes and JSON persistence[cite: 1].
- [ ] `RandomPhoto` — folder photo rotation with timer pause[cite: 1].
- [ ] `GIF` — animated GIFs that stop decoding when paused[cite: 1].
- [ ] `MediaPlayer` — track info and controls via Windows SMTC[cite: 1].
- [ ] Dedicated `Widgets.Platform` module for extended Win32 Interop and `DesktopOcclusionDetector`[cite: 1].

##Requirements & Running

Windows 10/11 (x64)

.NET 8 SDK

git clone [https://github.com/](https://github.com/)nazardanylenkodev/DesktopWidgets.git
cd DesktopWidgets
dotnet build .\Widgets.sln
dotnet run --project .\Widgets.Shell\Widgets.Shell.csproj

## Solution Structure
```text
DesktopWidgets/
├── Widgets.sln
├── Widgets.Core/          # Contracts, models, pure logic
└── Widgets.Shell/         # WPF windows, tray, lifecycle, persistence, widgets
    ├── Hosting/           # WidgetGroupWindow, WidgetFactory
    ├── Lifecycle/         # PauseCoordinator
    ├── Tray/              # TrayIconController
    └── Widgets/           # Clock, Notes, Persistence (LayoutStore)

