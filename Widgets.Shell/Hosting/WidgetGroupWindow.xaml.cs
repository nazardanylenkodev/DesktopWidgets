using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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

    private bool _autoSizeEnabled = true;
    private bool _fullBleedContent;

    public event Action? UserResized;

    public WidgetGroupWindow()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            AttachToDesktopBottom();
            if (_fullBleedContent)
                ApplyContentClip();
        };
        SizeChanged += (_, _) =>
        {
            if (_fullBleedContent)
                ApplyContentClip();
        };
    }

    public void SetContent(UIElement content) => WidgetHostContent.Content = content;

    public void SetFullBleedContent(bool enabled)
    {
        _fullBleedContent = enabled;

        if (enabled)
        {
            CardBorder.Padding = new Thickness(0);
            ResizeGripThumb.Margin = new Thickness(0, 0, 4, 4);
            System.Windows.Controls.Panel.SetZIndex(ResizeGripThumb, 10);

            if (WidgetHostContent.Content is System.Windows.Controls.Panel panel)
            {
                foreach (UIElement child in panel.Children)
                {
                    if (child is FrameworkElement fe)
                    {
                        fe.Margin = new Thickness(0);
                        fe.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
                        fe.VerticalAlignment = System.Windows.VerticalAlignment.Stretch;
                    }
                }
            }

            ApplyContentClip();
        }
        else
        {
            ContentLayer.Clip = null;
            ResizeGripThumb.Margin = new Thickness(0, 0, -8, -8);
            System.Windows.Controls.Panel.SetZIndex(ResizeGripThumb, 0);
            CardBorder.Padding = new Thickness(14);
        }
    }

    public void SetWidgets(IEnumerable<UIElement> elements, Orientation orientation, double spacing)
    {
        var list = elements.ToList();

        if (_fullBleedContent && list.Count == 1)
        {
            var grid = new Grid();
            if (list[0] is FrameworkElement fe)
            {
                fe.Margin = new Thickness(0);
                fe.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
                fe.VerticalAlignment = System.Windows.VerticalAlignment.Stretch;
            }
            grid.Children.Add(list[0]);
            WidgetHostContent.Content = grid;
            return;
        }

        var panel = new StackPanel
        {
            Orientation = orientation
        };

        for (int i = 0; i < list.Count; i++)
        {
            var el = list[i];
            if (el is FrameworkElement fe)
            {
                fe.Margin = orientation == Orientation.Vertical
                    ? new Thickness(0, 0, 0, i < list.Count - 1 ? spacing : 0)
                    : new Thickness(0, 0, i < list.Count - 1 ? spacing : 0, 0);
            }
            panel.Children.Add(el);
        }

        WidgetHostContent.Content = panel;
    }

    public void ConfigureSizing(bool autoSize, double width, double height)
    {
        _autoSizeEnabled = autoSize;

        if (_autoSizeEnabled)
        {
            Width = width > 0 ? width : 280;
            ClearValue(HeightProperty);
            SizeToContent = SizeToContent.Height;
        }
        else
        {
            SizeToContent = SizeToContent.Manual;
            if (width > 0) Width = width;
            if (height > 0) Height = height;
        }
    }

    public void ApplyTheme(ThemeConfig theme)
    {
        CardBorder.CornerRadius = new CornerRadius(theme.CornerRadius);
        var color = (Color)ColorConverter.ConvertFromString(theme.BackgroundHex);
        BackgroundBrush.Color = color;
        BackgroundBrush.Opacity = Math.Clamp(theme.BackgroundOpacity, 0.0, 1.0);

        var textBrush = CreateBrush(theme.TextPrimaryHex, "#F4F4F8");
        Foreground = textBrush;

        if (string.Equals(theme.Name, "Liquid Glass", StringComparison.OrdinalIgnoreCase))
        {
            CardBorder.Padding = _fullBleedContent ? new Thickness(0) : new Thickness(16);
            CardBorder.BorderThickness = new Thickness(1.25);
            GlassBorderBrush.GradientStops[0].Color = Color.FromArgb(0x99, 0xFF, 0xFF, 0xFF);
            GlassBorderBrush.GradientStops[1].Color = Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF);
            GlassBorderBrush.GradientStops[2].Color = Color.FromArgb(0x70, 0x5C, 0xE1, 0xE6);
        }
        else if (string.Equals(theme.Name, "Responsive", StringComparison.OrdinalIgnoreCase))
        {
            CardBorder.Padding = _fullBleedContent ? new Thickness(0) : new Thickness(10);
            CardBorder.BorderThickness = new Thickness(1);
            GlassBorderBrush.GradientStops[0].Color = Color.FromArgb(0x38, 0xFF, 0xFF, 0xFF);
            GlassBorderBrush.GradientStops[1].Color = Color.FromArgb(0x18, 0xFF, 0xFF, 0xFF);
            GlassBorderBrush.GradientStops[2].Color = Color.FromArgb(0x38, 0xFF, 0xFF, 0xFF);
        }
        else
        {
            CardBorder.Padding = _fullBleedContent ? new Thickness(0) : new Thickness(14);
            CardBorder.BorderThickness = new Thickness(1);
            GlassBorderBrush.GradientStops[0].Color = Color.FromArgb(0x44, 0xFF, 0xFF, 0xFF);
            GlassBorderBrush.GradientStops[1].Color = Color.FromArgb(0x12, 0xFF, 0xFF, 0xFF);
            GlassBorderBrush.GradientStops[2].Color = Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF);
        }

        if (_fullBleedContent)
            ApplyContentClip();
    }

    private void ApplyContentClip()
    {
        double width = CardBorder.ActualWidth > 0 ? CardBorder.ActualWidth : ActualWidth;
        double height = CardBorder.ActualHeight > 0 ? CardBorder.ActualHeight : ActualHeight;
        if (width <= 0 || height <= 0)
            return;

        double radius = Math.Max(0, CardBorder.CornerRadius.TopLeft - CardBorder.BorderThickness.Left * 0.5);
        ContentLayer.Clip = new RectangleGeometry(new Rect(0, 0, width, height), radius, radius);
    }

    private void OnResizeStarted(object sender, DragStartedEventArgs e)
    {
        if (_autoSizeEnabled)
        {
            double currentHeight = ActualHeight > 0 ? ActualHeight : 160;
            SizeToContent = SizeToContent.Manual;
            Height = currentHeight;
            _autoSizeEnabled = false;
        }
    }

    private void OnResizeGripDelta(object sender, DragDeltaEventArgs e)
    {
        Width = Math.Max(MinWidth, Width + e.HorizontalChange);
        Height = Math.Max(MinHeight, Height + e.VerticalChange);
        UserResized?.Invoke();
    }

    private void OnDragMove(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.OriginalSource is not Thumb)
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

    private static SolidColorBrush CreateBrush(string? hex, string fallbackHex)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(hex))
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }
        catch
        {
            // Fallback.
        }
        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(fallbackHex));
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
}