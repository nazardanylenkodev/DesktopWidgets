using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Widgets.Core.Abstractions;
using Widgets.Core.Models;

namespace Widgets.Shell.Weather;

public enum WeatherConditionKind
{
    Clear,
    Clouds,
    Rain,
    Snow,
    Wind
}

public sealed record WeatherSnapshot(
    double TemperatureC,
    string ConditionLabel,
    string Location,
    WeatherConditionKind Kind);

public partial class WeatherWidget : UserControl, IWidget, IDisposable
{
    private sealed record FxParticle(UIElement Element, double X, double Y, double Vx, double Vy, double Length);

    private readonly DispatcherTimer _fxTimer;
    private readonly List<FxParticle> _particles = [];
    private readonly Random _rng = new();

    private IWidgetHost? _host;
    private WeatherConditionKind _currentKind = WeatherConditionKind.Clear;
    private bool _isPaused;
    private bool _disposed;

    public string Id => "weather";
    public string Title => "Weather";

    public WeatherWidget()
    {
        InitializeComponent();

        _fxTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(33) // ~30 FPS для легкого оверлею
        };
        _fxTimer.Tick += OnFxTick;

        SizeChanged += (_, _) => RebuildParticlesForCurrentCondition();
    }

    public void Initialize(IWidgetHost host)
    {
        _host = host;

        // Стартовий знімок, щоб віджет не висів на "--°" до підключення сервісу погоди
        SetWeather(new WeatherSnapshot(
            TemperatureC: -5,
            ConditionLabel: "Snow",
            Location: "Local",
            Kind: WeatherConditionKind.Snow));
    }

    public void OnThemeChanged(ThemeConfig theme)
    {
        if (!string.IsNullOrWhiteSpace(theme.TextPrimaryHex))
        {
            try
            {
                var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.TextPrimaryHex));
                brush.Freeze();
                Foreground = brush;
            }
            catch
            {
                // Ігноруємо некоректний HEX
            }
        }
    }

    public void OnPause() => SetPaused(true);

    public void OnResume() => SetPaused(false);

    public void SetWeather(WeatherSnapshot snapshot)
    {
        TemperatureText.Text = $"{Math.Round(snapshot.TemperatureC):0}°";
        ConditionText.Text = snapshot.ConditionLabel;
        LocationText.Text = string.IsNullOrWhiteSpace(snapshot.Location) ? "Local" : snapshot.Location;
        IconText.Text = MapIcon(snapshot.Kind);

        if (_currentKind != snapshot.Kind)
        {
            _currentKind = snapshot.Kind;
            RebuildParticlesForCurrentCondition();
        }

        UpdateAnimationState();
    }

    public static WeatherConditionKind MapWmoCode(int code, double windKmh = 0)
    {
        if (code is 71 or 73 or 75 or 77 or 85 or 86)
            return WeatherConditionKind.Snow;

        if (code is 51 or 53 or 55 or 56 or 57 or 61 or 63 or 65 or 66 or 67 or 80 or 81 or 82 or 95 or 96 or 99)
            return WeatherConditionKind.Rain;

        if (windKmh >= 35)
            return WeatherConditionKind.Wind;

        if (code is 1 or 2 or 3 or 45 or 48)
            return WeatherConditionKind.Clouds;

        return WeatherConditionKind.Clear;
    }

    public void ApplyAppearance(WidgetAppearanceConfig? appearance)
    {
        if (appearance is null)
        {
            ClearValue(FontFamilyProperty);
            ClearValue(FontSizeProperty);
            ClearValue(ForegroundProperty);
            return;
        }

        if (!string.IsNullOrWhiteSpace(appearance.FontFamily))
            FontFamily = new System.Windows.Media.FontFamily(appearance.FontFamily);

        if (appearance.FontSize is > 0)
            FontSize = appearance.FontSize.Value;

        if (!string.IsNullOrWhiteSpace(appearance.TextHex))
        {
            try
            {
                var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(appearance.TextHex));
                brush.Freeze();
                Foreground = brush;
            }
            catch
            {
                // Ігноруємо некоректний HEX
            }
        }
    }

    public void SetPaused(bool paused)
    {
        _isPaused = paused;
        UpdateAnimationState();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        RebuildParticlesForCurrentCondition();
        UpdateAnimationState();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => _fxTimer.Stop();

    private void UpdateAnimationState()
    {
        bool shouldAnimate = !_disposed && !_isPaused && SupportsAnimation(_currentKind);
        FxCanvas.Visibility = shouldAnimate ? Visibility.Visible : Visibility.Collapsed;

        if (shouldAnimate)
        {
            if (!_fxTimer.IsEnabled)
                _fxTimer.Start();
        }
        else
        {
            _fxTimer.Stop();
        }
    }

    private static bool SupportsAnimation(WeatherConditionKind kind) =>
        kind is WeatherConditionKind.Rain
            or WeatherConditionKind.Wind
            or WeatherConditionKind.Snow
            or WeatherConditionKind.Clouds;

    private static string MapIcon(WeatherConditionKind kind) => kind switch
    {
        WeatherConditionKind.Rain => "🌧️",
        WeatherConditionKind.Wind => "💨",
        WeatherConditionKind.Snow => "❄️",
        WeatherConditionKind.Clouds => "☁️",
        _ => "☀️"
    };

    private void RebuildParticlesForCurrentCondition()
    {
        FxCanvas.Children.Clear();
        _particles.Clear();

        if (!SupportsAnimation(_currentKind))
            return;

        double w = ActualWidth > 0 ? ActualWidth : MinWidth;
        double h = ActualHeight > 0 ? ActualHeight : MinHeight;
        if (w <= 0 || h <= 0)
            return;

        int count = _currentKind switch
        {
            WeatherConditionKind.Rain => 22,
            WeatherConditionKind.Snow => 18,
            WeatherConditionKind.Wind => 7,
            WeatherConditionKind.Clouds => 4,
            _ => 0
        };

        for (int i = 0; i < count; i++)
        {
            double x = _rng.NextDouble() * w;
            double y = _rng.NextDouble() * h;

            UIElement el;
            double vx, vy, len;

            switch (_currentKind)
            {
                case WeatherConditionKind.Rain:
                    len = 10 + _rng.NextDouble() * 8;
                    vx = -1.6;
                    vy = 6.5 + _rng.NextDouble() * 3.0;
                    var rainBrush = new SolidColorBrush(Color.FromArgb(140, 186, 230, 253));
                    rainBrush.Freeze();
                    el = new Line
                    {
                        X1 = 0,
                        Y1 = 0,
                        X2 = vx * 1.4,
                        Y2 = len,
                        Stroke = rainBrush,
                        StrokeThickness = 1.2,
                        StrokeStartLineCap = PenLineCap.Round,
                        StrokeEndLineCap = PenLineCap.Round
                    };
                    break;

                case WeatherConditionKind.Snow:
                    len = 3 + _rng.NextDouble() * 3.5;
                    vx = (_rng.NextDouble() - 0.5) * 0.9;
                    vy = 0.9 + _rng.NextDouble() * 1.1;
                    var snowBrush = new SolidColorBrush(Color.FromArgb(190, 248, 250, 252));
                    snowBrush.Freeze();
                    el = new Ellipse
                    {
                        Width = len,
                        Height = len,
                        Fill = snowBrush
                    };
                    break;

                case WeatherConditionKind.Wind:
                    len = 28 + _rng.NextDouble() * 34;
                    vx = 4.5 + _rng.NextDouble() * 3.5;
                    vy = (_rng.NextDouble() - 0.5) * 0.35;
                    var windBrush = new SolidColorBrush(Color.FromArgb(110, 226, 232, 240));
                    windBrush.Freeze();
                    el = new Line
                    {
                        X1 = 0,
                        Y1 = 0,
                        X2 = len,
                        Y2 = 0,
                        Stroke = windBrush,
                        StrokeThickness = 1.4,
                        StrokeStartLineCap = PenLineCap.Round,
                        StrokeEndLineCap = PenLineCap.Round
                    };
                    break;

                default: // WeatherConditionKind.Clouds
                    len = 64 + _rng.NextDouble() * 46;
                    vx = 0.35 + _rng.NextDouble() * 0.35;
                    vy = 0;
                    var cloudBrush = new SolidColorBrush(Color.FromArgb(42, 203, 213, 225));
                    cloudBrush.Freeze();
                    el = new Border
                    {
                        Width = len,
                        Height = 18 + _rng.NextDouble() * 10,
                        CornerRadius = new CornerRadius(12),
                        Background = cloudBrush
                    };
                    break;
            }

            Canvas.SetLeft(el, x);
            Canvas.SetTop(el, y);
            FxCanvas.Children.Add(el);
            _particles.Add(new FxParticle(el, x, y, vx, vy, len));
        }
    }

    private void OnFxTick(object? sender, EventArgs e)
    {
        if (_disposed || _isPaused || _particles.Count == 0)
            return;

        double w = ActualWidth > 0 ? ActualWidth : MinWidth;
        double h = ActualHeight > 0 ? ActualHeight : MinHeight;

        for (int i = 0; i < _particles.Count; i++)
        {
            var p = _particles[i];
            double nx = p.X + p.Vx;
            double ny = p.Y + p.Vy;

            if (_currentKind == WeatherConditionKind.Snow)
                nx += Math.Sin((ny + i * 17) * 0.08) * 0.45;

            if (nx > w + p.Length) nx = -p.Length;
            if (nx < -p.Length) nx = w + p.Length;
            if (ny > h + p.Length) ny = -p.Length;
            if (ny < -p.Length) ny = h + p.Length;

            Canvas.SetLeft(p.Element, nx);
            Canvas.SetTop(p.Element, ny);
            _particles[i] = p with { X = nx, Y = ny };
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _fxTimer.Stop();
        _fxTimer.Tick -= OnFxTick;
        FxCanvas.Children.Clear();
        _particles.Clear();
    }
}