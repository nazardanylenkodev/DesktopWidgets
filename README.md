# DesktopWidgets

Lightweight Windows 11 desktop widgets application built with **C# (.NET 8)**, **WPF**, and **Win32 Interop**. Designed as a low-overhead alternative for grouping widgets into containers, switching themes, applying layout presets, customizing widget appearance, persisting layouts, and pausing activity when windows are occluded.

> **Status:** Beta (`v0.1.0-beta.3`) — multi-group hosting, layout presets, `SettingsWindow`, tray controls, and core widgets are active; visual polish and edge-case tuning continue across beta releases.

## Project Metadata

```
{
  "title": "DesktopWidgets",
  "language": "C#",
  "category": "Desktop Apps / Windows 11",
  "description": "Lightweight Windows 11 desktop widgets app built with .NET 8, WPF, and Win32 Interop, featuring multi-group containers, themes, persistent layouts, tray controls, and occlusion-aware auto-pause.",
  "techStack": ["C#", ".NET 8", "WPF", "Win32 Interop", "Windows SMTC"],
  "githubUrl": "https://github.com/nazardanilenko/DesktopWidgets"
}

```

## Key Features

* **Multi-Group Hosting:** Group widgets inside `WidgetGroupWindow` containers with drag-to-move support, layout presets (*Bento Grid*, *Corner Stack*, *Media Focus*, *Productivity Dock*, *Minimal HUD*), and virtual-screen clamping.

* **Settings & Appearance:** `SettingsWindow` and `WidgetAppearanceConfig` provide live theme selection, layout preset switching, visibility toggles, and per-widget appearance settings.

* **Persistent Layouts:** Stores group coordinates, visibility, and theme state in `%LocalAppData%\DesktopWidgets\layout.json`.

* **Occlusion-Aware Lifecycle:** Coordinates `OnPause()` and `OnResume()` transitions so occluded or background widgets reduce CPU and I/O usage.

* **Free Weather Support:** Uses Open-Meteo (`api.open-meteo.com`) with no API key required for standard non-commercial usage, caching settings and weather data under `%LocalAppData%\DesktopWidgets\`.

## Modules & Widgets

| Component | Role | Status | 
| ----- | ----- | ----- | 
| `Widgets.Core` | Contracts, models, themes, and layout state definitions | Active | 
| `Widgets.Shell` | WPF hosting, `WidgetFactory`, `LayoutStore`, `PauseCoordinator`, `SettingsWindow`, `TrayIconController` | Active | 
| `ClockWidget` | Desktop clock and date display | Active | 
| `NotesWidget` | Local notes with lifecycle-aware persistence | Active | 
| `TodoWidget` | Task list with host-backed state persistence | Active | 
| `RandomPhotoWidget` | Folder-backed photo rotation with pause/resume support | Active | 
| `MediaPlayerWidget` | Media status and controls (Windows SMTC integration) | Active | 
| `EqualizerWidget` | Audio/playback visualizer driven by `NowPlayingService` snapshots | Active | 
| `WeatherWidget` | Weather forecast via Open-Meteo | Beta | 

## Quick Start

```
git clone https://github.com/nazardanilenko/DesktopWidgets.git
cd DesktopWidgets
dotnet restore .\Widgets.sln
dotnet build .\Widgets.sln -c Release
dotnet run --project .\Widgets.Shell\Widgets.Shell.csproj -c Release

```

### Standalone Release Build (`win-x64`)

```
dotnet publish .\Widgets.Shell\Widgets.Shell.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\publish\win-x64
Compress-Archive -Path .\publish\win-x64\* -DestinationPath .\DesktopWidgets-v0.1.0-beta.3-win-x64.zip -Force

```

## Release & Storage Notes

* Distribute binaries via **GitHub Releases** (`.zip` archives) and keep `bin/`, `obj/`, and `publish/` excluded from Git.

* Configuration, caches, and crash/diagnostic logs live in `%LocalAppData%\DesktopWidgets\`.

* Weather data attribution: Open-Meteo (CC BY 4.0) when using the default public endpoint.

## License

Add a `LICENSE` file (for example, MIT) to the repository root before publishing public builds.