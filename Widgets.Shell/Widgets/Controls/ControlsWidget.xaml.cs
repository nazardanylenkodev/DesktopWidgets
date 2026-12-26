using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Widgets.Core.Abstractions;
using Widgets.Core.Models;
using Widgets.Shell.Themes;

namespace Widgets.Shell.Controls;

public partial class ControlsWidget : UserControl, IWidget, IDisposable
{
    private const double FallbackCapsuleHeight = 144.0;
    private const double CapsuleClipRadius = 31.0;

    private readonly DispatcherTimer _pollTimer;
    private readonly BrightnessService _brightnessService = new();
    private IWidgetHost? _host;
    private bool _draggingBrightness;
    private bool _draggingVolume;
    private double _brightness = 0.5;
    private double _volume = 0.5;
    private bool _disposed;
    private DateTime _lastBrightnessWriteUtc = DateTime.MinValue;
    private DateTime _brightnessRetryAfterUtc = DateTime.MinValue;
    private int _brightnessPollInFlight;

    private ThemeConfig _currentTheme = ThemePresets.DarkGlass;
    private WidgetAppearanceConfig _appearance = new();

    public string Id => "builtin.controls";
    public new string Name => "Controls";

    public ControlsWidget()
    {
        InitializeComponent();

        Loaded += OnLoaded;
        BrightnessCapsule.SizeChanged += OnBrightnessCapsuleSizeChanged;
        VolumeCapsule.SizeChanged += OnVolumeCapsuleSizeChanged;

        _pollTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(2)
        };
        _pollTimer.Tick += OnPollTimerTick;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateCapsuleClips();
        ApplyFillHeights();
    }

    private void OnBrightnessCapsuleSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateCapsuleClip(BrightnessCapsule, CapsuleClipRadius);
        ApplyFillHeights();
    }

    private void OnVolumeCapsuleSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateCapsuleClip(VolumeCapsule, CapsuleClipRadius);
        ApplyFillHeights();
    }

    private void OnPollTimerTick(object? sender, EventArgs e) => SyncSystemLevels();

    public void Initialize(IWidgetHost host)
    {
        _host = host;
        UpdateCapsuleClips();
        SyncSystemLevels();
        _pollTimer.Start();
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

    public void OnPause() => _pollTimer.Stop();

    public void OnResume()
    {
        UpdateCapsuleClips();
        SyncSystemLevels();
        _pollTimer.Start();
    }

    private double GetCapsuleHeight(FrameworkElement capsule) =>
        capsule.ActualHeight > 0 ? capsule.ActualHeight : FallbackCapsuleHeight;

    private void ApplyFillHeights()
    {
        if (_disposed) return;

        BrightnessFill.Height = Math.Clamp(_brightness, 0, 1) * GetCapsuleHeight(BrightnessCapsule);
        VolumeFill.Height = Math.Clamp(_volume, 0, 1) * GetCapsuleHeight(VolumeCapsule);
    }

    private void UpdateCapsuleClips()
    {
        UpdateCapsuleClip(BrightnessCapsule, CapsuleClipRadius);
        UpdateCapsuleClip(VolumeCapsule, CapsuleClipRadius);
    }

    private static void UpdateCapsuleClip(FrameworkElement element, double radius)
    {
        if (element.ActualWidth <= 0 || element.ActualHeight <= 0)
            return;

        double safeRadius = Math.Max(0, Math.Min(radius, Math.Min(element.ActualWidth, element.ActualHeight) / 2.0));
        element.Clip = new RectangleGeometry(
            new Rect(0, 0, element.ActualWidth, element.ActualHeight),
            safeRadius,
            safeRadius);
    }

    private void ApplyVisualState()
    {
        var fillBrush = TryCreateBrush(_currentTheme.AccentHex)
            ?? FreezeBrush(Color.FromRgb(74, 104, 168));

        BrightnessFill.Background = fillBrush;
        VolumeFill.Background = fillBrush;
        ApplyFillHeights();
    }

    private async void SyncSystemLevels()
    {
        if (_disposed) return;

        if (!_draggingVolume && TryGetMasterVolume(out var vol))
        {
            _volume = vol;
            VolumeFill.Height = Math.Clamp(_volume, 0, 1) * GetCapsuleHeight(VolumeCapsule);
        }

        if (_draggingBrightness)
            return;

        if ((DateTime.UtcNow - _lastBrightnessWriteUtc).TotalSeconds <= 2)
            return;

        if (DateTime.UtcNow < _brightnessRetryAfterUtc)
            return;

        if (Interlocked.Exchange(ref _brightnessPollInFlight, 1) == 1)
            return;

        try
        {
            var (ok, br) = await Task.Run(() =>
            {
                var found = _brightnessService.TryGetBrightness(out var val);
                return (found, val);
            });

            if (_disposed || _draggingBrightness) return;

            if (ok)
            {
                _brightness = br;
                BrightnessFill.Height = Math.Clamp(_brightness, 0, 1) * GetCapsuleHeight(BrightnessCapsule);
            }
            else
            {
                _brightnessRetryAfterUtc = DateTime.UtcNow.AddSeconds(30);
            }
        }
        finally
        {
            Interlocked.Exchange(ref _brightnessPollInFlight, 0);
        }
    }

    private void Brightness_MouseDown(object sender, MouseButtonEventArgs e)
    {
        _draggingBrightness = true;
        BrightnessCapsule.CaptureMouse();
        SetBrightnessFromPoint(e.GetPosition(BrightnessCapsule).Y);
    }

    private void Brightness_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_draggingBrightness) return;
        SetBrightnessFromPoint(e.GetPosition(BrightnessCapsule).Y);
    }

    private void Brightness_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_draggingBrightness) return;
        _draggingBrightness = false;
        BrightnessCapsule.ReleaseMouseCapture();
        TrySetBrightness(_brightness);
    }

    private void Brightness_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        double delta = e.Delta > 0 ? 0.05 : -0.05;
        SetBrightness(_brightness + delta, applySystem: true);
        e.Handled = true;
    }

    private void Volume_MouseDown(object sender, MouseButtonEventArgs e)
    {
        _draggingVolume = true;
        VolumeCapsule.CaptureMouse();
        SetVolumeFromPoint(e.GetPosition(VolumeCapsule).Y);
    }

    private void Volume_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_draggingVolume) return;
        SetVolumeFromPoint(e.GetPosition(VolumeCapsule).Y);
    }

    private void Volume_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_draggingVolume) return;
        _draggingVolume = false;
        VolumeCapsule.ReleaseMouseCapture();
    }

    private void Volume_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        double delta = e.Delta > 0 ? 0.05 : -0.05;
        SetVolume(_volume + delta);
        e.Handled = true;
    }

    private void SetBrightnessFromPoint(double y)
    {
        double height = GetCapsuleHeight(BrightnessCapsule);
        double ratio = 1.0 - Math.Clamp(y / height, 0, 1);
        SetBrightness(ratio, applySystem: false);
    }

    private void SetVolumeFromPoint(double y)
    {
        double height = GetCapsuleHeight(VolumeCapsule);
        double ratio = 1.0 - Math.Clamp(y / height, 0, 1);
        SetVolume(ratio);
    }

    private void SetBrightness(double value, bool applySystem)
    {
        _brightness = Math.Clamp(value, 0, 1);
        BrightnessFill.Height = _brightness * GetCapsuleHeight(BrightnessCapsule);
        if (applySystem)
            TrySetBrightness(_brightness);
    }

    private void SetVolume(double value)
    {
        _volume = Math.Clamp(value, 0, 1);
        VolumeFill.Height = _volume * GetCapsuleHeight(VolumeCapsule);
        TrySetMasterVolume(_volume);
    }

    private void TrySetBrightness(double value)
    {
        _lastBrightnessWriteUtc = DateTime.UtcNow;
        _brightnessRetryAfterUtc = DateTime.MinValue;
        double clamped = Math.Clamp(value, 0, 1);

        _ = Task.Run(() =>
        {
            try
            {
                _brightnessService.TrySetBrightness(clamped);
            }
            catch
            {
            }
        });
    }

    // --- Гучність: Core Audio COM з повним vtable ---
    private static bool TryGetMasterVolume(out double value)
    {
        value = 0.5;
        try
        {
            var endpoint = GetDefaultAudioEndpointVolume();
            if (endpoint is null) return false;
            Marshal.ThrowExceptionForHR(endpoint.GetMasterVolumeLevelScalar(out float level));
            value = level;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void TrySetMasterVolume(double value)
    {
        try
        {
            var endpoint = GetDefaultAudioEndpointVolume();
            if (endpoint is null) return;
            float clamped = (float)Math.Clamp(value, 0, 1);
            Guid ctx = Guid.Empty;
            if (clamped > 0.001f)
                _ = endpoint.SetMute(false, ref ctx);
            Marshal.ThrowExceptionForHR(endpoint.SetMasterVolumeLevelScalar(clamped, ref ctx));
        }
        catch
        {
        }
    }

    private static IAudioEndpointVolume? GetDefaultAudioEndpointVolume()
    {
        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
        Marshal.ThrowExceptionForHR(enumerator.GetDefaultAudioEndpoint(0 /* eRender */, 1 /* eMultimedia */, out var device));
        var iid = typeof(IAudioEndpointVolume).GUID;
        Marshal.ThrowExceptionForHR(device.Activate(ref iid, 23 /* CLSCTX_ALL */, IntPtr.Zero, out var obj));
        return obj as IAudioEndpointVolume;
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumeratorComObject { }

    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IntPtr ppDevices);
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice);
    }

    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
    }

    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        int RegisterControlChangeNotify(IntPtr pNotify);
        int UnregisterControlChangeNotify(IntPtr pNotify);
        int GetChannelCount(out uint pnChannelCount);
        int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);
        int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
        int GetMasterVolumeLevel(out float pfLevelDB);
        int GetMasterVolumeLevelScalar(out float pfLevel);
        int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);
        int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);
        int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);
        int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);
        int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
    }

    private static SolidColorBrush FreezeBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static SolidColorBrush? TryCreateBrush(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return null;
        try
        {
            var color = (Color)ColorConverter.ConvertFromString(hex.Trim());
            return FreezeBrush(color);
        }
        catch
        {
            return null;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _pollTimer.Stop();
        _pollTimer.Tick -= OnPollTimerTick;
        Loaded -= OnLoaded;
        BrightnessCapsule.SizeChanged -= OnBrightnessCapsuleSizeChanged;
        VolumeCapsule.SizeChanged -= OnVolumeCapsuleSizeChanged;
    }
}