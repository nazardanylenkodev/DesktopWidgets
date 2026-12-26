using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows.Threading;
using Widgets.Core.Models;

namespace Widgets.Shell.Weather;

public sealed record WeatherServiceOptions(
    double Latitude = 59.4370,
    double Longitude = 24.7536,
    string LocationName = "Tallinn",
    TimeSpan? RefreshInterval = null,
    string? ApiKey = null,
    string? BaseUrl = null);

public sealed class WeatherService : IDisposable
{
    private sealed record CachedWeatherSnapshot(
        double TemperatureC,
        string ConditionLabel,
        string Location,
        WeatherConditionKind Kind,
        DateTimeOffset UpdatedAtUtc);

    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(10)
    };

    private static readonly string CachePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DesktopWidgets",
        "weather.json");

    private readonly DispatcherTimer _refreshTimer;
    private readonly WeatherServiceOptions _options;
    private readonly Action<WeatherSnapshot> _onSnapshot;
    private readonly Action<string>? _onLog;

    private CancellationTokenSource? _cts;
    private bool _isPaused;
    private bool _disposed;

    public WeatherService(
        Action<WeatherSnapshot> onSnapshot,
        WeatherServiceOptions? options = null,
        Action<string>? onLog = null)
    {
        _onSnapshot = onSnapshot;
        _options = options ?? new WeatherServiceOptions();
        _onLog = onLog;

        var interval = _options.RefreshInterval ?? TimeSpan.FromMinutes(20);
        _refreshTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = interval
        };
        _refreshTimer.Tick += async (_, _) => await RefreshAsync();
    }

    public void Start()
    {
        if (_disposed)
            return;

        var cached = TryLoadCache();
        if (cached is not null)
        {
            _onSnapshot(new WeatherSnapshot(
                cached.TemperatureC,
                cached.ConditionLabel,
                cached.Location,
                cached.Kind));
        }

        _refreshTimer.Start();
        _ = RefreshAsync();
    }

    public void SetPaused(bool paused)
    {
        _isPaused = paused;

        if (_disposed)
            return;

        if (paused)
        {
            _refreshTimer.Stop();
            _cts?.Cancel();
        }
        else
        {
            _refreshTimer.Start();
            _ = RefreshAsync();
        }
    }

    public async Task RefreshAsync()
    {
        if (_disposed || _isPaused)
            return;

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        try
        {
            var url = BuildForecastUrl();

            using var response = await Http.GetAsync(url, ct).ConfigureAwait(true);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(true);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct).ConfigureAwait(true);

            if (!doc.RootElement.TryGetProperty("current", out var current))
                return;

            double temp = current.TryGetProperty("temperature_2m", out var tProp) && tProp.TryGetDouble(out var tVal)
                ? tVal
                : 0;
            int code = current.TryGetProperty("weather_code", out var cProp) && cProp.TryGetInt32(out var cVal)
                ? cVal
                : 0;
            double wind = current.TryGetProperty("wind_speed_10m", out var wProp) && wProp.TryGetDouble(out var wVal)
                ? wVal
                : 0;

            var kind = WeatherWidget.MapWmoCode(code, wind);
            var label = FormatConditionLabel(kind, code);
            var snapshot = new WeatherSnapshot(temp, label, _options.LocationName, kind);

            SaveCache(new CachedWeatherSnapshot(
                temp, label, _options.LocationName, kind, DateTimeOffset.UtcNow));

            if (!_disposed && !_isPaused)
                _onSnapshot(snapshot);
        }
        catch (OperationCanceledException)
        {
            // Скасовано через паузу або Dispose.
        }
        catch (Exception ex)
        {
            _onLog?.Invoke($"WeatherService refresh failed: {ex.Message}");
        }
    }

    private string BuildForecastUrl()
    {
        var lat = _options.Latitude.ToString(CultureInfo.InvariantCulture);
        var lon = _options.Longitude.ToString(CultureInfo.InvariantCulture);
        var hasApiKey = !string.IsNullOrWhiteSpace(_options.ApiKey);

        var baseUrl = !string.IsNullOrWhiteSpace(_options.BaseUrl)
            ? _options.BaseUrl.Trim().TrimEnd('/')
            : hasApiKey
                ? "https://customer-api.open-meteo.com/v1/forecast"
                : "https://api.open-meteo.com/v1/forecast";

        var url =
            $"{baseUrl}?latitude={lat}&longitude={lon}" +
            "&current=temperature_2m,weather_code,wind_speed_10m&timezone=auto";

        if (hasApiKey)
            url += $"&apikey={Uri.EscapeDataString(_options.ApiKey!.Trim())}";

        return url;
    }

    private static string FormatConditionLabel(WeatherConditionKind kind, int wmoCode) => kind switch
    {
        WeatherConditionKind.Snow => "Snow",
        WeatherConditionKind.Rain => wmoCode >= 95 ? "Thunderstorm" : "Rain",
        WeatherConditionKind.Wind => "Windy",
        WeatherConditionKind.Clouds => wmoCode is 45 or 48 ? "Fog" : "Clouds",
        _ => "Clear"
    };

    private static CachedWeatherSnapshot? TryLoadCache()
    {
        try
        {
            if (!File.Exists(CachePath))
                return null;

            var json = File.ReadAllText(CachePath);
            return JsonSerializer.Deserialize<CachedWeatherSnapshot>(json);
        }
        catch
        {
            return null;
        }
    }

    private static void SaveCache(CachedWeatherSnapshot snapshot)
    {
        try
        {
            var dir = Path.GetDirectoryName(CachePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var tempPath = CachePath + ".tmp";
            var json = JsonSerializer.Serialize(snapshot, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, CachePath, overwrite: true);
        }
        catch
        {
            // Не блокуємо UI через помилку запису кешу.
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _refreshTimer.Stop();
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }
}