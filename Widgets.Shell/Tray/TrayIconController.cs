using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Widgets.Shell.Tray;

public sealed class TrayIconController : IDisposable
{
    private const int WM_APP = 0x8000;
    private const int WM_TRAYICON = WM_APP + 1;
    private const int WM_COMMAND = 0x0111;
    private const int WM_RBUTTONUP = 0x0205;
    private const int WM_LBUTTONDBLCLK = 0x0203;

    private const uint NIF_MESSAGE = 0x0001;
    private const uint NIF_ICON = 0x0002;
    private const uint NIF_TIP = 0x0004;
    private const uint NIM_ADD = 0x00000000;
    private const uint NIM_MODIFY = 0x00000001;
    private const uint NIM_DELETE = 0x00000002;

    private const uint TPM_RIGHTBUTTON = 0x0002;
    private const uint TPM_RETURNCMD = 0x0100;

    private const uint MF_STRING = 0x00000000;
    private const uint MF_SEPARATOR = 0x00000800;

    private const uint CMD_TOGGLE_PAUSE = 1001;
    private const uint CMD_RESET_POSITION = 1002;
    private const uint CMD_EXIT = 1003;

    private const int IDI_APPLICATION = 32512;

    private readonly Action _onTogglePause;
    private readonly Action _onResetPosition;
    private readonly Action _onExit;
    private readonly Func<bool> _isManuallyPaused;

    private readonly HwndSource _source;
    private readonly IntPtr _iconHandle;
    private NOTIFYICONDATA _nid;
    private bool _disposed;

    public TrayIconController(
        string tooltip,
        Func<bool> isManuallyPaused,
        Action onTogglePause,
        Action onResetPosition,
        Action onExit)
    {
        _isManuallyPaused = isManuallyPaused;
        _onTogglePause = onTogglePause;
        _onResetPosition = onResetPosition;
        _onExit = onExit;

        var parameters = new HwndSourceParameters("WidgetsTrayMessageWindow")
        {
            Width = 0,
            Height = 0,
            WindowStyle = unchecked((int)0x80000000) // WS_POPUP
        };
        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);

        _iconHandle = LoadIcon(IntPtr.Zero, (IntPtr)IDI_APPLICATION);

        _nid = new NOTIFYICONDATA
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(),
            hWnd = _source.Handle,
            uID = 1,
            uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP,
            uCallbackMessage = WM_TRAYICON,
            hIcon = _iconHandle,
            szTip = tooltip.Length > 127 ? tooltip[..127] : tooltip
        };

        Shell_NotifyIcon(NIM_ADD, ref _nid);
    }

    public void UpdateTooltip(string tooltip)
    {
        if (_disposed) return;
        _nid.uFlags = NIF_TIP;
        _nid.szTip = tooltip.Length > 127 ? tooltip[..127] : tooltip;
        Shell_NotifyIcon(NIM_MODIFY, ref _nid);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_TRAYICON)
        {
            uint eventId = (uint)(lParam.ToInt64() & 0xFFFF);
            if (eventId == WM_RBUTTONUP)
            {
                ShowContextMenu();
                handled = true;
            }
            else if (eventId == WM_LBUTTONDBLCLK)
            {
                _onTogglePause();
                handled = true;
            }
        }
        else if (msg == WM_COMMAND)
        {
            uint cmd = (uint)(wParam.ToInt64() & 0xFFFF);
            switch (cmd)
            {
                case CMD_TOGGLE_PAUSE:
                    _onTogglePause();
                    handled = true;
                    break;
                case CMD_RESET_POSITION:
                    _onResetPosition();
                    handled = true;
                    break;
                case CMD_EXIT:
                    _onExit();
                    handled = true;
                    break;
            }
        }

        return IntPtr.Zero;
    }

    private void ShowContextMenu()
    {
        IntPtr menu = CreatePopupMenu();
        if (menu == IntPtr.Zero) return;

        try
        {
            string pauseText = _isManuallyPaused() ? "Відновити" : "Пауза";
            AppendMenu(menu, MF_STRING, CMD_TOGGLE_PAUSE, pauseText);
            AppendMenu(menu, MF_STRING, CMD_RESET_POSITION, "Скинути позицію");
            AppendMenu(menu, MF_SEPARATOR, 0, string.Empty);
            AppendMenu(menu, MF_STRING, CMD_EXIT, "Вихід");

            GetCursorPos(out var pt);
            SetForegroundWindow(_source.Handle);

            uint chosen = TrackPopupMenuEx(
                menu,
                TPM_RIGHTBUTTON | TPM_RETURNCMD,
                pt.X,
                pt.Y,
                _source.Handle,
                IntPtr.Zero);

            if (chosen != 0)
            {
                SendMessage(_source.Handle, WM_COMMAND, (IntPtr)chosen, IntPtr.Zero);
            }
        }
        finally
        {
            DestroyMenu(menu);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        Shell_NotifyIcon(NIM_DELETE, ref _nid);
        _source.RemoveHook(WndProc);
        _source.Dispose();
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATA
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIcon(uint dwMessage, ref NOTIFYICONDATA lpData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadIcon(IntPtr hInstance, IntPtr lpIconName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool AppendMenu(IntPtr hMenu, uint uFlags, uint uIDNewItem, string lpNewItem);

    [DllImport("user32.dll")]
    private static extern bool DestroyMenu(IntPtr hMenu);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern uint TrackPopupMenuEx(
        IntPtr hMenu, uint uFlags, int x, int y, IntPtr hWnd, IntPtr lptpm);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);
}