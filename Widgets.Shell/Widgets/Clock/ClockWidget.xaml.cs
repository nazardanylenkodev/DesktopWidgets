using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Widgets.Core.Abstractions;
using Widgets.Core.Models;

namespace Widgets.Shell.Clocking;

public partial class ClockWidget : UserControl, IWidget
{
    private static readonly SolidColorBrush DialInkBrush = FreezeBrush(System.Windows.Media.Color.FromRgb(15, 23, 42));

    private readonly DispatcherTimer _timer;
    private IWidgetHost? _host;

    private ThemeConfig _currentTheme = new(
        "Dark Glass",
        "#0B0C10",
        "#F8FAFC",
        "#38BDF8",
        0.88,
        16,
        "#334155",
        false);

    private WidgetAppearanceConfig _appearance = new();

    public string Id => "builtin.clock";
    public new string Name => "Clock";

    public ClockWidget()
    {
        InitializeComponent();
        BuildWallClockFace();

        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += (_, _) => UpdateClock();

        ApplyVisualState();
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
        _currentTheme = theme;
        ApplyVisualState();
    }

    public void ApplyAppearance(WidgetAppearanceConfig appearance)
    {
        _appearance = appearance ?? new WidgetAppearanceConfig();
        ApplyVisualState();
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
        DayText.Text = now.ToString("dddd", CultureInfo.CurrentCulture).ToUpperInvariant();

        UpdateAnalogHands(now);
    }

    private void UpdateAnalogHands(DateTime now)
    {
        HourRotate.Angle = (now.Hour % 12 + now.Minute / 60.0) * 30.0;
        MinuteRotate.Angle = (now.Minute + now.Second / 60.0) * 6.0;
        SecondRotate.Angle = now.Second * 6.0;
    }

    private void BuildWallClockFace()
    {
        TicksCanvas.Children.Clear();
        NumbersCanvas.Children.Clear();

        const double cx = 100;
        const double cy = 100;

        // 60 хвилинних поділок усередині диска (радіус диска = 98)
        for (int i = 0; i < 60; i++)
        {
            double angleRad = i * 6.0 * Math.PI / 180.0;
            bool isHour = i % 5 == 0;
            double outerR = 93;
            double innerR = isHour ? 84 : 88;

            var tick = new Line
            {
                X1 = cx + Math.Sin(angleRad) * innerR,
                Y1 = cy - Math.Cos(angleRad) * innerR,
                X2 = cx + Math.Sin(angleRad) * outerR,
                Y2 = cy - Math.Cos(angleRad) * outerR,
                Stroke = DialInkBrush,
                StrokeThickness = isHour ? 2.2 : 1.2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Tag = isHour
            };
            TicksCanvas.Children.Add(tick);
        }

        // 12 кілець-міток біля краю
        for (int h = 0; h < 12; h++)
        {
            double angleRad = h * 30.0 * Math.PI / 180.0;
            const double r = 78;
            double x = cx + Math.Sin(angleRad) * r;
            double y = cy - Math.Cos(angleRad) * r;

            var ring = new Ellipse
            {
                Width = 7,
                Height = 7,
                Stroke = DialInkBrush,
                StrokeThickness = 1.6,
                Fill = System.Windows.Media.Brushes.Transparent
            };
            Canvas.SetLeft(ring, x - 3.5);
            Canvas.SetTop(ring, y - 3.5);
            TicksCanvas.Children.Add(ring);
        }

        // Цифри 1..12 (12, 3, 6, 9 — великі)
        for (int h = 1; h <= 12; h++)
        {
            bool isCardinal = h is 12 or 3 or 6 or 9;
            double angleRad = h * 30.0 * Math.PI / 180.0;
            double r = isCardinal ? 58 : 63;

            var tb = new TextBlock
            {
                Text = h.ToString(CultureInfo.InvariantCulture),
                FontSize = isCardinal ? 30 : 14,
                FontWeight = isCardinal ? FontWeights.Medium : FontWeights.Normal,
                Foreground = DialInkBrush
            };

            tb.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
            double x = cx + Math.Sin(angleRad) * r - tb.DesiredSize.Width / 2.0;
            double y = cy - Math.Cos(angleRad) * r - tb.DesiredSize.Height / 2.0;

            Canvas.SetLeft(tb, x);
            Canvas.SetTop(tb, y);
            NumbersCanvas.Children.Add(tb);
        }
    }

    private void ApplyVisualState()
    {
        var primaryBrush = TryCreateBrush(_appearance.TextHex)
            ?? TryCreateBrush(_currentTheme.TextPrimaryHex)
            ?? System.Windows.Media.Brushes.White;

        var secondaryBrush = primaryBrush.Clone();
        secondaryBrush.Opacity = 0.72;
        secondaryBrush.Freeze();

        var accentBrush = TryCreateBrush(_currentTheme.AccentHex)
            ?? System.Windows.Media.Brushes.DeepSkyBlue;

        var fontFamily = TryCreateFontFamily(_appearance.FontFamily) ?? FontFamily;
        double baseSize = _appearance.FontSize is > 0 ? _appearance.FontSize.Value : 16;

        var variant = NormalizeVariant(_appearance.ClockVariant);
        bool isAnalog = string.Equals(variant, "Analog Wall", StringComparison.OrdinalIgnoreCase);

        DigitalBadgeBorder.Visibility = isAnalog ? Visibility.Collapsed : Visibility.Visible;
        AnalogClockHost.Visibility = isAnalog ? Visibility.Visible : Visibility.Collapsed;

        // Аналоговий годинник: жорсткий контраст без затирання кольорами теми
        HourHand.Stroke = DialInkBrush;
        MinuteHand.Stroke = DialInkBrush;
        SecondHand.Stroke = DialInkBrush;
        CenterCap.Fill = DialInkBrush;
        HourHand.Visibility = Visibility.Visible;
        MinuteHand.Visibility = Visibility.Visible;
        SecondHand.Visibility = Visibility.Visible;
        HourHand.Opacity = 1;
        MinuteHand.Opacity = 1;
        SecondHand.Opacity = 1;

        // Цифрові режими
        FontFamily = fontFamily;
        TimeText.FontFamily = fontFamily;
        DateText.FontFamily = fontFamily;
        DayText.FontFamily = fontFamily;

        TimeText.Foreground = primaryBrush;
        DateText.Foreground = secondaryBrush;
        DayText.Foreground = accentBrush;

        DigitalBadgeBorder.Background = System.Windows.Media.Brushes.Transparent;
        DigitalBadgeBorder.BorderBrush = null;
        DigitalBadgeBorder.BorderThickness = new Thickness(0);
        DigitalBadgeBorder.Padding = new Thickness(0);

        DayText.Visibility = Visibility.Collapsed;
        DateText.Visibility = Visibility.Visible;

        switch (variant)
        {
            case "Minimal Mono":
                var mono = TryCreateFontFamily("Cascadia Mono") ?? fontFamily;
                TimeText.FontFamily = mono;
                TimeText.FontSize = Math.Max(22, baseSize * 1.9);
                TimeText.FontWeight = FontWeights.Medium;
                DateText.Visibility = Visibility.Collapsed;
                break;

            case "Stacked Date":
                DayText.Visibility = Visibility.Visible;
                TimeText.FontSize = Math.Max(20, baseSize * 1.65);
                TimeText.FontWeight = FontWeights.SemiBold;
                DateText.FontSize = Math.Max(11, baseSize * 0.78);
                break;

            case "Accent Pill":
                var pillBg = accentBrush.Clone();
                pillBg.Opacity = 0.18;
                pillBg.Freeze();

                var pillBorder = accentBrush.Clone();
                pillBorder.Opacity = 0.55;
                pillBorder.Freeze();

                DigitalBadgeBorder.Background = pillBg;
                DigitalBadgeBorder.BorderBrush = pillBorder;
                DigitalBadgeBorder.BorderThickness = new Thickness(1);
                DigitalBadgeBorder.Padding = new Thickness(14, 8, 14, 8);
                TimeText.FontSize = Math.Max(20, baseSize * 1.6);
                TimeText.FontWeight = FontWeights.SemiBold;
                DateText.FontSize = Math.Max(11, baseSize * 0.78);
                break;

            case "Classic":
            default:
                TimeText.FontSize = Math.Max(22, baseSize * 1.95);
                TimeText.FontWeight = FontWeights.SemiBold;
                DateText.FontSize = Math.Max(12, baseSize * 0.82);
                break;
        }

        UpdateClock();
    }

    private static string NormalizeVariant(string? raw) => raw?.Trim() switch
    {
        "Minimal Mono" => "Minimal Mono",
        "Stacked Date" => "Stacked Date",
        "Accent Pill" => "Accent Pill",
        "Analog Wall" => "Analog Wall",
        _ => "Classic"
    };

    private static SolidColorBrush FreezeBrush(System.Windows.Media.Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static SolidColorBrush? TryCreateBrush(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return null;

        try
        {
            var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex.Trim());
            return FreezeBrush(color);
        }
        catch
        {
            return null;
        }
    }

    private static System.Windows.Media.FontFamily? TryCreateFontFamily(string? familyName)
    {
        if (string.IsNullOrWhiteSpace(familyName))
            return null;

        try
        {
            return new System.Windows.Media.FontFamily(familyName.Trim());
        }
        catch
        {
            return null;
        }
    }
}