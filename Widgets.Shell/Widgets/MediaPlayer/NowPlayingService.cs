using System.IO;
using System.Windows.Media.Imaging;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace Widgets.Shell.MediaPlayer;

public sealed record NowPlayingSnapshot(
    bool HasSession,
    string SourceApp,
    string Title,
    string Artist,
    bool IsPlaying,
    bool CanSeek,
    TimeSpan Position,
    TimeSpan Duration,
    BitmapImage? Thumbnail)
{
    public static NowPlayingSnapshot Empty { get; } = new(
        HasSession: false,
        SourceApp: string.Empty,
        Title: "Нічого не грає",
        Artist: string.Empty,
        IsPlaying: false,
        CanSeek: false,
        Position: TimeSpan.Zero,
        Duration: TimeSpan.Zero,
        Thumbnail: null);
}

public sealed class NowPlayingService : IDisposable
{
    private readonly object _snapshotLock = new();
    private NowPlayingSnapshot _currentSnapshot = NowPlayingSnapshot.Empty;

    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _currentSession;

    public NowPlayingSnapshot CurrentSnapshot
    {
        get
        {
            lock (_snapshotLock)
                return _currentSnapshot;
        }
    }

    public event Action<NowPlayingSnapshot>? SnapshotChanged;

    public void SubscribeAndReplay(Action<NowPlayingSnapshot> handler, out NowPlayingSnapshot initialSnapshot)
    {
        lock (_snapshotLock)
        {
            SnapshotChanged += handler;
            initialSnapshot = _currentSnapshot;
        }
    }

    public async Task StartAsync()
    {
        _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        _manager.SessionsChanged += OnSessionsChanged;
        _manager.CurrentSessionChanged += OnCurrentSessionChanged;

        AttachSession(_manager.GetCurrentSession());
        await PublishSnapshotAsync();
    }

    public async Task TogglePlayPauseAsync()
    {
        if (_currentSession is null) return;
        var info = _currentSession.GetPlaybackInfo();
        if (info?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
            await _currentSession.TryPauseAsync();
        else
            await _currentSession.TryPlayAsync();
    }

    public async Task PreviousAsync()
    {
        if (_currentSession is not null)
            await _currentSession.TrySkipPreviousAsync();
    }

    public async Task NextAsync()
    {
        if (_currentSession is not null)
            await _currentSession.TrySkipNextAsync();
    }

    public async Task SeekAsync(TimeSpan position)
    {
        if (_currentSession is not null)
            await _currentSession.TryChangePlaybackPositionAsync(position.Ticks);
    }

    public async Task RefreshTimelineAsync() => await PublishSnapshotAsync();

    private void OnSessionsChanged(GlobalSystemMediaTransportControlsSessionManager sender, SessionsChangedEventArgs args)
    {
        AttachSession(sender.GetCurrentSession());
        _ = PublishSnapshotAsync();
    }

    private void OnCurrentSessionChanged(GlobalSystemMediaTransportControlsSessionManager sender, CurrentSessionChangedEventArgs args)
    {
        AttachSession(sender.GetCurrentSession());
        _ = PublishSnapshotAsync();
    }

    private void AttachSession(GlobalSystemMediaTransportControlsSession? session)
    {
        if (ReferenceEquals(_currentSession, session))
            return;

        DetachSession();
        _currentSession = session;

        if (_currentSession is null)
            return;

        _currentSession.MediaPropertiesChanged += OnSessionChanged;
        _currentSession.PlaybackInfoChanged += OnSessionChanged;
        _currentSession.TimelinePropertiesChanged += OnSessionChanged;
    }

    private void DetachSession()
    {
        if (_currentSession is null)
            return;

        _currentSession.MediaPropertiesChanged -= OnSessionChanged;
        _currentSession.PlaybackInfoChanged -= OnSessionChanged;
        _currentSession.TimelinePropertiesChanged -= OnSessionChanged;
        _currentSession = null;
    }

    private void OnSessionChanged(GlobalSystemMediaTransportControlsSession sender, object args) =>
        _ = PublishSnapshotAsync();

    private void PublishSnapshot(NowPlayingSnapshot snapshot)
    {
        lock (_snapshotLock)
            _currentSnapshot = snapshot;

        SnapshotChanged?.Invoke(snapshot);
    }

    private async Task PublishSnapshotAsync()
    {
        var session = _currentSession;
        if (session is null)
        {
            PublishSnapshot(NowPlayingSnapshot.Empty);
            return;
        }

        var props = await session.TryGetMediaPropertiesAsync();
        var playback = session.GetPlaybackInfo();
        var timeline = session.GetTimelineProperties();

        var isPlaying = playback?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        var duration = timeline?.EndTime > TimeSpan.Zero ? timeline.EndTime : TimeSpan.Zero;
        var position = timeline?.Position ?? TimeSpan.Zero;
        var canSeek = duration > TimeSpan.Zero;

        BitmapImage? thumb = null;
        if (props?.Thumbnail is not null)
            thumb = await LoadThumbnailAsync(props.Thumbnail);

        var sourceApp = FormatSourceApp(session.SourceAppUserModelId);
        var title = string.IsNullOrWhiteSpace(props?.Title) ? "Без назви" : props.Title;
        var artist = props?.Artist ?? string.Empty;

        PublishSnapshot(new NowPlayingSnapshot(
            true, sourceApp, title, artist, isPlaying, canSeek, position, duration, thumb));
    }

    private static async Task<BitmapImage?> LoadThumbnailAsync(IRandomAccessStreamReference reference)
    {
        using var stream = await reference.OpenReadAsync();
        using var netStream = stream.AsStreamForRead();
        using var mem = new MemoryStream();
        await netStream.CopyToAsync(mem);
        mem.Position = 0;

        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = mem;
        image.EndInit();
        image.Freeze();
        return image;
    }

    private static string FormatSourceApp(string appId)
    {
        if (string.IsNullOrWhiteSpace(appId)) return "System";
        var lower = appId.ToLowerInvariant();
        if (lower.Contains("chrome")) return "Chrome";
        if (lower.Contains("msedge") || lower.Contains("edge")) return "Edge";
        if (lower.Contains("firefox")) return "Firefox";
        if (lower.Contains("spotify")) return "Spotify";
        return appId;
    }

    public void Dispose()
    {
        DetachSession();
        if (_manager is not null)
        {
            _manager.SessionsChanged -= OnSessionsChanged;
            _manager.CurrentSessionChanged -= OnCurrentSessionChanged;
        }
    }
}