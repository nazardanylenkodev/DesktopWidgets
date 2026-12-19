namespace Widgets.Core.Models;

public sealed record ThemeConfig(
    string Name,
    string BackgroundHex,
    string AccentHex,
    string TextPrimaryHex,
    double BackgroundOpacity,
    double CornerRadius,
    string BackdropMode);

public sealed record WidgetInstanceConfig(
    string Id,
    string Kind);

