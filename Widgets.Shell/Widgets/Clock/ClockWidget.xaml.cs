using System.Globalization;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Widgets.Core.Abstractions;
using Widgets.Core.Models;

namespace Widgets.Shell.Clocking;

public partial class ClockWidget : UserControl, IWidget
{
    private readonly DispatcherTimer _timer;
    private IWidgetHost? _host;

    public string Id => "builtin.clock";
    public new string Name => "Clock";

    public ClockWidget()
    {
        InitializeComponent();

        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += (_, _) => UpdateClock();
    }

    public void Initialize(IWidgetHost host)
    {
        _host = host;
        UpdateClock();
        _timer.Start();
        _host.Log("Clock initialized");
    }

    public void OnThemeChanged(ThemeConfig theme)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.TextPrimaryHex));
        TimeText.Foreground = brush;
        DateText.Foreground = brush;
    }

    public void OnPause()
    {
        _timer.Stop();
        _host?.Log("Clock paused");
    }

    public void OnResume()
    {
        UpdateClock();
        _timer.Start();
        _host?.Log("Clock resumed");
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        TimeText.Text = now.ToString("HH:mm:ss", CultureInfo.CurrentCulture);
        DateText.Text = now.ToString("ddd, dd MMM", CultureInfo.CurrentCulture);
    }
}