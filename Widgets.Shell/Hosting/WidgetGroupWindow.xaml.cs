using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Widgets.Core.Models;
using Widgets.Shell.Themes;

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
    private bool _isSizeLocked;
    private Thickness? _lockedCardPadding;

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

    public void SetContent(UIElement content)
    {
        DetachFromVisualParent(content);
        WidgetHostContent.Content = content;
    }

    public void SetFullBleedContent(bool enabled)
    {
        _fullBleedContent = enabled;

        if (enabled)
        {
            CardBorder.Padding = new Thickness(0);
            ResizeGripThumb.Margin = new Thickness(0, 0, 4, 4);
            System.Windows.Controls.Panel.SetZIndex(ResizeGripThumb, 10);

            ApplyFullBleedLayout();
            ApplyContentClip();
        }
        else
        {
            ContentLayer.Clip = null;
            ResizeGripThumb.Margin = new Thickness(0, 0, -8, -8);
            System.Windows.Controls.Panel.SetZIndex(ResizeGripThumb, 0);
            CardBorder.Padding = _isSizeLocked && _lockedCardPadding.HasValue
                ? _lockedCardPadding.Value
                : new Thickness(14);
        }

        if (_isSizeLocked)
            ResizeGripThumb.Visibility = Visibility.Collapsed;
    }

    private void ApplyFullBleedLayout()
    {
        if (!_fullBleedContent)
            return;

        WidgetHostContent.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
        WidgetHostContent.VerticalAlignment = VerticalAlignment.Stretch;

        if (WidgetHostContent.Content is FrameworkElement rootElement)
        {
            rootElement.Margin = new Thickness(0);
            rootElement.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
            rootElement.VerticalAlignment = VerticalAlignment.Stretch;
        }

        if (WidgetHostContent.Content is System.Windows.Controls.Panel panel)
        {
            foreach (UIElement child in panel.Children)
            {
                if (child is FrameworkElement fe)
                {
                    fe.Margin = new Thickness(0);
                    fe.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
                    fe.VerticalAlignment = VerticalAlignment.Stretch;
                }
            }
        }
    }

    public void SetWidgets(IEnumerable<UIElement> elements, Orientation orientation, double spacing)
    {
        var list = elements.ToList();
        WidgetHostContent.Content = null;

        if (list.Count == 1 && (orientation == Orientation.Vertical || _fullBleedContent))
        {
            var grid = new Grid
            {
                HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            };

            var single = list[0];
            DetachFromVisualParent(single);
            if (single is FrameworkElement fe)
            {
                fe.Margin = new Thickness(0);
                fe.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
                fe.VerticalAlignment = VerticalAlignment.Stretch;
            }

            grid.Children.Add(single);
            WidgetHostContent.Content = grid;
            return;
        }

        var panel = new StackPanel
        {
            Orientation = orientation,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };

        for (int i = 0; i < list.Count; i++)
        {
            var el = list[i];
            DetachFromVisualParent(el);
            if (el is FrameworkElement fe)
            {
                fe.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
                fe.VerticalAlignment = orientation == Orientation.Vertical && list.Count == 1
                    ? VerticalAlignment.Stretch
                    : VerticalAlignment.Top;
                fe.Margin = orientation == Orientation.Vertical
                    ? new Thickness(0, 0, 0, i < list.Count - 1 ? spacing : 0)
                    : new Thickness(0, 0, i < list.Count - 1 ? spacing : 0, 0);
            }
            panel.Children.Add(el);
        }

        WidgetHostContent.Content = panel;
    }

    private static void DetachFromVisualParent(UIElement element)
    {
        if (VisualTreeHelper.GetParent(element) is System.Windows.Controls.Panel parentPanel)
        {
            parentPanel.Children.Remove(element);
        }
        else if (VisualTreeHelper.GetParent(element) is Decorator parentDecorator &&
                 ReferenceEquals(parentDecorator.Child, element))
        {
            parentDecorator.Child = null;
        }
        else if (VisualTreeHelper.GetParent(element) is ContentPresenter parentPresenter &&
                 ReferenceEquals(parentPresenter.Content, element))
        {
            parentPresenter.Content = null;
        }
    }

    public void ConfigureSizing(bool autoSize, double width, double height)
    {
        if (_isSizeLocked)
            return;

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

    public void SetFixedSize(double width, double height, Thickness? cardPadding = null)
    {
        _isSizeLocked = true;
        _autoSizeEnabled = false;
        _lockedCardPadding = cardPadding;

        SizeToContent = SizeToContent.Manual;
        ResizeMode = ResizeMode.NoResize;

        Width = width;
        Height = height;
        MinWidth = width;
        MaxWidth = width;
        MinHeight = height;
        MaxHeight = height;

        if (cardPadding.HasValue)
            CardBorder.Padding = cardPadding.Value;

        ResizeGripThumb.IsEnabled = false;
        ResizeGripThumb.Visibility = Visibility.Collapsed;
    }

    public void ApplyTheme(ThemeConfig theme)
    {
        var palette = ThemePalette.FromTheme(theme, _fullBleedContent);

        CardBorder.CornerRadius = palette.CardCornerRadius;
        BackgroundBrush.Color = palette.BackgroundColor;
        BackgroundBrush.Opacity = Math.Clamp(theme.BackgroundOpacity, 0.0, 1.0);

        Foreground = palette.TextPrimaryBrush;
        CardBorder.Padding = _isSizeLocked && _lockedCardPadding.HasValue
            ? _lockedCardPadding.Value
            : palette.CardPadding;
        CardBorder.BorderThickness = new Thickness(palette.BorderThickness);

        GlassBorderBrush.GradientStops[0].Color = palette.BorderTopBrush.Color;
        GlassBorderBrush.GradientStops[1].Color = palette.BorderMidBrush.Color;
        GlassBorderBrush.GradientStops[2].Color = palette.BorderBottomBrush.Color;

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
        if (_isSizeLocked)
        {
            e.Handled = true;
            return;
        }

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
        if (_isSizeLocked)
            return;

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