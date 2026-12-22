using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Widgets.Core.Abstractions;
using Widgets.Core.Models;
using Widgets.Shell.Hosting;
using Widgets.Shell.Layout;
using Widgets.Shell.Lifecycle;
using Widgets.Shell.MediaPlayer;
using Widgets.Shell.Persistence;
using Widgets.Shell.RandomPhoto;
using Widgets.Shell.Themes;
using Widgets.Shell.Tray;

namespace Widgets.Shell;

public partial class App : Application, IWidgetHost
{
    private static readonly string CrashLogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DesktopWidgets",
        "crash.log");

    private readonly LayoutStore _layoutStore = new();
    private readonly NowPlayingService _nowPlayingService = new();
    private readonly WidgetFactory _widgetFactory;
    private readonly DispatcherTimer _saveDebounceTimer;

    private readonly Dictionary<string, WidgetGroupLayout> _groups = [];
    private readonly Dictionary<string, WidgetGroupWindow> _windows = [];
    private readonly Dictionary<string, List<IWidget>> _groupWidgets = [];
    private readonly Dictionary<string, bool> _groupAutoSize = [];
    private readonly List<IWidget> _allWidgets = [];
    private readonly List<string> _groupOrder = [];

    private PauseCoordinator? _pauseCoordinator;
    private TrayIconController? _trayIcon;
    private string? _activeLayoutPresetName;
    private bool _manualPause;
    private bool _isShuttingDown;
    private bool _isApplyingLayoutPreset;

    public App()
    {
        DispatcherUnhandledException += (_, args) =>
        {
            WriteCrashLog("DispatcherUnhandledException", args.Exception);
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
                WriteCrashLog("UnhandledException", ex);
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            WriteCrashLog("UnobservedTaskException", args.Exception);
            args.SetObserved();
        };

        _widgetFactory = new WidgetFactory(_nowPlayingService);

        _saveDebounceTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(400)
        };
        _saveDebounceTimer.Tick += (_, _) =>
        {
            _saveDebounceTimer.Stop();
            SaveAllLayouts();
        };
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _ = StartMediaServiceSafeAsync();

        var state = _layoutStore.Load();
        var groups = state.Groups is { Count: > 0 }
            ? state.Groups
            : ShellLayoutState.Default.Groups;

        BuildGroups(groups);

        var activeThemeName = ResolveActiveThemeName();
        var activeTheme = ThemePresets.All.FirstOrDefault(t =>
            string.Equals(t.Name, activeThemeName, StringComparison.OrdinalIgnoreCase))
            ?? ThemePresets.DarkGlass;

        ApplyApplicationThemeResources(activeTheme);
        ShowGroupWindowsInitially();

        _pauseCoordinator = new PauseCoordinator(EvaluateGlobalPause);
        foreach (var widget in _allWidgets)
            _pauseCoordinator.Register(widget);
        _pauseCoordinator.Start();

        _trayIcon = new TrayIconController(
            tooltip: "DesktopWidgets",
            groups: BuildTrayGroupItems(),
            activeThemeName: activeTheme.Name,
            isManuallyPaused: () => _manualPause,
            onTogglePause: ToggleManualPause,
            onResetPosition: ResetWindowPositions,
            onToggleGroupVisibility: SetGroupVisibility,
            onSetAllGroupsVisibility: SetAllGroupsVisibility,
            onSelectTheme: SetTheme,
            onExit: ExitApplication,
            onRefreshPhoto: RefreshPhotoFromTray,
            onPickPhotoFolder: PickPhotoFolderFromTray,
            layoutPresetNames: LayoutPresets.All.Select(p => p.Name).ToArray(),
            activeLayoutPresetName: _activeLayoutPresetName,
            onSelectLayoutPreset: ApplyLayoutPreset);

        _trayIcon.UpdatePhotoActionsAvailability(FindPhotoWidget() is not null);

        SaveAllLayouts();
    }

    private void BuildGroups(IEnumerable<WidgetGroupLayout> groups)
    {
        _groups.Clear();
        _windows.Clear();
        _groupWidgets.Clear();
        _groupAutoSize.Clear();
        _allWidgets.Clear();
        _groupOrder.Clear();

        foreach (var rawGroup in groups)
        {
            var widgetConfigs = rawGroup.Widgets is { Count: > 0 }
                ? rawGroup.Widgets
                : [new WidgetInstanceConfig($"{rawGroup.Id}-clock", "clock")];

            var orientation = Enum.TryParse<Orientation>(rawGroup.Orientation, ignoreCase: true, out var parsedOrientation)
                ? parsedOrientation
                : Orientation.Vertical;

            double spacing = rawGroup.Spacing >= 0 ? rawGroup.Spacing : 12;
            double width = rawGroup.Width > 0 ? rawGroup.Width : 280;
            double height = rawGroup.Height > 0 ? rawGroup.Height : 140;
            var (safeLeft, safeTop) = ClampToVirtualScreen(rawGroup.Left, rawGroup.Top, width, height);

            var theme = ThemePresets.Resolve(rawGroup.Theme);

            var group = rawGroup with
            {
                Left = safeLeft,
                Top = safeTop,
                Width = width,
                Height = height,
                Theme = theme,
                Orientation = orientation.ToString(),
                Spacing = spacing,
                Widgets = widgetConfigs
            };

            _groups[group.Id] = group;
            _groupOrder.Add(group.Id);

            bool autoSize = !HasSingleFillWidget(widgetConfigs) && height <= 180;
            _groupAutoSize[group.Id] = autoSize;

            var groupWidgets = new List<IWidget>(widgetConfigs.Count);
            var uiElements = new List<UIElement>(widgetConfigs.Count);

            foreach (var cfg in widgetConfigs)
            {
                var widget = _widgetFactory.Create(cfg, this, theme);
                groupWidgets.Add(widget);
                _allWidgets.Add(widget);

                if (widget is UIElement element)
                    uiElements.Add(element);
            }

            _groupWidgets[group.Id] = groupWidgets;

            bool isSinglePhotoGroup =
                groupWidgets.Count == 1 && groupWidgets[0] is RandomPhotoWidget;

            var groupId = group.Id;
            var window = new WidgetGroupWindow
            {
                Left = safeLeft,
                Top = safeTop
            };

            window.ApplyTheme(theme);
            window.SetFullBleedContent(isSinglePhotoGroup);
            window.SetWidgets(uiElements, orientation, spacing);
            window.ConfigureSizing(autoSize, width, height);

            window.UserResized += () =>
            {
                _groupAutoSize[groupId] = false;
                ScheduleSaveLayout();
            };
            window.LocationChanged += (_, _) => ScheduleSaveLayout();
            window.SizeChanged += (_, _) =>
            {
                if (!_groupAutoSize.GetValueOrDefault(groupId))
                    ScheduleSaveLayout();
            };
            window.Closing += OnGroupWindowClosing;

            _windows[groupId] = window;
        }
    }

    private void OnGroupWindowClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_isShuttingDown && !_isApplyingLayoutPreset)
            SaveAllLayouts();
    }

    private void ApplyLayoutPreset(string presetName)
    {
        if (_isShuttingDown || _isApplyingLayoutPreset)
            return;

        _isApplyingLayoutPreset = true;
        _saveDebounceTimer.Stop();

        try
        {
            var preset = LayoutPresets.Resolve(presetName);
            _activeLayoutPresetName = preset.Name;

            var activeTheme = ThemePresets.All.FirstOrDefault(t =>
                string.Equals(t.Name, ResolveActiveThemeName(), StringComparison.OrdinalIgnoreCase))
                ?? ThemePresets.DarkGlass;

            var oldWindows = _windows.Values.ToList();
            var oldWidgets = _allWidgets.ToList();

            _pauseCoordinator?.Dispose();
            _pauseCoordinator = null;

            var presetGroups = preset.Factory(activeTheme, SystemParameters.WorkArea);
            BuildGroups(presetGroups);
            ApplyApplicationThemeResources(activeTheme);
            ShowGroupWindowsInitially();

            foreach (var window in oldWindows)
            {
                window.Closing -= OnGroupWindowClosing;
                window.Close();
            }

            foreach (var widget in oldWidgets)
            {
                if (widget is IDisposable disposable)
                    disposable.Dispose();
            }

            _pauseCoordinator = new PauseCoordinator(EvaluateGlobalPause);
            foreach (var widget in _allWidgets)
                _pauseCoordinator.Register(widget);
            _pauseCoordinator.Start();

            _trayIcon?.UpdateGroups(BuildTrayGroupItems());
            _trayIcon?.UpdateActiveTheme(activeTheme.Name);
            _trayIcon?.UpdateActiveLayoutPreset(preset.Name);
            _trayIcon?.UpdatePhotoActionsAvailability(FindPhotoWidget() is not null);

            SaveAllLayouts();
        }
        catch (Exception ex)
        {
            WriteCrashLog("ApplyLayoutPreset", ex);
            Log($"ApplyLayoutPreset failed: {ex.Message}");
        }
        finally
        {
            _isApplyingLayoutPreset = false;
        }
    }

    private async Task StartMediaServiceSafeAsync()
    {
        try
        {
            await _nowPlayingService.StartAsync();
        }
        catch (Exception ex)
        {
            Log($"NowPlayingService start failed: {ex.Message}");
        }
    }

    private static bool HasSingleFillWidget(IReadOnlyList<WidgetInstanceConfig> configs)
    {
        if (configs.Count != 1)
            return false;

        var kind = configs[0].Kind.Trim().ToLowerInvariant();
        return kind is "photo" or "randomphoto" or "media" or "mediaplayer";
    }

    private string ResolveActiveThemeName()
    {
        foreach (var groupId in _groupOrder)
        {
            if (_groups.TryGetValue(groupId, out var group) && !string.IsNullOrWhiteSpace(group.Theme.Name))
                return group.Theme.Name;
        }

        return ThemePresets.DarkGlass.Name;
    }

    private void ApplyApplicationThemeResources(ThemeConfig theme)
    {
        var palette = ThemePalette.FromTheme(theme);

        Resources["WidgetAccentBrush"] = palette.AccentBrush;
        Resources["WidgetTextBrush"] = palette.TextPrimaryBrush;
        Resources["WidgetMutedBrush"] = palette.TextSecondaryBrush;
        Resources["WidgetSurfaceBrush"] = palette.InputBackgroundBrush;
        Resources["WidgetBorderBrush"] = palette.InputBorderBrush;
        Resources["WidgetHoverBrush"] = palette.InputFocusBorderBrush;
        Resources["WidgetThumbFillBrush"] = palette.IsLight
            ? palette.TextPrimaryBrush
            : CreateFrozenWhiteBrush();
    }

    private static SolidColorBrush CreateFrozenWhiteBrush()
    {
        var brush = new SolidColorBrush(Colors.White);
        brush.Freeze();
        return brush;
    }

    private void SetTheme(string themeName)
    {
        var theme = ThemePresets.All.FirstOrDefault(t =>
            string.Equals(t.Name, themeName, StringComparison.OrdinalIgnoreCase))
            ?? ThemePresets.DarkGlass;

        ApplyApplicationThemeResources(theme);

        foreach (var groupId in _groupOrder)
        {
            if (!_groups.TryGetValue(groupId, out var group))
                continue;

            var updated = group with { Theme = theme };
            _groups[groupId] = updated;

            if (_windows.TryGetValue(groupId, out var window))
                window.ApplyTheme(theme);

            if (_groupWidgets.TryGetValue(groupId, out var widgets))
            {
                foreach (var widget in widgets)
                    widget.OnThemeChanged(theme);
            }
        }

        _trayIcon?.UpdateActiveTheme(theme.Name);
        SaveAllLayouts();
    }

    private bool EvaluateGlobalPause()
    {
        if (_manualPause)
            return true;

        bool anyVisibleAndUnoccluded = false;
        foreach (var groupId in _groupOrder)
        {
            if (!_groups.TryGetValue(groupId, out var group) || !group.IsVisible)
                continue;

            if (_windows.TryGetValue(groupId, out var window) &&
                window.IsVisible &&
                !PauseCoordinator.IsWindowOccluded(window))
            {
                anyVisibleAndUnoccluded = true;
                break;
            }
        }

        return !anyVisibleAndUnoccluded;
    }

    private void ShowGroupWindowsInitially()
    {
        foreach (var groupId in _groupOrder)
        {
            if (!_groups.TryGetValue(groupId, out var group) ||
                !_windows.TryGetValue(groupId, out var window))
                continue;

            if (group.IsVisible)
            {
                window.Show();
            }
            else
            {
                PauseGroupWidgets(groupId);
                window.Hide();
            }
        }
    }

    private void SetGroupVisibility(string groupId, bool isVisible)
    {
        if (!SetGroupVisibilityCore(groupId, isVisible))
            return;

        _trayIcon?.UpdateGroups(BuildTrayGroupItems());
        _pauseCoordinator?.Evaluate();
        SaveAllLayouts();
    }

    private void SetAllGroupsVisibility(bool isVisible)
    {
        bool anyChanged = false;
        foreach (var groupId in _groupOrder)
        {
            if (SetGroupVisibilityCore(groupId, isVisible))
                anyChanged = true;
        }

        if (!anyChanged)
            return;

        _trayIcon?.UpdateGroups(BuildTrayGroupItems());
        _pauseCoordinator?.Evaluate();
        SaveAllLayouts();
    }

    private bool SetGroupVisibilityCore(string groupId, bool isVisible)
    {
        if (!_groups.TryGetValue(groupId, out var current) || current.IsVisible == isVisible)
            return false;

        _groups[groupId] = current with { IsVisible = isVisible };

        if (_windows.TryGetValue(groupId, out var window))
        {
            if (isVisible)
            {
                window.Show();
                if (!_manualPause && !PauseCoordinator.IsWindowOccluded(window))
                    ResumeGroupWidgets(groupId);
            }
            else
            {
                PauseGroupWidgets(groupId);
                window.Hide();
            }
        }

        return true;
    }

    private void ToggleManualPause()
    {
        _manualPause = !_manualPause;

        if (_manualPause)
        {
            foreach (var widget in _allWidgets)
                widget.OnPause();

            _trayIcon?.UpdateTooltip("DesktopWidgets (Paused)");
        }
        else
        {
            _pauseCoordinator?.Evaluate();

            foreach (var groupId in _groupOrder)
            {
                if (!_groups.TryGetValue(groupId, out var group) || !group.IsVisible)
                    continue;

                if (_windows.TryGetValue(groupId, out var window) &&
                    window.IsVisible &&
                    !PauseCoordinator.IsWindowOccluded(window))
                {
                    ResumeGroupWidgets(groupId);
                }
            }

            _trayIcon?.UpdateTooltip("DesktopWidgets");
        }
    }

    private void ResetWindowPositions()
    {
        const double startX = 32;
        const double startY = 32;
        const double gapX = 24;
        const double gapY = 24;

        double cursorX = startX;
        double cursorY = startY;
        double rowHeight = 0;
        double maxRight = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - startX;

        foreach (var groupId in _groupOrder)
        {
            if (!_groups.TryGetValue(groupId, out var group) ||
                !_windows.TryGetValue(groupId, out var window))
                continue;

            double w = IsFinite(window.ActualWidth) && window.ActualWidth > 0 ? window.ActualWidth : group.Width;
            double h = IsFinite(window.ActualHeight) && window.ActualHeight > 0 ? window.ActualHeight : group.Height;

            if (cursorX > startX && cursorX + w > maxRight)
            {
                cursorX = startX;
                cursorY += rowHeight + gapY;
                rowHeight = 0;
            }

            var (safeLeft, safeTop) = ClampToVirtualScreen(cursorX, cursorY, w, h);
            window.Left = safeLeft;
            window.Top = safeTop;

            _groups[groupId] = group with { Left = safeLeft, Top = safeTop };

            cursorX += w + gapX;
            rowHeight = Math.Max(rowHeight, h);
        }

        SaveAllLayouts();
    }

    private void PauseGroupWidgets(string groupId)
    {
        if (!_groupWidgets.TryGetValue(groupId, out var widgets))
            return;

        foreach (var widget in widgets)
            widget.OnPause();
    }

    private void ResumeGroupWidgets(string groupId)
    {
        if (!_groupWidgets.TryGetValue(groupId, out var widgets))
            return;

        foreach (var widget in widgets)
            widget.OnResume();
    }

    private List<TrayGroupItem> BuildTrayGroupItems()
    {
        var items = new List<TrayGroupItem>(_groupOrder.Count);
        foreach (var groupId in _groupOrder)
        {
            if (_groups.TryGetValue(groupId, out var group))
                items.Add(new TrayGroupItem(group.Id, FormatGroupTitle(group), group.IsVisible));
        }
        return items;
    }

    private static string FormatGroupTitle(WidgetGroupLayout group)
    {
        var kinds = group.Widgets?.Select(w => w.Kind.ToLowerInvariant()).ToList() ?? [];
        if (kinds.Count == 1)
        {
            return kinds[0] switch
            {
                "clock" => "Clock",
                "notes" => "Notes",
                "todo" => "To-Do",
                "media" => "Media Player",
                "photo" => "Random Photo",
                _ => group.Id
            };
        }

        return group.Id;
    }

    private void ExitApplication()
    {
        Cleanup();
        Shutdown();
    }

    private void Cleanup()
    {
        if (_isShuttingDown)
            return;

        _isShuttingDown = true;
        _saveDebounceTimer.Stop();

        _pauseCoordinator?.Dispose();
        _pauseCoordinator = null;

        _trayIcon?.Dispose();
        _trayIcon = null;

        SaveAllLayouts();

        foreach (var widget in _allWidgets)
        {
            if (widget is IDisposable disposable)
                disposable.Dispose();
        }
        _allWidgets.Clear();

        _nowPlayingService.Dispose();
    }

    private void ScheduleSaveLayout()
    {
        if (_isShuttingDown || _isApplyingLayoutPreset)
            return;

        _saveDebounceTimer.Stop();
        _saveDebounceTimer.Start();
    }

    private void SaveAllLayouts()
    {
        var list = new List<WidgetGroupLayout>(_groupOrder.Count);
        foreach (var groupId in _groupOrder)
        {
            if (!_groups.TryGetValue(groupId, out var group))
                continue;

            if (_windows.TryGetValue(groupId, out var window) &&
                IsFinite(window.Left) && IsFinite(window.Top))
            {
                double width = IsFinite(window.ActualWidth) && window.ActualWidth > 0
                    ? window.ActualWidth
                    : group.Width;

                double height = _groupAutoSize.GetValueOrDefault(groupId)
                    ? group.Height
                    : (IsFinite(window.ActualHeight) && window.ActualHeight > 0 ? window.ActualHeight : group.Height);

                var updated = group with
                {
                    Left = window.Left,
                    Top = window.Top,
                    Width = width,
                    Height = height
                };

                _groups[groupId] = updated;
                list.Add(updated);
            }
            else
            {
                list.Add(group);
            }
        }

        _layoutStore.Save(new ShellLayoutState(list));
    }

    private static (double Left, double Top) ClampToVirtualScreen(
        double left, double top, double width, double height)
    {
        if (!IsFinite(left)) left = 32;
        if (!IsFinite(top)) top = 32;

        double minX = SystemParameters.VirtualScreenLeft;
        double minY = SystemParameters.VirtualScreenTop;
        double maxX = minX + SystemParameters.VirtualScreenWidth - width;
        double maxY = minY + SystemParameters.VirtualScreenHeight - height;

        if (maxX < minX) maxX = minX;
        if (maxY < minY) maxY = minY;

        return (Math.Clamp(left, minX, maxX), Math.Clamp(top, minY, maxY));
    }

    private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

    private RandomPhotoWidget? FindPhotoWidget() =>
        _allWidgets.OfType<RandomPhotoWidget>().FirstOrDefault();

    private void RefreshPhotoFromTray() => FindPhotoWidget()?.RefreshPhoto();

    private void PickPhotoFolderFromTray() => FindPhotoWidget()?.PickFolder();

    public void RequestSaveState() => ScheduleSaveLayout();

    public void Log(string message) => Debug.WriteLine($"[WidgetHost] {message}");

    private static void WriteCrashLog(string source, Exception ex)
    {
        try
        {
            var dir = Path.GetDirectoryName(CrashLogPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            File.AppendAllText(
                CrashLogPath,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {source}: {ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch
        {
        }
    }
}