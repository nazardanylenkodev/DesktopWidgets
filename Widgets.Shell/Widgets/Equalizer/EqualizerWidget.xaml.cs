using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Widgets.Core.Abstractions;
using Widgets.Core.Models;
using Widgets.Shell.MediaPlayer;

namespace Widgets.Shell.Equalizer;

public partial class EqualizerWidget : UserControl, IWidget, IDisposable
{
    private const int BarCount = 16;

    private readonly NowPlayingService? _nowPlayingService;
    private readonly bool _ownsService;
    private readonly DispatcherTimer _animTimer;
    private readonly Border[] _bars = new Border[BarCount];
    private readonly double[] _heights = new double[BarCount];
    private readonly double[] _targets = new double[BarCount];
    private readonly Random _rng = new();
    private double _beatEnergy;

    private IWidgetHost? _host;
    private bool _isPausedByHost;
    private bool _isPlaying;
    private bool _disposed;
    private double _phase;

    public string Id => "builtin.equalizer";
    public new string Name => "Equalizer";

    public EqualizerWidget()
        : this(nowPlayingService: null, ownsService: false)
    {
    }

    public EqualizerWidget(NowPlayingService? nowPlayingService, bool ownsService = false)
    {
        InitializeComponent();

        _nowPlayingService = nowPlayingService;
        _ownsService = ownsService;

        BuildBars();

        _animTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(24)
        };
        _animTimer.Tick += OnAnimTick;

        Loaded += (_, _) =>
        {
            UpdateTimerState();
            RenderBars();
        };
    }

    public void Initialize(IWidgetHost host)
    {
        _host = host;

        if (_nowPlayingService is not null)
        {
            _nowPlayingService.SubscribeAndReplay(OnSnapshotChanged, out var initialSnapshot);
            ApplySnapshot(initialSnapshot);
        }

        IsVisibleChanged += OnIsVisibleChanged;
        UpdateTimerState();
    }

    public void OnThemeChanged(ThemeConfig theme)
    {
        var accentBrush = CreateBrush(theme.AccentHex, "#7C5CFF");

        foreach (var bar in _bars)
        {
            if (bar is not null)
                bar.Background = accentBrush;
        }
    }

    public void OnPause()
    {
        _isPausedByHost = true;
        UpdateTimerState();
    }

    public void OnResume()
    {
        _isPausedByHost = false;

        if (_nowPlayingService is not null)
            OnSnapshotChanged(_nowPlayingService.CurrentSnapshot);

        UpdateTimerState();
        RenderBars();
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _animTimer.Stop();
        _animTimer.Tick -= OnAnimTick;
        IsVisibleChanged -= OnIsVisibleChanged;

        if (_nowPlayingService is not null)
        {
            _nowPlayingService.SnapshotChanged -= OnSnapshotChanged;
            if (_ownsService)
                _nowPlayingService.Dispose();
        }
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_disposed)
            return;

        if (e.NewValue is true && IsLoaded)
        {
            if (_nowPlayingService is not null)
                OnSnapshotChanged(_nowPlayingService.CurrentSnapshot);

            UpdateTimerState();
            RenderBars();
        }
    }

    private void BuildBars()
    {
        BarsHost.ColumnDefinitions.Clear();
        BarsHost.RowDefinitions.Clear();
        BarsHost.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        BarsHost.Children.Clear();

        var defaultBrush = CreateBrush("#7C5CFF", "#7C5CFF");

        for (int i = 0; i < BarCount; i++)
        {
            if (i > 0)
                BarsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });

            BarsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var bar = new Border
            {
                CornerRadius = new CornerRadius(2),
                VerticalAlignment = VerticalAlignment.Bottom,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch,
                Height = 6,
                Opacity = 1,
                Visibility = Visibility.Visible,
                Background = defaultBrush
            };

            Grid.SetRow(bar, 0);
            Grid.SetColumn(bar, i * 2);
            System.Windows.Controls.Panel.SetZIndex(bar, 2);
            BarsHost.Children.Add(bar);
            _bars[i] = bar;
            _heights[i] = 0.12;
            _targets[i] = 0.12;
        }
    }

    private void BarsHost_SizeChanged(object sender, SizeChangedEventArgs e) => RenderBars();

    private void OnSnapshotChanged(NowPlayingSnapshot snapshot)
    {
        if (!Dispatcher.CheckAccess())
        {
            _ = Dispatcher.InvokeAsync(() => OnSnapshotChanged(snapshot));
            return;
        }

        ApplySnapshot(snapshot);
    }

    private void ApplySnapshot(NowPlayingSnapshot? snapshot)
    {
        _isPlaying = snapshot is not null && snapshot.HasSession && snapshot.IsPlaying;
        UpdateTimerState();
    }

    private void UpdateTimerState()
    {
        if (_disposed || _isPausedByHost || !_isPlaying)
        {
            _animTimer.Stop();
            _beatEnergy = 0;
            DecayToIdle();
            return;
        }

        if (!_animTimer.IsEnabled)
            _animTimer.Start();
    }

    private void OnAnimTick(object? sender, EventArgs e)
    {
        if (_disposed || _isPausedByHost || !_isPlaying)
        {
            UpdateTimerState();
            return;
        }

        _phase += 0.42;

        if (_rng.NextDouble() < 0.16)
            _beatEnergy = Math.Min(1.0, _beatEnergy + 0.45 + _rng.NextDouble() * 0.45);
        else
            _beatEnergy *= 0.84;

        for (int i = 0; i < BarCount; i++)
        {
            double bandWeight = 1.0 - (i / (double)BarCount) * 0.35;
            double waveA = 0.5 + 0.5 * Math.Sin(_phase * 1.35 + i * 0.72);
            double waveB = 0.5 + 0.5 * Math.Cos(_phase * 2.15 - i * 0.48);
            double jitter = (_rng.NextDouble() - 0.35) * 0.45;

            double raw = 0.45 * waveA + 0.35 * waveB + _beatEnergy * bandWeight + jitter;
            _targets[i] = Math.Clamp(raw, 0.08, 1.0);

            double lerp = _targets[i] > _heights[i] ? 0.68 : 0.32;
            _heights[i] += (_targets[i] - _heights[i]) * lerp;
        }

        RenderBars();
    }

    private void DecayToIdle()
    {
        for (int i = 0; i < BarCount; i++)
            _heights[i] = 0.12;

        RenderBars();
    }

    private void RenderBars()
    {
        double maxHeight = BarsHost.ActualHeight > 12 ? BarsHost.ActualHeight : 64;

        for (int i = 0; i < BarCount; i++)
        {
            var bar = _bars[i];
            if (bar is null)
                continue;

            bar.Visibility = Visibility.Visible;
            bar.Opacity = 1;
            bar.Height = Math.Max(6, _heights[i] * maxHeight);
        }
    }

    private static SolidColorBrush CreateBrush(string? hex, string fallbackHex)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(hex))
            {
                var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
                brush.Freeze();
                return brush;
            }
        }
        catch
        {
            // Fallback.
        }

        var fallback = new SolidColorBrush((Color)ColorConverter.ConvertFromString(fallbackHex));
        fallback.Freeze();
        return fallback;
    }
}