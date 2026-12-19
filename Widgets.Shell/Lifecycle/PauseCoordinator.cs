using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Widgets.Core.Abstractions;

namespace Widgets.Shell.Lifecycle;

public sealed class PauseCoordinator : IDisposable
{
    private readonly Func<bool> _isDesktopOccluded;
    private readonly DispatcherTimer _timer;
    private readonly List<IWidget> _widgets = [];
    private bool _isPaused;

    public PauseCoordinator(Func<bool> isDesktopOccluded, TimeSpan? interval = null)
    {
        _isDesktopOccluded = isDesktopOccluded;
        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = interval ?? TimeSpan.FromSeconds(2)
        };
        _timer.Tick += (_, _) => Evaluate();
    }

    public void Register(IWidget widget)
    {
        if (!_widgets.Contains(widget))
            _widgets.Add(widget);
    }

    public void Start() => _timer.Start();

    public void Evaluate()
    {
        bool shouldPause = _isDesktopOccluded();
        if (shouldPause == _isPaused)
            return;

        _isPaused = shouldPause;
        foreach (var widget in _widgets)
        {
            if (_isPaused)
                widget.OnPause();
            else
                widget.OnResume();
        }
    }

    public void Dispose() => _timer.Stop();

    public static bool IsWindowOccluded(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
            return false;

        if (!NativeMethods.GetWindowRect(hwnd, out var targetRect))
            return false;

        bool occluded = false;

        NativeMethods.EnumWindows((h, _) =>
        {
            if (h == hwnd)
                return false; // Зупиняємось: нижче в Z-order нас уже не перекривають.

            if (!NativeMethods.IsWindowVisible(h) || NativeMethods.IsIconic(h))
                return true;

            int exStyle = NativeMethods.GetWindowLongPtr(h, NativeMethods.GWL_EXSTYLE).ToInt32();
            if ((exStyle & NativeMethods.WS_EX_TOOLWINDOW) != 0)
                return true;

            if (NativeMethods.DwmGetWindowAttribute(
                    h,
                    NativeMethods.DWMWA_CLOAKED,
                    out int cloaked,
                    sizeof(int)) == 0 && cloaked != 0)
            {
                return true;
            }

            if (NativeMethods.GetWindowRect(h, out var rect) &&
                rect.Left <= targetRect.Left &&
                rect.Top <= targetRect.Top &&
                rect.Right >= targetRect.Right &&
                rect.Bottom >= targetRect.Bottom)
            {
                occluded = true;
                return false;
            }

            return true;
        }, IntPtr.Zero);

        return occluded;
    }

    private static class NativeMethods
    {
        internal const int GWL_EXSTYLE = -20;
        internal const int WS_EX_TOOLWINDOW = 0x00000080;
        internal const int DWMWA_CLOAKED = 14;

        internal delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        internal struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        internal static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        internal static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        internal static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        internal static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

        [DllImport("dwmapi.dll")]
        internal static extern int DwmGetWindowAttribute(
            IntPtr hwnd,
            int dwAttribute,
            out int pvAttribute,
            int cbAttribute);
    }
}