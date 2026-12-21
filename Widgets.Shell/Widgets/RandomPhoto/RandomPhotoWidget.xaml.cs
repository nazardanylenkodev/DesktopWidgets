using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Widgets.Core.Abstractions;
using Widgets.Core.Models;

namespace Widgets.Shell.RandomPhoto;

public partial class RandomPhotoWidget : UserControl, IWidget
{
    private static readonly string[] PhotoExtensions =
        [".jpg", ".jpeg", ".png", ".webp", ".bmp", ".gif"];

    private static readonly string[] VideoExtensions =
        [".mp4", ".mov", ".m4v", ".wmv"];

    private static readonly string[] SupportedExtensions =
        [.. PhotoExtensions, .. VideoExtensions];

    private static readonly TimeSpan MinInterval = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan MaxInterval = TimeSpan.FromMinutes(2);
    private const int MaxVideoLoops = 4;

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DesktopWidgets",
        "random-photo.json");

    private readonly DispatcherTimer _randomTimer;
    private readonly List<string> _mediaFiles = [];

    private IWidgetHost? _host;
    private string? _currentFolder;
    private int _lastIndex = -1;
    private bool _isPaused;
    private bool _isCurrentVideo;
    private int _videoLoopCount;
    private int _failedAttemptsInRow;

    public string Id => "builtin.photo";
    public new string Name => "Random Photo";

    public RandomPhotoWidget()
    {
        InitializeComponent();

        _randomTimer = new DispatcherTimer(DispatcherPriority.Background);
        _randomTimer.Tick += OnRandomTimerTick;
    }

    public void Initialize(IWidgetHost host)
    {
        _host = host;

        var savedFolder = LoadSavedFolder();
        var fallbackPictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        var startFolder = savedFolder ?? (Directory.Exists(fallbackPictures) ? fallbackPictures : null);

        if (startFolder is not null)
            LoadFolder(startFolder);

        ScheduleNextRandomSwitch();
    }

    public void OnThemeChanged(ThemeConfig theme)
    {
        EmptyText.Foreground = CreateBrush(theme.TextPrimaryHex, "#F4F4F8");
    }

    public void OnPause()
    {
        _isPaused = true;
        _randomTimer.Stop();

        if (_isCurrentVideo)
            VideoPlayer.Pause();
    }

    public void OnResume()
    {
        _isPaused = false;

        if (_isCurrentVideo && VideoPlayer.Source is not null)
        {
            VideoPlayer.Play();
            return;
        }

        if (_mediaFiles.Count > 1)
            ScheduleNextRandomSwitch();
    }

    public void Dispose()
    {
        _randomTimer.Stop();
        _randomTimer.Tick -= OnRandomTimerTick;
        StopAndClearVideo();
        PhotoImage.Source = null;
    }

    public void RefreshPhoto()
    {
        ShowRandomMedia();
    }

    public void PickFolder()
    {
        var initialDir = _currentFolder
            ?? LoadSavedFolder()
            ?? Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);

        var dialog = new OpenFolderDialog
        {
            Title = "Оберіть папку з фото та відео",
            InitialDirectory = Directory.Exists(initialDir) ? initialDir : string.Empty
        };

        if (dialog.ShowDialog() == true)
        {
            SaveFolder(dialog.FolderName);
            LoadFolder(dialog.FolderName);
        }
    }

    private void OnRandomTimerTick(object? sender, EventArgs e)
    {
        if (_isPaused)
            return;

        // Поки грає відео, не перериваємо його таймером ротації — воно перемкнеться після MaxVideoLoops.
        if (_isCurrentVideo)
            return;

        ShowRandomMedia();
    }

    private void LoadFolder(string folderPath)
    {
        _currentFolder = folderPath;

        var files = Directory
            .EnumerateFiles(folderPath, "*.*", SearchOption.AllDirectories)
            .Where(f => SupportedExtensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        _mediaFiles.Clear();
        _mediaFiles.AddRange(files);
        _lastIndex = -1;
        _failedAttemptsInRow = 0;

        if (_mediaFiles.Count == 0)
        {
            _randomTimer.Stop();
            StopAndClearVideo();
            PhotoImage.Source = null;
            PhotoImage.Visibility = Visibility.Collapsed;
            EmptyText.Visibility = Visibility.Visible;
            EmptyText.Text = "У папці немає фото або відео";
            return;
        }

        ShowRandomMedia();
    }

    private void ShowRandomMedia()
    {
        if (_mediaFiles.Count == 0)
            return;

        int index;
        if (_mediaFiles.Count == 1)
        {
            index = 0;
        }
        else
        {
            do
            {
                index = Random.Shared.Next(_mediaFiles.Count);
            } while (index == _lastIndex);
        }

        _lastIndex = index;
        var path = _mediaFiles[index];
        var ext = Path.GetExtension(path);

        if (VideoExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
            ShowVideo(path);
        else
            ShowPhoto(path);
    }

    private void ShowPhoto(string path)
    {
        try
        {
            var bitmap = LoadPhotoNormalized(path);

            _isCurrentVideo = false;
            _videoLoopCount = 0;
            StopAndClearVideo();

            PhotoImage.Source = bitmap;
            PhotoImage.Visibility = Visibility.Visible;
            EmptyText.Visibility = Visibility.Collapsed;
            _failedAttemptsInRow = 0;

            if (!_isPaused && _mediaFiles.Count > 1)
                ScheduleNextRandomSwitch();
        }
        catch (Exception ex)
        {
            _host?.Log($"RandomPhotoWidget failed to load '{path}': {ex.Message}");
            TryAdvanceAfterFailure();
        }
    }

    private void ShowVideo(string path)
    {
        try
        {
            _randomTimer.Stop();
            _isCurrentVideo = true;
            _videoLoopCount = 0;

            PhotoImage.Source = null;
            PhotoImage.Visibility = Visibility.Collapsed;

            VideoPlayer.Visibility = Visibility.Visible;
            VideoPlayer.IsMuted = true;
            VideoPlayer.Source = new Uri(path, UriKind.Absolute);
            VideoPlayer.Position = TimeSpan.Zero;

            EmptyText.Visibility = Visibility.Collapsed;
            _failedAttemptsInRow = 0;

            if (!_isPaused)
                VideoPlayer.Play();
        }
        catch (Exception ex)
        {
            _host?.Log($"RandomPhotoWidget failed to play video '{path}': {ex.Message}");
            TryAdvanceAfterFailure();
        }
    }

    private void OnVideoEnded(object sender, RoutedEventArgs e)
    {
        if (!_isCurrentVideo)
            return;

        _videoLoopCount++;

        bool hasPhotos = _mediaFiles.Any(f =>
            PhotoExtensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase));

        if (hasPhotos && _mediaFiles.Count > 1 && _videoLoopCount >= MaxVideoLoops)
        {
            ShowRandomMedia();
            return;
        }

        VideoPlayer.Position = TimeSpan.Zero;
        if (!_isPaused)
            VideoPlayer.Play();
    }

    private void OnVideoFailed(object sender, ExceptionRoutedEventArgs e)
    {
        _host?.Log($"RandomPhotoWidget video failed: {e.ErrorException?.Message}");
        StopAndClearVideo();
        _isCurrentVideo = false;
        _videoLoopCount = 0;
        TryAdvanceAfterFailure();
    }

    private void TryAdvanceAfterFailure()
    {
        _failedAttemptsInRow++;
        if (_failedAttemptsInRow < _mediaFiles.Count && _mediaFiles.Count > 1)
        {
            ShowRandomMedia();
            return;
        }

        PhotoImage.Source = null;
        PhotoImage.Visibility = Visibility.Collapsed;
        EmptyText.Visibility = Visibility.Visible;
        EmptyText.Text = "Не вдалося відкрити медіафайл";
    }

    private void StopAndClearVideo()
    {
        try
        {
            VideoPlayer.Stop();
            VideoPlayer.Close();
        }
        catch
        {
            // Ігноруємо помилки стану плеєра при очищенні.
        }

        VideoPlayer.Source = null;
        VideoPlayer.Visibility = Visibility.Collapsed;
    }

    private static BitmapSource LoadPhotoNormalized(string path, int maxSide = 900)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var decoder = BitmapDecoder.Create(
            stream,
            BitmapCreateOptions.PreservePixelFormat,
            BitmapCacheOption.OnLoad);

        BitmapSource frame = decoder.Frames[0];
        var orientation = ReadExifOrientation(frame.Metadata as BitmapMetadata);

        Transform? transform = orientation switch
        {
            2 => new ScaleTransform(-1, 1),
            3 => new RotateTransform(180),
            4 => new ScaleTransform(1, -1),
            5 => new TransformGroup
            {
                Children = [new RotateTransform(90), new ScaleTransform(-1, 1)]
            },
            6 => new RotateTransform(90),
            7 => new TransformGroup
            {
                Children = [new RotateTransform(270), new ScaleTransform(-1, 1)]
            },
            8 => new RotateTransform(270),
            _ => null
        };

        if (transform is not null)
        {
            var transformed = new TransformedBitmap(frame, transform);
            transformed.Freeze();
            frame = transformed;
        }

        if (frame.PixelWidth > 0 && frame.PixelHeight > 0)
        {
            int longestSide = Math.Max(frame.PixelWidth, frame.PixelHeight);
            if (longestSide > maxSide)
            {
                double scale = (double)maxSide / longestSide;
                var resized = new TransformedBitmap(frame, new ScaleTransform(scale, scale));
                resized.Freeze();
                return resized;
            }
        }

        if (!frame.IsFrozen)
            frame.Freeze();

        return frame;
    }

    private static ushort ReadExifOrientation(BitmapMetadata? metadata)
    {
        try
        {
            const string query = "System.Photo.Orientation";
            if (metadata?.ContainsQuery(query) == true && metadata.GetQuery(query) is ushort value)
                return value;
        }
        catch
        {
            // Не всі формати/файли містять EXIF-орієнтацію.
        }

        return 1;
    }

    private void ScheduleNextRandomSwitch()
    {
        _randomTimer.Stop();
        if (_mediaFiles.Count <= 1 || _isPaused || _isCurrentVideo)
            return;

        var minSec = (int)MinInterval.TotalSeconds;
        var maxSec = (int)MaxInterval.TotalSeconds;
        _randomTimer.Interval = TimeSpan.FromSeconds(Random.Shared.Next(minSec, maxSec + 1));
        _randomTimer.Start();
    }

    private static string? LoadSavedFolder()
    {
        try
        {
            if (!File.Exists(SettingsPath))
                return null;

            var json = File.ReadAllText(SettingsPath);
            var settings = JsonSerializer.Deserialize<RandomPhotoSettings>(json);
            return !string.IsNullOrWhiteSpace(settings?.FolderPath) && Directory.Exists(settings.FolderPath)
                ? settings.FolderPath
                : null;
        }
        catch
        {
            return null;
        }
    }

    private static void SaveFolder(string folderPath)
    {
        try
        {
            var dir = Path.GetDirectoryName(SettingsPath)!;
            Directory.CreateDirectory(dir);

            var json = JsonSerializer.Serialize(
                new RandomPhotoSettings { FolderPath = folderPath },
                new JsonSerializerOptions { WriteIndented = true });

            File.WriteAllText(SettingsPath, json);
        }
        catch
        {
            // Не блокуємо UI при помилці запису.
        }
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

    private sealed class RandomPhotoSettings
    {
        public string? FolderPath { get; set; }
    }
}