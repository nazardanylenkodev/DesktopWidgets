using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Widgets.Core.Models;

namespace Widgets.Shell.Hosting;

public partial class WidgetGroupWindow : Window
{
    private const int GwlExStyle = -20;
    private const int WsExToolWindow = 0x00000080;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpNomove = 0x0002;
    private const uint SwpNosize = 0x0001;
    private static readonly IntPtr HwndBottom = new(1);

    public WidgetGroupWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => AttachToDesktopBottom();
    }

    public void SetContent(UIElement content) => SetWidgets([content], Orientation.Vertical, 0);

    public void SetWidgets(
        IEnumerable<UIElement> widgets,
        Orientation orientation = Orientation.Vertical,
        double spacing = 12)
    {
        WidgetHostPanel.Children.Clear();
        WidgetHostPanel.Orientation = orientation;

        var list = widgets.ToList();
        for (int i = 0; i < list.Count; i++)
        {
            var element = list[i];
            if (element is FrameworkElement fe)
            {
                fe.Margin = i < list.Count - 1
                    ? (orientation == Orientation.Vertical
                        ? new Thickness(0, 0, 0, spacing)
                        : new Thickness(0, 0, spacing, 0))
                    : new Thickness(0);
            }

            WidgetHostPanel.Children.Add(element);
        }
    }

    public void ApplyTheme(ThemeConfig theme)
    {
        CardBorder.CornerRadius = new CornerRadius(theme.CornerRadius);
        var color = (Color)ColorConverter.ConvertFromString(theme.BackgroundHex);
        BackgroundBrush.Color = color;
        BackgroundBrush.Opacity = Math.Clamp(theme.BackgroundOpacity, 0.0, 1.0);
    }

    private void OnDragMove(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
            DragMove();
    }

    private void AttachToDesktopBottom()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;

        var exStyle = GetWindowLongPtr(hwnd, GwlExStyle).ToInt64();
        SetWindowLongPtr(hwnd, GwlExStyle, new IntPtr(exStyle | WsExToolWindow));
        SetWindowPos(hwnd, HwndBottom, 0, 0, 0, 0, SwpNomove | SwpNosize | SwpNoActivate);
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
}