using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Widgets.Core.Abstractions;
using Widgets.Core.Models;

namespace Widgets.Shell.MediaPlayer;

public partial class MediaPlayerWidget : UserControl, IWidget
{
    private readonly DispatcherTimer _pollTimer;
    private readonly NowPlayingService? _nowPlayingService;
    private readonly bool _ownsService;

    private IWidgetHost? _host;
    private bool _isPaused;
    private bool _isPlaying;
    private bool _isSeeking;
    private TimeSpan _position;
    private TimeSpan _duration;

    public string Id => "builtin.media";
    public string Name => "Media Player";

    public MediaPlayerWidget()
        : this(nowPlayingService: null, ownsService: false)
    {
    }

    public MediaPlayerWidget(NowPlayingService? nowPlayingService, bool ownsService = false)
    {
        InitializeComponent();

        _nowPlayingService = nowPlayingService;
        _ownsService = ownsService;

        _pollTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _pollTimer.Tick += OnPollTimerTick;
    }

    public void Initialize(IWidgetHost host)
    {
        _host = host;
        UpdateSeekSlider();
        UpdateTimeText();
        UpdatePlayPauseGlyph();

        if (_nowPlayingService is not null)
        {
            _nowPlayingService.SnapshotChanged += OnSnapshotChanged;
            _ = StartServiceSafeAsync();
        }

        _pollTimer.Start();
    }

    public void OnThemeChanged(ThemeConfig theme)
    {
        var textBrush = CreateBrush(theme.TextPrimaryHex, "#F4F4F8");
        var accentBrush = CreateBrush(theme.AccentHex, "#7C5CFF");

        TitleText.Foreground = textBrush;
        ArtistText.Foreground = textBrush;
        TimeText.Foreground = textBrush;
        SeekSlider.Foreground = accentBrush;
    }

    public void OnPause()
    {
        _isPaused = true;
        _pollTimer.Stop();
    }

    public void OnResume()
    {
        _isPaused = false;
        if (_nowPlayingService is not null)
            _ = RefreshTimelineSafeAsync();
        _pollTimer.Start();
    }

    public void Dispose()
    {
        _pollTimer.Stop();
        _pollTimer.Tick -= OnPollTimerTick;

        if (_nowPlayingService is not null)
        {
            _nowPlayingService.SnapshotChanged -= OnSnapshotChanged;
            if (_ownsService)
                _nowPlayingService.Dispose();
        }

        ThumbnailImage.Source = null;
    }

    public void SetNowPlaying(
        string? source,
        string? title,
        string? artist,
        TimeSpan position,
        TimeSpan duration,
        bool isPlaying,
        ImageSource? thumbnail = null)
    {
        SourceText.Text = string.IsNullOrWhiteSpace(source) ? "Now Playing" : source;
        TitleText.Text = string.IsNullOrWhiteSpace(title) ? "Нічого не грає" : title;
        ArtistText.Text = artist ?? string.Empty;

        _position = position < TimeSpan.Zero ? TimeSpan.Zero : position;
        _duration = duration < TimeSpan.Zero ? TimeSpan.Zero : duration;
        _isPlaying = isPlaying;

        if (thumbnail is not null)
            ThumbnailImage.Source = thumbnail;

        UpdateSeekSlider();
        UpdateTimeText();
        UpdatePlayPauseGlyph();
    }

    private void OnSnapshotChanged(NowPlayingSnapshot snapshot)
    {
        if (!Dispatcher.CheckAccess())
        {
            _ = Dispatcher.InvokeAsync(() => OnSnapshotChanged(snapshot));
            return;
        }

        if (!snapshot.HasSession)
        {
            _isSeeking = false;
            SetNowPlaying(
                source: "Now Playing",
                title: "Нічого не грає",
                artist: string.Empty,
                position: TimeSpan.Zero,
                duration: TimeSpan.Zero,
                isPlaying: false,
                thumbnail: null);
            ThumbnailImage.Source = null;
            return;
        }

        SetNowPlaying(
            source: snapshot.SourceApp,
            title: snapshot.Title,
            artist: snapshot.Artist,
            position: snapshot.Position,
            duration: snapshot.Duration,
            isPlaying: snapshot.IsPlaying,
            thumbnail: snapshot.Thumbnail);
    }

    private async Task StartServiceSafeAsync()
    {
        try
        {
            if (_nowPlayingService is not null)
                await _nowPlayingService.StartAsync();
        }
        catch (Exception ex)
        {
            _host?.Log($"MediaPlayerWidget: StartAsync failed: {ex.Message}");
        }
    }

    private async Task RefreshTimelineSafeAsync()
    {
        try
        {
            if (_nowPlayingService is not null)
                await _nowPlayingService.RefreshTimelineAsync();
        }
        catch (Exception ex)
        {
            _host?.Log($"MediaPlayerWidget: RefreshTimeline failed: {ex.Message}");
        }
    }

    private void OnPollTimerTick(object? sender, EventArgs e)
    {
        if (_isPaused || !_isPlaying)
            return;

        if (_nowPlayingService is not null)
        {
            if (!_isSeeking)
                _ = RefreshTimelineSafeAsync();
            return;
        }

        if (_duration > TimeSpan.Zero && _position < _duration)
        {
            _position += TimeSpan.FromSeconds(1);
            if (_position > _duration)
                _position = _duration;

            UpdateSeekSlider();
            UpdateTimeText();
        }
    }

    private void OnSeekDragStart(object sender, MouseButtonEventArgs e)
    {
        if (_duration <= TimeSpan.Zero)
            return;

        _isSeeking = true;
    }

    private void OnSeekValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_isSeeking || _duration <= TimeSpan.Zero)
            return;

        var previewPosition = TimeSpan.FromSeconds(Math.Clamp(e.NewValue, 0, _duration.TotalSeconds));
        TimeText.Text = $"{FormatTime(previewPosition)} / {FormatTime(_duration)}";
    }

    private void OnSeekDragEnd(object sender, MouseButtonEventArgs e)
    {
        if (!_isSeeking)
            return;

        _isSeeking = false;

        if (_duration <= TimeSpan.Zero)
        {
            UpdateSeekSlider();
            UpdateTimeText();
            return;
        }

        var target = TimeSpan.FromSeconds(Math.Clamp(SeekSlider.Value, 0, _duration.TotalSeconds));
        _position = target;
        UpdateTimeText();

        if (_nowPlayingService is not null)
            _ = RunCommandSafeAsync(() => _nowPlayingService.SeekAsync(target), "Seek");
    }

    private void OnPrevClick(object sender, RoutedEventArgs e)
    {
        if (_nowPlayingService is null)
        {
            _host?.Log("MediaPlayerWidget: Previous track requested");
            return;
        }

        _ = RunCommandSafeAsync(() => _nowPlayingService.PreviousAsync(), "Previous");
    }

    private void OnPlayPauseClick(object sender, RoutedEventArgs e)
    {
        if (_nowPlayingService is null)
        {
            _isPlaying = !_isPlaying;
            UpdatePlayPauseGlyph();
            _host?.Log($"MediaPlayerWidget: IsPlaying={_isPlaying}");
            return;
        }

        _ = RunCommandSafeAsync(() => _nowPlayingService.TogglePlayPauseAsync(), "TogglePlayPause");
    }

    private void OnNextClick(object sender, RoutedEventArgs e)
    {
        if (_nowPlayingService is null)
        {
            _host?.Log("MediaPlayerWidget: Next track requested");
            return;
        }

        _ = RunCommandSafeAsync(() => _nowPlayingService.NextAsync(), "Next");
    }

    private async Task RunCommandSafeAsync(Func<Task> action, string commandName)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            _host?.Log($"MediaPlayerWidget: {commandName} failed: {ex.Message}");
        }
    }

    private void UpdateSeekSlider()
    {
        var hasDuration = _duration > TimeSpan.Zero;
        SeekSlider.IsEnabled = hasDuration;
        SeekSlider.Maximum = hasDuration ? _duration.TotalSeconds : 1;

        if (!_isSeeking)
        {
            var clamped = hasDuration
                ? Math.Clamp(_position.TotalSeconds, 0, SeekSlider.Maximum)
                : 0;
            SeekSlider.Value = clamped;
        }
    }

    private void UpdatePlayPauseGlyph()
    {
        PlayPauseButton.Content = _isPlaying ? "⏸" : "▶";
    }

    private void UpdateTimeText()
    {
        TimeText.Text = $"{FormatTime(_position)} / {FormatTime(_duration)}";
    }

    private static string FormatTime(TimeSpan span)
    {
        if (span.TotalHours >= 1)
            return span.ToString(@"hh\:mm\:ss");

        return span.ToString(@"mm\:ss");
    }

    private static SolidColorBrush CreateBrush(string? hex, string fallbackHex)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(hex))
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }
        catch
        {
            // Fallback color.
        }

        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(fallbackHex));
    }
}