namespace Widgets.Core.Models;

public sealed record ThemeConfig(
    string Name,
    string BackgroundHex,
    string AccentHex,
    string TextPrimaryHex,
    double BackgroundOpacity,
    double CornerRadius,
    string BackdropMode,
    bool IsVisible = true);

public sealed record WidgetInstanceConfig(
    string Id,
    string Kind,
    WidgetAppearanceConfig? Appearance = null);

