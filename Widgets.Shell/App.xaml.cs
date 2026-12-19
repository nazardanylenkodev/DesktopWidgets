using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Widgets.Core.Abstractions;
using Widgets.Core.Models;
using Widgets.Shell.Hosting;
using Widgets.Shell.Lifecycle;
using Widgets.Shell.Persistence;
using Widgets.Shell.Tray;

namespace Widgets.Shell;

public partial class App : Application, IWidgetHost
{
    private sealed class GroupRuntime
    {
        public required WidgetGroupLayout Layout { get; set; }
        public required WidgetGroupWindow Window { get; init; }
        public required PauseCoordinator PauseCoordinator { get; init; }
        public required List<IWidget> Widgets { get; init; }
    }

    private readonly LayoutStore _layoutStore = new();
    private readonly WidgetFactory _widgetFactory = new();
    private readonly DispatcherTimer _saveDebounceTimer;
    private readonly List<GroupRuntime> _groups = [];

    private TrayIconController? _trayIcon;
    private bool _manualPause;

    public App()
    {
        _saveDebounceTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(400)
        };
        _saveDebounceTimer.Tick += (_, _) =>
        {
            _saveDebounceTimer.Stop();
            SaveCurrentLayout();
        };
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var state = _layoutStore.Load();
        var groupLayouts = state.Groups is { Count: > 0 }
            ? state.Groups
            : ShellLayoutState.Default.Groups;

        _groups.Clear();

        for (int i = 0; i < groupLayouts.Count; i++)
        {
            var group = groupLayouts[i];
            var widgetConfigs = group.Widgets is { Count: > 0 }
                ? group.Widgets
                : [new WidgetInstanceConfig($"clock-{i + 1}", "clock")];

            var orientation = Enum.TryParse<Orientation>(group.Orientation, ignoreCase: true, out var parsedOrientation)
                ? parsedOrientation
                : Orientation.Vertical;

            double spacing = group.Spacing >= 0 ? group.Spacing : 12;
            double width = group.Width > 0 ? group.Width : 260;
            double height = group.Height > 0 ? group.Height : 160;
            var (safeLeft, safeTop) = ClampToVirtualScreen(group.Left, group.Top, width, height);

            var normalizedGroup = group with
            {
                Id = string.IsNullOrWhiteSpace(group.Id) ? $"group-{i + 1}" : group.Id,
                Left = safeLeft,
                Top = safeTop,
                Width = width,
                Height = height,
                Orientation = orientation.ToString(),
                Spacing = spacing,
                Widgets = widgetConfigs
            };

            var widgets = new List<IWidget>(widgetConfigs.Count);
            var uiElements = new List<UIElement>(widgetConfigs.Count);

            foreach (var cfg in widgetConfigs)
            {
                var widget = _widgetFactory.Create(cfg, this, normalizedGroup.Theme);
                widgets.Add(widget);
                if (widget is UIElement element)
                    uiElements.Add(element);
            }

            var window = new WidgetGroupWindow
            {
                Left = safeLeft,
                Top = safeTop,
                Width = width,
                Height = height
            };

            window.ApplyTheme(normalizedGroup.Theme);
            window.SetWidgets(uiElements, orientation, spacing);
            window.LocationChanged += (_, _) => ScheduleSaveLayout();

            window.Show();

            var pauseCoordinator = new PauseCoordinator(
                () => _manualPause || PauseCoordinator.IsWindowOccluded(window));

            foreach (var widget in widgets)
                pauseCoordinator.Register(widget);

            pauseCoordinator.Start();

            _groups.Add(new GroupRuntime
            {
                Layout = normalizedGroup,
                Window = window,
                PauseCoordinator = pauseCoordinator,
                Widgets = widgets
            });
        }

        if (_groups.Count > 0)
            _groups[^1].Window.Closing += (_, _) => Cleanup();

        _trayIcon = new TrayIconController(
            tooltip: "DesktopWidgets — Groups",
            isManuallyPaused: () => _manualPause,
            onTogglePause: ToggleManualPause,
            onResetPosition: ResetWindowPosition,
            onExit: ExitApplication);

        SaveCurrentLayout();
    }

    private void ToggleManualPause()
    {
        if (_groups.Count == 0) return;

        _manualPause = !_manualPause;
        if (_manualPause)
        {
            foreach (var runtime in _groups)
                foreach (var widget in runtime.Widgets)
                    widget.OnPause();

            _trayIcon?.UpdateTooltip("DesktopWidgets — Groups (пауза)");
        }
        else
        {
            foreach (var runtime in _groups)
            {
                runtime.PauseCoordinator.Evaluate();
                if (!PauseCoordinator.IsWindowOccluded(runtime.Window))
                {
                    foreach (var widget in runtime.Widgets)
                        widget.OnResume();
                }
            }

            _trayIcon?.UpdateTooltip("DesktopWidgets — Groups");
        }
    }

    private void ResetWindowPosition()
    {
        for (int i = 0; i < _groups.Count; i++)
        {
            var runtime = _groups[i];
            double targetLeft = 32;
            double targetTop = 32 + i * 220;

            var (safeLeft, safeTop) = ClampToVirtualScreen(
                targetLeft, targetTop, runtime.Window.Width, runtime.Window.Height);

            runtime.Window.Left = safeLeft;
            runtime.Window.Top = safeTop;
        }

        SaveCurrentLayout();
    }

    private void ExitApplication()
    {
        Cleanup();
        Shutdown();
    }

    private void Cleanup()
    {
        _saveDebounceTimer.Stop();
        SaveCurrentLayout();

        foreach (var runtime in _groups)
        {
            runtime.PauseCoordinator.Dispose();
            if (runtime.Window.IsLoaded)
                runtime.Window.Close();
        }

        _groups.Clear();

        _trayIcon?.Dispose();
        _trayIcon = null;
    }

    private void ScheduleSaveLayout()
    {
        if (_groups.Count == 0)
            return;

        _saveDebounceTimer.Stop();
        _saveDebounceTimer.Start();
    }

    private void SaveCurrentLayout()
    {
        if (_groups.Count == 0)
            return;

        var updatedGroups = new List<WidgetGroupLayout>(_groups.Count);

        foreach (var runtime in _groups)
        {
            var window = runtime.Window;
            var current = runtime.Layout;

            double left = IsFinite(window.Left) ? window.Left : current.Left;
            double top = IsFinite(window.Top) ? window.Top : current.Top;
            double width = IsFinite(window.Width) && window.Width > 0 ? window.Width : current.Width;
            double height = IsFinite(window.Height) && window.Height > 0 ? window.Height : current.Height;

            var updated = current with
            {
                Left = left,
                Top = top,
                Width = width,
                Height = height
            };

            runtime.Layout = updated;
            updatedGroups.Add(updated);
        }

        _layoutStore.Save(new ShellLayoutState(updatedGroups));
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

    public void RequestSaveState() => ScheduleSaveLayout();

    public void Log(string message) => Debug.WriteLine($"[WidgetHost] {message}");
}